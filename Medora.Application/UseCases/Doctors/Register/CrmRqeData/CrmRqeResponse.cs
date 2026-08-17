using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Register.CrmRqeData;

public record CrmRqeResponse(
    IEnumerable<string> Crms,
    IEnumerable<string> Rqes,
    bool Situation);

