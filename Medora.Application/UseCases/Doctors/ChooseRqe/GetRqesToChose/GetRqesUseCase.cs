using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose;

public class GetRqesUseCase(IRqesDoctorsQueries rqesDoctorsQueries)
{
    public async Task<DoctorRqesOutput> Execute(string userId)
    {
        var rqes = await rqesDoctorsQueries.GetRqesToChoose(userId)
        ?? throw new NotFoundException("Não foi possível encontrar os RQEs desse médico.");

        return rqes;
    }
}
