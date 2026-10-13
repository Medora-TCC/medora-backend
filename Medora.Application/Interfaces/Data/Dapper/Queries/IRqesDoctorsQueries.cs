using Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IRqesDoctorsQueries
{
    Task<DoctorRqesOutput?> GetRqesToChoose(string userId);
}
