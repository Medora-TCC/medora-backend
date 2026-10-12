using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos;

public record ContextDoctor(Guid DoctorId, string DoctorName, string? TimeZoneId);
