using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose.Dtos;

public record DoctorRqesOutput(string DoctorName, string Email, IReadOnlyList<RqeItem> Rqes);
