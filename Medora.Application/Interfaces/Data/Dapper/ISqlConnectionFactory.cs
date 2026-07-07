using System.Data;

namespace Medora.Application.Interfaces.Data.Dapper;

public interface ISqlConnectionFactory
{
    IDbConnection CreateConnection();
}