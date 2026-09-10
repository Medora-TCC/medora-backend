using Medora.Api.Tests.Seeding;
using Medora.Application.UseCases.Patients.Register.Dtos;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.EF;
using Microsoft.Extensions.DependencyInjection;
using System;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;

namespace Medora.Api.Tests.Controllers;

public class PatientControllerTests : IntegrationTestBase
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
    public async Task RegisterPatient_WhenCalled_ReturnSuccess()
    {
        var patient = new RegisterPatient
        {
            Email = "patient@gmail.com",
            Password = "Password!@12",
            Nationality = "BR",
            Phone = "41995321712",
            Cpf = "10622021982",
            CnsNumber = "10622021982",
            Race = Race.Yellow,
            Sex = Sex.Male,
            FullName = "teste teste",
            BirthDate = new DateTime(1990, 1, 1),
        };

        var response = await Client.PostAsJsonAsync("api/Patient", patient);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Status: {response.StatusCode} | Body: {content}");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == patient.Email);
        Assert.NotNull(user);

        var person = await db.People.FirstOrDefaultAsync(p => p.UserId == user.Id);
        Assert.NotNull(person);
        Assert.Equal(patient.FullName, person.FullName);
        Assert.Equal(patient.Cpf, person.CPF);
    }
}
