using Medora.Application.UseCases.Doctors.Register.CrmRqeData;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.ExternalApis;

public interface ICouncilValidationService
{
    Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(string inscription, string name, string uf);
}
