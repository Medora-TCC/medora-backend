using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Interfaces;

public interface ISoftDeletable
{
    DateTime? DeletedAt { get; set; }
    string? DeletedBy { get; set; }
}
