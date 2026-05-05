using System;
using System.Collections.Generic;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using Npgsql;

namespace DeMaria.OsManager.Repositories
{
    public class ReportRepository : RepositoryBase
    {
        public ReportRepository(DbConnectionFactory connectionFactory, FileLogger logger) : base(connectionFactory, logger)
        {
        }

        public List<WorkOrderReportRow> GetWorkOrdersByClient(ReportFilter filter)
        {
            var items = new List<WorkOrderReportRow>();
            const string sql = @"
select os.id as ordem_servico_id,
       c.nome as cliente_nome,
       os.data_abertura,
       os.status,
       os.valor_total,
       coalesce(sum((i.quantidade * i.valor_unitario) * (i.percentual_imposto_aplicado / 100.0)), 0) as valor_impostos
from ordem_servico os
inner join cliente c on c.id = os.cliente_id
left join ordem_servico_item i on i.ordem_servico_id = os.id
where (@dataInicial is null or os.data_abertura >= @dataInicial)
  and (@dataFinal is null or os.data_abertura < @dataFinal)
  and (@clienteId is null or os.cliente_id = @clienteId)
  and (@status is null or os.status = @status)
group by os.id, c.nome, os.data_abertura, os.status, os.valor_total
order by c.nome, os.id;";

            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                AddNullableTimestamp(command, "dataInicial", filter.DataInicial);
                AddNullableTimestamp(command, "dataFinal", filter.DataFinal.HasValue ? filter.DataFinal.Value.Date.AddDays(1) : (DateTime?)null);
                AddNullableInteger(command, "clienteId", filter.ClienteId);
                AddNullableInteger(command, "status", filter.Status.HasValue ? (int)filter.Status.Value : (int?)null);

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new WorkOrderReportRow
                        {
                            OrdemServicoId = Convert.ToInt32(reader["ordem_servico_id"]),
                            ClienteNome = reader["cliente_nome"].ToString(),
                            DataAbertura = Convert.ToDateTime(reader["data_abertura"]),
                            Status = ((WorkOrderStatus)Convert.ToInt32(reader["status"])).ToString(),
                            ValorTotal = Convert.ToDecimal(reader["valor_total"]),
                            ValorImpostos = Convert.ToDecimal(reader["valor_impostos"])
                        });
                    }
                }
            }

            return items;
        }
    }
}
