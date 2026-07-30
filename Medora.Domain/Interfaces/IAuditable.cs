using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Interfaces;

public interface IAuditable
{
    DateTime CreatedAt { get; set; }

    DateTime UpdatedAt { get; set; }

}
