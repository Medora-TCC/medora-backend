using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;

public record ResponseDoctor(
    Guid Id,
    DoctorStatus doctorStatus);
