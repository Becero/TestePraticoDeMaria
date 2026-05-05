using System;
using System.Collections.Generic;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using Npgsql;
using NpgsqlTypes;

namespace DeMaria.OsManager.Repositories
{
    public class WorkOrderRepository : RepositoryBase
    {
        public WorkOrderRepository(DbConnectionFactory connectionFactory, FileLogger logger) : base(connectionFactory, logger)
        {
        }

        public PagedResult<WorkOrder> Search(WorkOrderFilter filter)
        {
            var result = new PagedResult<WorkOrder>();
            const string sql = @"
select os.id,
       os.cliente_id,
       c.nome as cliente_nome,
       os.data_abertura,
       os.data_conclusao,
       os.status,
       os.observacao,
       os.valor_total,
       os.versao,
       count(*) over() as total_count
from ordem_servico os
inner join cliente c on c.id = os.cliente_id
where (@dataInicial is null or os.data_abertura >= @dataInicial)
  and (@dataFinal is null or os.data_abertura < @dataFinal)
  and (@clienteId is null or os.cliente_id = @clienteId)
  and (@status is null or os.status = @status)
order by os.id desc
limit @limit offset @offset;";

            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                AddNullableTimestamp(command, "dataInicial", filter.DataInicial);
                AddNullableTimestamp(command, "dataFinal", filter.DataFinal.HasValue ? filter.DataFinal.Value.Date.AddDays(1) : (DateTime?)null);
                AddNullableInteger(command, "clienteId", filter.ClienteId);
                AddNullableInteger(command, "status", filter.Status.HasValue ? (int)filter.Status.Value : (int?)null);
                command.Parameters.AddWithValue("limit", filter.PageSize);
                command.Parameters.AddWithValue("offset", GetOffset(filter.Page, filter.PageSize));

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.TotalRecords = Convert.ToInt32(reader["total_count"]);
                        result.Items.Add(MapWorkOrderSummary(reader));
                    }
                }
            }

            return result;
        }

        public WorkOrder GetById(int id)
        {
            const string sql = @"
select os.id, os.cliente_id, c.nome as cliente_nome, os.data_abertura, os.data_conclusao, os.status, os.observacao, os.valor_total, os.versao
from ordem_servico os
inner join cliente c on c.id = os.cliente_id
where os.id = @id;

select i.id, i.ordem_servico_id, i.servico_id, s.nome as servico_nome, i.quantidade, i.valor_unitario, i.percentual_imposto_aplicado, i.valor_total_item
from ordem_servico_item i
inner join servico s on s.id = i.servico_id
where i.ordem_servico_id = @id
order by i.id;";

            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("id", id);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    var workOrder = MapWorkOrderSummary(reader);
                    if (reader.NextResult())
                    {
                        while (reader.Read())
                        {
                            workOrder.Itens.Add(new WorkOrderItem
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                OrdemServicoId = Convert.ToInt32(reader["ordem_servico_id"]),
                                ServicoId = Convert.ToInt32(reader["servico_id"]),
                                ServicoNome = reader["servico_nome"].ToString(),
                                Quantidade = Convert.ToDecimal(reader["quantidade"]),
                                ValorUnitario = Convert.ToDecimal(reader["valor_unitario"]),
                                PercentualImpostoAplicado = Convert.ToDecimal(reader["percentual_imposto_aplicado"]),
                                ValorTotalItem = Convert.ToDecimal(reader["valor_total_item"])
                            });
                        }
                    }

                    return workOrder;
                }
            }
        }

        public int Save(WorkOrder current, string usuario)
        {
            try
            {
                using (var connection = ConnectionFactory.CreateConnection())
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction())
                    {
                        WorkOrder original = current.Id == 0 ? null : GetForUpdate(connection, transaction, current.Id);
                        int workOrderId = current.Id == 0
                            ? InsertWorkOrder(connection, transaction, current)
                            : UpdateWorkOrder(connection, transaction, current);

                        DeleteItems(connection, transaction, workOrderId);
                        InsertItems(connection, transaction, workOrderId, current.Itens);

                        if (original == null || original.Status != current.Status)
                        {
                            InsertStatusHistory(connection, transaction, workOrderId, original == null ? current.Status : original.Status, current.Status, usuario);
                            InsertAudit(connection, transaction, "ordem_servico_status", workOrderId, original == null ? "INSERT" : "UPDATE", usuario, new
                            {
                                OrdemServicoId = workOrderId,
                                StatusAnterior = original == null ? (WorkOrderStatus?)null : original.Status,
                                StatusNovo = current.Status
                            });
                        }

                        if (original == null || ItemsChanged(original.Itens, current.Itens))
                        {
                            InsertAudit(connection, transaction, "ordem_servico_item", workOrderId, original == null ? "INSERT" : "UPDATE", usuario, current.Itens);
                        }

                        if (original == null || original.ValorTotal != current.ValorTotal)
                        {
                            InsertAudit(connection, transaction, "ordem_servico_total", workOrderId, original == null ? "INSERT" : "UPDATE", usuario, new
                            {
                                ValorAnterior = original == null ? (decimal?)null : original.ValorTotal,
                                ValorAtual = current.ValorTotal
                            });
                        }

                        transaction.Commit();
                        return workOrderId;
                    }
                }
            }
            catch (ConcurrencyConflictException)
            {
                throw;
            }
            catch (PostgresException ex)
            {
                Logger.LogError("Erro ao salvar ordem de servico.", ex);
                throw new FriendlyDatabaseException(GetPostgresFriendlyMessage(ex), ex);
            }
            catch (Exception ex)
            {
                Logger.LogError("Erro inesperado ao salvar ordem de servico.", ex);
                throw;
            }
        }

        private WorkOrder GetForUpdate(NpgsqlConnection connection, NpgsqlTransaction transaction, int id)
        {
            const string sql = @"
select id, cliente_id, data_abertura, data_conclusao, status, observacao, valor_total, versao
from ordem_servico
where id = @id
for update;

select id, ordem_servico_id, servico_id, quantidade, valor_unitario, percentual_imposto_aplicado, valor_total_item
from ordem_servico_item
where ordem_servico_id = @id
order by id;";

            using (var command = new NpgsqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("id", id);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    var workOrder = new WorkOrder
                    {
                        Id = Convert.ToInt32(reader["id"]),
                        ClienteId = Convert.ToInt32(reader["cliente_id"]),
                        DataAbertura = Convert.ToDateTime(reader["data_abertura"]),
                        DataConclusao = reader["data_conclusao"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["data_conclusao"]),
                        Status = (WorkOrderStatus)Convert.ToInt32(reader["status"]),
                        Observacao = reader["observacao"] == DBNull.Value ? null : reader["observacao"].ToString(),
                        ValorTotal = Convert.ToDecimal(reader["valor_total"]),
                        Versao = Convert.ToInt32(reader["versao"])
                    };

                    if (reader.NextResult())
                    {
                        while (reader.Read())
                        {
                            workOrder.Itens.Add(new WorkOrderItem
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                OrdemServicoId = Convert.ToInt32(reader["ordem_servico_id"]),
                                ServicoId = Convert.ToInt32(reader["servico_id"]),
                                Quantidade = Convert.ToDecimal(reader["quantidade"]),
                                ValorUnitario = Convert.ToDecimal(reader["valor_unitario"]),
                                PercentualImpostoAplicado = Convert.ToDecimal(reader["percentual_imposto_aplicado"]),
                                ValorTotalItem = Convert.ToDecimal(reader["valor_total_item"])
                            });
                        }
                    }

                    return workOrder;
                }
            }
        }

        private static int InsertWorkOrder(NpgsqlConnection connection, NpgsqlTransaction transaction, WorkOrder current)
        {
            const string sql = @"
insert into ordem_servico (cliente_id, data_abertura, data_conclusao, status, observacao, valor_total, versao)
values (@clienteId, @dataAbertura, @dataConclusao, @status, @observacao, @valorTotal, 1)
returning id;";
            using (var command = new NpgsqlCommand(sql, connection, transaction))
            {
                FillWorkOrderParameters(command, current);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private static int UpdateWorkOrder(NpgsqlConnection connection, NpgsqlTransaction transaction, WorkOrder current)
        {
            const string sql = @"
update ordem_servico
set cliente_id = @clienteId,
    data_abertura = @dataAbertura,
    data_conclusao = @dataConclusao,
    status = @status,
    observacao = @observacao,
    valor_total = @valorTotal,
    versao = versao + 1
where id = @id
  and versao = @versao;";
            using (var command = new NpgsqlCommand(sql, connection, transaction))
            {
                FillWorkOrderParameters(command, current);
                command.Parameters.AddWithValue("id", current.Id);
                command.Parameters.AddWithValue("versao", current.Versao);
                if (command.ExecuteNonQuery() == 0)
                {
                    throw new ConcurrencyConflictException("A ordem de servico foi alterada por outro usuario. Reabra o registro antes de salvar.");
                }

                return current.Id;
            }
        }

        private static void FillWorkOrderParameters(NpgsqlCommand command, WorkOrder current)
        {
            command.Parameters.AddWithValue("clienteId", current.ClienteId);
            command.Parameters.AddWithValue("dataAbertura", current.DataAbertura);
            var dataConclusao = command.Parameters.Add("dataConclusao", NpgsqlTypes.NpgsqlDbType.Timestamp);
            dataConclusao.Value = (object)current.DataConclusao ?? DBNull.Value;
            command.Parameters.AddWithValue("status", (int)current.Status);
            var observacao = command.Parameters.Add("observacao", NpgsqlTypes.NpgsqlDbType.Text);
            observacao.Value = (object)current.Observacao ?? DBNull.Value;
            command.Parameters.AddWithValue("valorTotal", current.ValorTotal);
        }

        private static void DeleteItems(NpgsqlConnection connection, NpgsqlTransaction transaction, int workOrderId)
        {
            using (var command = new NpgsqlCommand("delete from ordem_servico_item where ordem_servico_id = @ordemServicoId;", connection, transaction))
            {
                command.Parameters.AddWithValue("ordemServicoId", workOrderId);
                command.ExecuteNonQuery();
            }
        }

        private static void InsertItems(NpgsqlConnection connection, NpgsqlTransaction transaction, int workOrderId, IEnumerable<WorkOrderItem> items)
        {
            const string sql = @"
insert into ordem_servico_item (ordem_servico_id, servico_id, quantidade, valor_unitario, percentual_imposto_aplicado, valor_total_item)
values (@ordemServicoId, @servicoId, @quantidade, @valorUnitario, @percentualImpostoAplicado, @valorTotalItem);";

            foreach (var item in items)
            {
                using (var command = new NpgsqlCommand(sql, connection, transaction))
                {
                    command.Parameters.AddWithValue("ordemServicoId", workOrderId);
                    command.Parameters.AddWithValue("servicoId", item.ServicoId);
                    command.Parameters.AddWithValue("quantidade", item.Quantidade);
                    command.Parameters.AddWithValue("valorUnitario", item.ValorUnitario);
                    command.Parameters.AddWithValue("percentualImpostoAplicado", item.PercentualImpostoAplicado);
                    command.Parameters.AddWithValue("valorTotalItem", item.ValorTotalItem);
                    command.ExecuteNonQuery();
                }
            }
        }

        private static void InsertStatusHistory(NpgsqlConnection connection, NpgsqlTransaction transaction, int workOrderId, WorkOrderStatus previousStatus, WorkOrderStatus newStatus, string usuario)
        {
            const string sql = @"
insert into ordem_servico_historico (ordem_servico_id, status_anterior, status_novo, data_hora, usuario)
values (@ordemServicoId, @statusAnterior, @statusNovo, @dataHora, @usuario);";
            using (var command = new NpgsqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("ordemServicoId", workOrderId);
                command.Parameters.AddWithValue("statusAnterior", (int)previousStatus);
                command.Parameters.AddWithValue("statusNovo", (int)newStatus);
                command.Parameters.AddWithValue("dataHora", DateTime.Now);
                command.Parameters.AddWithValue("usuario", usuario);
                command.ExecuteNonQuery();
            }
        }

        private static void InsertAudit(NpgsqlConnection connection, NpgsqlTransaction transaction, string entidade, int idRegistro, string operacao, string usuario, object snapshot)
        {
            const string sql = @"
insert into auditoria (entidade, id_registro, operacao, data_hora, usuario, snapshot_json)
values (@entidade, @idRegistro, @operacao, @dataHora, @usuario, @snapshotJson);";
            using (var command = new NpgsqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("entidade", entidade);
                command.Parameters.AddWithValue("idRegistro", idRegistro);
                command.Parameters.AddWithValue("operacao", operacao);
                command.Parameters.AddWithValue("dataHora", DateTime.Now);
                command.Parameters.AddWithValue("usuario", usuario);
                var snapshotJson = command.Parameters.Add("snapshotJson", NpgsqlDbType.Jsonb);
                snapshotJson.Value = JsonHelper.Serialize(snapshot);
                command.ExecuteNonQuery();
            }
        }

        private static WorkOrder MapWorkOrderSummary(NpgsqlDataReader reader)
        {
            return new WorkOrder
            {
                Id = Convert.ToInt32(reader["id"]),
                ClienteId = Convert.ToInt32(reader["cliente_id"]),
                ClienteNome = reader["cliente_nome"].ToString(),
                DataAbertura = Convert.ToDateTime(reader["data_abertura"]),
                DataConclusao = reader["data_conclusao"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["data_conclusao"]),
                Status = (WorkOrderStatus)Convert.ToInt32(reader["status"]),
                Observacao = reader["observacao"] == DBNull.Value ? null : reader["observacao"].ToString(),
                ValorTotal = Convert.ToDecimal(reader["valor_total"]),
                Versao = Convert.ToInt32(reader["versao"])
            };
        }

        private static bool ItemsChanged(IList<WorkOrderItem> originalItems, IList<WorkOrderItem> currentItems)
        {
            if (originalItems.Count != currentItems.Count)
            {
                return true;
            }

            for (int i = 0; i < originalItems.Count; i++)
            {
                var original = originalItems[i];
                var current = currentItems[i];
                if (original.ServicoId != current.ServicoId ||
                    original.Quantidade != current.Quantidade ||
                    original.ValorUnitario != current.ValorUnitario ||
                    original.PercentualImpostoAplicado != current.PercentualImpostoAplicado ||
                    original.ValorTotalItem != current.ValorTotalItem)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
