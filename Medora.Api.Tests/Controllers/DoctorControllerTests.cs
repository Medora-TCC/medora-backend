using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.EF;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Medora.Api.Tests.Seeding;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Medora.Api.Tests.Controllers;

public class DoctorControllerTests : IntegrationTestBase
{

    public record DefaultApiResponse<T>(string Message, T Data);
    public record ApiProblemDetails(
    string? Title,
    int? Status,
    string? Detail,
    string? Instance,
    Dictionary<string, string[]>? Errors
);

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);
    }

    [Fact]
    public async Task RegisterDoctor_WhenCalled_ReturnsSuccess()
    {
        var request = new DoctorRegistration
        {
            Email = "teste@gmail.com",
            Password = "Senha123@",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            Crm = "12345",
            CrmState = "SP",
        };
        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);

        var content = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");
        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var body = await response.Content.ReadFromJsonAsync<DefaultApiResponse<ResponseDoctor>>(jsonOptions);
        Assert.NotNull(body);
        Assert.Equal(request.Email, body.Data.Email);
        Assert.Equal(request.FullName, body.Data.FullName);
        Assert.Equal(DoctorStatus.Approved, body.Data.Status);
    }

    [Fact]
    public async Task RegisterDoctor_WhenCalledWithNoSpecialtyInDatabase_ReturnsBadRequest()
    {
        var request = new DoctorRegistration
        {
            Email = "teste@gmail.com",
            Password = "Senha123@",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            Crm = "324243",
            CrmState = "SP",
        };

        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);
        var content = await response.Content.ReadAsStringAsync();

        var body = await response.Content.ReadFromJsonAsync<ApiProblemDetails>();

        Assert.False(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");
        Assert.Equal("Não foi possível validar o CRM, por favor verifique se o estado e o CRM e o seu nome estão corretos.", body.Detail);
    }

    [Fact]

    public async Task RegisterDoctor_WhenCalledWithInvalidData_ReturnsBadRequest()
    {
        var request = new DoctorRegistration
        {
            Email = "invalid-email",
            Password = "123456",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            Crm = "12345",
            CrmState = "SP",
        };

        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);
        var content = await response.Content.ReadAsStringAsync();

        Assert.False(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");
    }

    [Fact]
    public async Task RegisterDoctor_WhenCalledWithInvalidPassword_ReturnsBadRequest()
    {
        var request = new DoctorRegistration
        {
            Email = "invalid-email",
            Password = "123456",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            Crm = "12345",
            CrmState = "SP",
        };

        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);
        var content = await response.Content.ReadAsStringAsync();

        Assert.False(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");
    }

    [Fact]
    public async Task RegisterDoctor_WhenCalledWithWrongCrm_ReturnsBadRequest()
    {
        var request = new DoctorRegistration
        {
            Email = "teste@gmail.com",
            Password = "Senha123@",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            Crm = "12345",
            CrmState = "asdaasda",
        };

        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);
        var content = await response.Content.ReadAsStringAsync();

        Assert.False(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");
    }

    [Fact]
    public async Task RegisterDoctor_WhenCalledWithInvalidCrmState_ReturnsBadRequest()
    {
        var request = new DoctorRegistration
        {
            Email = "teste@gmail.com",
            Password = "Senha123@",
            FullName = "Teste",
            Nationality = "BR",
            BirthDate = new DateTime(1990, 1, 1),
            Sex = Sex.Male,
            Race = Race.White,
            Phone = "123456789",
            Cpf = "12345678901",
            Crm = "324243",
            CrmState = "SP",
        };

        var response = await Client.PostAsJsonAsync("api/v1/Doctor", request);
        var content = await response.Content.ReadAsStringAsync();

        var body = await response.Content.ReadFromJsonAsync<ApiProblemDetails>();

        Assert.False(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");
        Assert.Equal("Não foi possível validar o CRM, por favor verifique se o estado e o CRM e o seu nome estão corretos.", body.Detail);
    }
}
