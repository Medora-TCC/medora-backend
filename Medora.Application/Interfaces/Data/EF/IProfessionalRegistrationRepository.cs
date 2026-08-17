using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.EF;

public interface IProfessionalRegistrationRepository
{
    Task Register(ProfessionalRegistration pr);
}
