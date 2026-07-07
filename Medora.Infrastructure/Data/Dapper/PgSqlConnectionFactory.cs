using System.Data;
using Medora.Application.Interfaces.Data.Dapper;
using Npgsql;

namespace Medora.Infrastructure.Data.Dapper;

public class PgSqlConnectionFactory(string connectionString) : ISqlConnectionFactory
{
    private readonly string _connectionString = connectionString;
    
    public IDbConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
}