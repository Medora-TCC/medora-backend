using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.EF;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Medora.Api.Tests.Controllers;

public class DoctorControllerTests : IntegrationTestBase
{
    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedBaseAsync(db);
    }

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
        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);

        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");

        var body = await response.Content.ReadFromJsonAsync<DoctorRegistration>();
        Assert.NotNull(body);
        Assert.Equal(request.Email, body.Email);
        Assert.Equal(request.FullName, body.FullName);
    }
}
