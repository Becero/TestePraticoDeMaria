using System;
using DeMaria.OsManager.Infra;
using Npgsql;
using NpgsqlTypes;

namespace DeMaria.OsManager.Repositories
{
    public abstract class RepositoryBase
    {
        protected RepositoryBase(DbConnectionFactory connectionFactory, FileLogger logger)
        {
            ConnectionFactory = connectionFactory;
            Logger = logger;
        }

        protected DbConnectionFactory ConnectionFactory { get; private set; }

        protected FileLogger Logger { get; private set; }

        protected static int GetOffset(int page, int pageSize)
        {
            return Math.Max(page - 1, 0) * pageSize;
        }

        protected static string GetPostgresFriendlyMessage(PostgresException exception)
        {
            switch (exception.SqlState)
            {
                case "23505":
                    return "Registro duplicado. Verifique os dados informados.";
                case "23503":
                    return "Operacao nao permitida por vinculos existentes.";
                case "23514":
                    return "Dados invalidos para a operacao.";
                default:
                    return "Falha ao executar operacao no banco de dados.";
            }
        }

        protected static void AddNullableText(NpgsqlCommand command, string parameterName, string value)
        {
            var parameter = command.Parameters.Add(parameterName, NpgsqlDbType.Varchar);
            parameter.Value = string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value;
        }

        protected static void AddNullableBoolean(NpgsqlCommand command, string parameterName, bool? value)
        {
            var parameter = command.Parameters.Add(parameterName, NpgsqlDbType.Boolean);
            parameter.Value = value.HasValue ? (object)value.Value : DBNull.Value;
        }

        protected static void AddNullableInteger(NpgsqlCommand command, string parameterName, int? value)
        {
            var parameter = command.Parameters.Add(parameterName, NpgsqlDbType.Integer);
            parameter.Value = value.HasValue ? (object)value.Value : DBNull.Value;
        }

        protected static void AddNullableTimestamp(NpgsqlCommand command, string parameterName, DateTime? value)
        {
            var parameter = command.Parameters.Add(parameterName, NpgsqlDbType.Timestamp);
            parameter.Value = value.HasValue ? (object)value.Value : DBNull.Value;
        }
    }
}
