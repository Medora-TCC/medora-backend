using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.PatchProfile;

public record UpdateAboutRequest(string? Bio, List<string> Languages);
