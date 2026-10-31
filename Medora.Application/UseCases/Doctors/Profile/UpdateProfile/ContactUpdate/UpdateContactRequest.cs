using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.UpdateProfile.ContactUpdate;

public record UpdateContactRequest(
    string Phone,
    string? Phone2,
    string? SocialName,
    string? Gender,
    Race Race,
    string? TimeZoneId);
