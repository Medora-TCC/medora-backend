using System.Data;
using Medora.Application.Interfaces.Data.Dapper;
using Npgsql;

namespace Medora.Infrastructure.Data.Dapper;

public class PgSqlConnectionFactory(string readOnlyConnectionString) : ISqlConnectionFactory
{
    private readonly string _readOnlyConnectionString = readOnlyConnectionString;
    
    public IDbConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(_readOnlyConnectionString);
        connection.Open();
        return connection;
    }
}