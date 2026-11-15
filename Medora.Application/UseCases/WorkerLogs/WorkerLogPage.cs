using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.WorkerLogs;

public record WorkerLogPage(IReadOnlyList<WorkerLogItem> Items, long Total);