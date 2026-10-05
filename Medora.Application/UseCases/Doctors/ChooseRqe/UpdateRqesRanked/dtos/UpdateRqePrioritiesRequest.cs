using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.ChooseRqe.UpdateRqesRanked.dtos;

public record UpdateRqePrioritiesRequest(IReadOnlyList<long> SpecialtyIds);
