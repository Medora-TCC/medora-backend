using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Audit;

public record AuditFilter(
    DateTime? From,
    DateTime? To, 
    Guid? UserId, 
    string? Process,
    string? ResourceType, 
    string? ResourceId, 
    AuditResult? Result,
    string? TraceId,
    string? Endpoint,
    string? HttpMethod,
    int Page, 
    int PageSize);
