using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.WorkerLogs;

public record WorkerLogFilterOptions(
    IReadOnlyList<string> Sources, 
    IReadOnlyList<string> EventTypes, 
    IReadOnlyList<string> Levels);