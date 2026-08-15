using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;

public record ResponseDoctor(
    Guid Id,
    string fullName,
    string Email,
    List<RqeResponse> rqe,
    List<CrmsResponse> crm);
