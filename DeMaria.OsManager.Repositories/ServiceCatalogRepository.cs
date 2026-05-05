using System;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using Npgsql;

namespace DeMaria.OsManager.Repositories
{
    public class ServiceCatalogRepository : RepositoryBase
    {
        public ServiceCatalogRepository(DbConnectionFactory connectionFactory, FileLogger logger) : base(connectionFactory, logger)
        {
        }

        public PagedResult<ServiceCatalogItem> Search(ServiceFilter filter)
        {
            var result = new PagedResult<ServiceCatalogItem>();
            const string sql = @"
select id, nome, valor_base, percentual_imposto, ativo, count(*) over() as total_count
from servico
where (@nome is null or nome ilike '%' || @nome || '%')
  and (@ativo is null or ativo = @ativo)
order by nome
limit @limit offset @offset;";

            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                AddNullableText(command, "nome", Normalize(filter.Nome));
                AddNullableBoolean(command, "ativo", filter.Ativo);
                command.Parameters.AddWithValue("limit", filter.PageSize);
                command.Parameters.AddWithValue("offset", GetOffset(filter.Page, filter.PageSize));

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.TotalRecords = Convert.ToInt32(reader["total_count"]);
                        result.Items.Add(new ServiceCatalogItem
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Nome = reader["nome"].ToString(),
                            ValorBase = Convert.ToDecimal(reader["valor_base"]),
                            PercentualImposto = Convert.ToDecimal(reader["percentual_imposto"]),
                            Ativo = Convert.ToBoolean(reader["ativo"])
                        });
                    }
                }
            }

            return result;
        }

        public ServiceCatalogItem GetById(int id)
        {
            const string sql = "select id, nome, valor_base, percentual_imposto, ativo from servico where id = @id;";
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

                    return new ServiceCatalogItem
                    {
                        Id = Convert.ToInt32(reader["id"]),
                        Nome = reader["nome"].ToString(),
                        ValorBase = Convert.ToDecimal(reader["valor_base"]),
                        PercentualImposto = Convert.ToDecimal(reader["percentual_imposto"]),
                        Ativo = Convert.ToBoolean(reader["ativo"])
                    };
                }
            }
        }

        public ServiceCatalogItem[] GetActiveServices()
        {
            const string sql = "select id, nome, valor_base, percentual_imposto, ativo from servico where ativo = true order by nome;";
            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    var items = new System.Collections.Generic.List<ServiceCatalogItem>();
                    while (reader.Read())
                    {
                        items.Add(new ServiceCatalogItem
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Nome = reader["nome"].ToString(),
                            ValorBase = Convert.ToDecimal(reader["valor_base"]),
                            PercentualImposto = Convert.ToDecimal(reader["percentual_imposto"]),
                            Ativo = Convert.ToBoolean(reader["ativo"])
                        });
                    }

                    return items.ToArray();
                }
            }
        }

        public int Save(ServiceCatalogItem service)
        {
            try
            {
                using (var connection = ConnectionFactory.CreateConnection())
                {
                    connection.Open();
                    if (service.Id == 0)
                    {
                        const string insertSql = @"
insert into servico (nome, valor_base, percentual_imposto, ativo)
values (@nome, @valorBase, @percentualImposto, @ativo)
returning id;";
                        using (var command = new NpgsqlCommand(insertSql, connection))
                        {
                            FillParameters(command, service);
                            return Convert.ToInt32(command.ExecuteScalar());
                        }
                    }

                    const string updateSql = @"
update servico
set nome = @nome,
    valor_base = @valorBase,
    percentual_imposto = @percentualImposto,
    ativo = @ativo
where id = @id;";
                    using (var command = new NpgsqlCommand(updateSql, connection))
                    {
                        FillParameters(command, service);
                        command.Parameters.AddWithValue("id", service.Id);
                        command.ExecuteNonQuery();
                        return service.Id;
                    }
                }
            }
            catch (PostgresException ex)
            {
                Logger.LogError("Erro ao salvar servico.", ex);
                throw new FriendlyDatabaseException(GetPostgresFriendlyMessage(ex), ex);
            }
        }

        private static void FillParameters(NpgsqlCommand command, ServiceCatalogItem service)
        {
            command.Parameters.AddWithValue("nome", service.Nome);
            command.Parameters.AddWithValue("valorBase", service.ValorBase);
            command.Parameters.AddWithValue("percentualImposto", service.PercentualImposto);
            command.Parameters.AddWithValue("ativo", service.Ativo);
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
