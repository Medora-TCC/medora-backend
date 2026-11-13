using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Audit;

public record AuditPage(IReadOnlyList<AuditEntryItem> Items, long Total);
