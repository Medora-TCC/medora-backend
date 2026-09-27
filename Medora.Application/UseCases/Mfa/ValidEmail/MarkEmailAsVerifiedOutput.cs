using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Mfa.ValidEmail;

public record MarkEmailAsVerifiedOutput(Guid userId, string accessToken, string refreshToken);
