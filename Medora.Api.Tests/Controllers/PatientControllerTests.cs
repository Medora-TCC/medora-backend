using Medora.Api.Tests.Seeding;
using Medora.Application.UseCases.Patients.Register.Dtos;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.Extensions.DependencyInjection;
using System;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Bogus;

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
            CnsNumber = "106220219821111",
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

    [Fact]
    public async Task RegisterUser_ShouldRegisterForeigner_WhenIsAnotherCcountry()
    {
        
        var foreigner = new GetForeigner
        {
            BirthCountry = "EUA",
            PassportNumber = "45646",
            PassportIssuerCountry = "EUA",
            NaturalizationDate = new DateOnly(1990,1,1),
            PassportExpirationDate = new DateOnly(2028,1,1),
            PassportIssueDate = new DateOnly(2025,1,1)
        };
        var patient = new RegisterPatient
        {
            Email = "patient@gmail.com",
            Password = "Password!@12",
            Nationality = "EUA",
            Phone = "41995321712",
            Cpf = "10622021982",
            CnsNumber = "106220219821111",
            Race = Race.Yellow,
            Sex = Sex.Male,
            FullName = "teste teste",
            BirthDate = new DateTime(1990, 1, 1),
            Foreigner = foreigner,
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
        var foreigners = await db
            .Foreigners
            .FirstOrDefaultAsync(f => f.PersonId == person.Id);

        Assert.Equal(patient.FullName, person.FullName);
        Assert.Equal(patient.Cpf, person.CPF);
        Assert.Equal(patient.Foreigner.PassportNumber, foreigner.PassportNumber);
    }
    [Fact]
    public async Task RegisterUser_ShouldRegisterLegalGuardian_WhenIsPatientAgeLess18()
    {

        var legalGuardian = new Application.UseCases.Patients.Register.Dtos.LegalGuardian
        {
            cpf = "65844544285",
            Fullname = "TESTE legal",
            RelationShipType = RelationShipType.Father
        };
        var patient = new RegisterPatient
        {
            Email = "patient@gmail.com",
            Password = "Password!@12",
            Nationality = "BR",
            Phone = "41995321712",
            Cpf = "10622021982",
            CnsNumber = "106220219821111",
            Race = Race.Yellow,
            Sex = Sex.Male,
            FullName = "teste teste",
            BirthDate = new DateTime(2015, 1, 1),
            LegalGuardian = legalGuardian,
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
        var patients = await db.Patients.FirstOrDefaultAsync(p => p.PersonId == person.Id);
        Assert.NotNull(patients);
        var legalGuardians = await db
            .LegalGuardians
            .FirstOrDefaultAsync(l => l.PatientId == patients.Id);
        Assert.NotNull(legalGuardians);
        Assert.Equal(patient.FullName, person.FullName);
        Assert.Equal(patient.Cpf, person.CPF);
        Assert.Equal(patient.LegalGuardian.cpf, legalGuardians.CPF);
    }
}
