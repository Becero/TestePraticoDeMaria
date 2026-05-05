using System;
using DeMaria.OsManager.Entities;
using DeMaria.OsManager.Infra;
using Npgsql;

namespace DeMaria.OsManager.Repositories
{
    public class CustomerRepository : RepositoryBase
    {
        public CustomerRepository(DbConnectionFactory connectionFactory, FileLogger logger) : base(connectionFactory, logger)
        {
        }

        public PagedResult<Customer> Search(CustomerFilter filter)
        {
            var result = new PagedResult<Customer>();
            const string sql = @"
select id, nome, documento, tipo, email, telefone, data_cadastro, ativo, count(*) over() as total_count
from cliente
where (@nome is null or nome ilike '%' || @nome || '%')
  and (@documento is null or documento ilike '%' || @documento || '%')
  and (@ativo is null or ativo = @ativo)
order by nome
limit @limit offset @offset;";

            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                AddNullableText(command, "nome", Normalize(filter.Nome));
                AddNullableText(command, "documento", Normalize(filter.Documento));
                AddNullableBoolean(command, "ativo", filter.Ativo);
                command.Parameters.AddWithValue("limit", filter.PageSize);
                command.Parameters.AddWithValue("offset", GetOffset(filter.Page, filter.PageSize));

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.TotalRecords = Convert.ToInt32(reader["total_count"]);
                        result.Items.Add(new Customer
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Nome = reader["nome"].ToString(),
                            Documento = reader["documento"].ToString(),
                            Tipo = (CustomerType)Convert.ToInt32(reader["tipo"]),
                            Email = reader["email"] == DBNull.Value ? null : reader["email"].ToString(),
                            Telefone = reader["telefone"] == DBNull.Value ? null : reader["telefone"].ToString(),
                            DataCadastro = Convert.ToDateTime(reader["data_cadastro"]),
                            Ativo = Convert.ToBoolean(reader["ativo"])
                        });
                    }
                }
            }

            return result;
        }

        public Customer GetById(int id)
        {
            const string sql = @"select id, nome, documento, tipo, email, telefone, data_cadastro, ativo from cliente where id = @id;";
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

                    return new Customer
                    {
                        Id = Convert.ToInt32(reader["id"]),
                        Nome = reader["nome"].ToString(),
                        Documento = reader["documento"].ToString(),
                        Tipo = (CustomerType)Convert.ToInt32(reader["tipo"]),
                        Email = reader["email"] == DBNull.Value ? null : reader["email"].ToString(),
                        Telefone = reader["telefone"] == DBNull.Value ? null : reader["telefone"].ToString(),
                        DataCadastro = Convert.ToDateTime(reader["data_cadastro"]),
                        Ativo = Convert.ToBoolean(reader["ativo"])
                    };
                }
            }
        }

        public int Save(Customer customer)
        {
            try
            {
                using (var connection = ConnectionFactory.CreateConnection())
                {
                    connection.Open();
                    if (customer.Id == 0)
                    {
                        const string insertSql = @"
insert into cliente (nome, documento, tipo, email, telefone, data_cadastro, ativo)
values (@nome, @documento, @tipo, @email, @telefone, @dataCadastro, @ativo)
returning id;";
                        using (var command = new NpgsqlCommand(insertSql, connection))
                        {
                            FillCustomerParameters(command, customer);
                            command.Parameters.AddWithValue("dataCadastro", customer.DataCadastro);
                            return Convert.ToInt32(command.ExecuteScalar());
                        }
                    }

                    const string updateSql = @"
update cliente
set nome = @nome,
    documento = @documento,
    tipo = @tipo,
    email = @email,
    telefone = @telefone,
    ativo = @ativo
where id = @id;";
                    using (var command = new NpgsqlCommand(updateSql, connection))
                    {
                        FillCustomerParameters(command, customer);
                        command.Parameters.AddWithValue("id", customer.Id);
                        command.ExecuteNonQuery();
                        return customer.Id;
                    }
                }
            }
            catch (PostgresException ex)
            {
                Logger.LogError("Erro ao salvar cliente.", ex);
                throw new FriendlyDatabaseException(GetPostgresFriendlyMessage(ex), ex);
            }
        }

        public void Delete(int id)
        {
            try
            {
                using (var connection = ConnectionFactory.CreateConnection())
                using (var command = new NpgsqlCommand("delete from cliente where id = @id;", connection))
                {
                    command.Parameters.AddWithValue("id", id);
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
            catch (PostgresException ex)
            {
                Logger.LogError("Erro ao excluir cliente.", ex);
                throw new FriendlyDatabaseException(GetPostgresFriendlyMessage(ex), ex);
            }
        }

        public Customer[] GetActiveCustomers()
        {
            const string sql = "select id, nome, documento, tipo, email, telefone, data_cadastro, ativo from cliente where ativo = true order by nome;";
            using (var connection = ConnectionFactory.CreateConnection())
            using (var command = new NpgsqlCommand(sql, connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    var items = new System.Collections.Generic.List<Customer>();
                    while (reader.Read())
                    {
                        items.Add(new Customer
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Nome = reader["nome"].ToString(),
                            Documento = reader["documento"].ToString(),
                            Tipo = (CustomerType)Convert.ToInt32(reader["tipo"]),
                            Email = reader["email"] == DBNull.Value ? null : reader["email"].ToString(),
                            Telefone = reader["telefone"] == DBNull.Value ? null : reader["telefone"].ToString(),
                            DataCadastro = Convert.ToDateTime(reader["data_cadastro"]),
                            Ativo = Convert.ToBoolean(reader["ativo"])
                        });
                    }

                    return items.ToArray();
                }
            }
        }

        private static void FillCustomerParameters(NpgsqlCommand command, Customer customer)
        {
            command.Parameters.AddWithValue("nome", customer.Nome);
            command.Parameters.AddWithValue("documento", customer.Documento);
            command.Parameters.AddWithValue("tipo", (int)customer.Tipo);
            var email = command.Parameters.Add("email", NpgsqlTypes.NpgsqlDbType.Varchar);
            email.Value = (object)Normalize(customer.Email) ?? DBNull.Value;
            var telefone = command.Parameters.Add("telefone", NpgsqlTypes.NpgsqlDbType.Varchar);
            telefone.Value = (object)Normalize(customer.Telefone) ?? DBNull.Value;
            command.Parameters.AddWithValue("ativo", customer.Ativo);
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
