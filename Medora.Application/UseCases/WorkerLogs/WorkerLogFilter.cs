using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.WorkerLogs;


public record WorkerLogFilter(
    DateTime? From,
    DateTime? To, 
    string? Level,
    string? Source,
    string? EventType,
    Guid? DoctorId,
    string? CorrelationId,
    string? Search,
    int Page, 
    int PageSize);
