using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.UpdateProfile.Foreigner;

public record UpdatePassportRequest(
    string PassportNumber,
    string PassportIssuerCountry,
    string PassportIssueDate,
    string PassportExpirationDate);
