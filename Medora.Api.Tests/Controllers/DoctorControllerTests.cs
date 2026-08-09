using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Api.Tests.Controllers;

public class DoctorControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task RegisterDoctor_WhenCalled_ReturnsSuccess()
    {
        var request = new DoctorRegistration
        {
            Email = "teste@gmail.com",
            Password = "123456",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            RqeNumber = "123456",
            Crm = "12345",
            CrmState = "SP",
        };
    }
}
