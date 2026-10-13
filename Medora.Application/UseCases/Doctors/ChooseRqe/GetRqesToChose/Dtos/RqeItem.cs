using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose.Dtos;

public record RqeItem(long SpecialtyId, string SpecialtyName, string RqeCode, short? Priority);

