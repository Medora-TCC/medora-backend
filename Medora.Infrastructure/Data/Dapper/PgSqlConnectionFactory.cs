using System.Data;
using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Npgsql;

namespace Medora.Infrastructure.Data.Dapper;

public class PgSqlConnectionFactory(string connectionString) : ISqlConnectionFactory
{
    static PgSqlConnectionFactory()
    {
        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
        SqlMapper.AddTypeHandler(new TimeOnlyTypeHandler());
    }

    private readonly string _connectionString = connectionString;

    public IDbConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(_connectionString);
        return connection;
    }
}
