using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Appointments.TeleConsentment;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class ConsentTermQueries(ISqlConnectionFactory connectionFactory) : IConsentTermQueries
{
    public async Task<ConsentTermDto?> GetCurrentTerm(ConsentTermType type)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT ct.""{nameof(ConsentTerm.Id)}""      AS ""{nameof(ConsentTermDto.Id)}"",
               ct.""{nameof(ConsentTerm.Title)}""   AS ""{nameof(ConsentTermDto.Title)}"",
               ct.""{nameof(ConsentTerm.Content)}"" AS ""{nameof(ConsentTermDto.Content)}"",
               ct.""{nameof(ConsentTerm.Version)}"" AS ""{nameof(ConsentTermDto.Version)}""
        FROM ""ConsentTerms"" ct
        WHERE ct.""{nameof(ConsentTerm.Type)}"" = @Type
          AND ct.""{nameof(ConsentTerm.InvalidatedAt)}"" IS NULL
          AND ct.""{nameof(ConsentTerm.DeletedAt)}"" IS NULL
        ORDER BY ct.""{nameof(ConsentTerm.CreatedAt)}"" DESC
        LIMIT 1";

        return await connection.QueryFirstOrDefaultAsync<ConsentTermDto>(sql, new { Type = type.ToString() });
    }
}
