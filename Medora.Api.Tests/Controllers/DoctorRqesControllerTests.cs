using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose.Dtos;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Api.Tests.Controllers;

public class DoctorRqesControllerTests : IntegrationTestBase
{
    private const string GetUrl = "api/v1/Doctor/me/rqes";
    private const string PatchUrl = "api/v1/Doctor/me/rqes/priorities";

    private Guid _doctorUserId;
    private string _doctorFullName = string.Empty;
    private List<long> _doctorSpecialtyIds = new();
    private long _foreignSpecialtyId;

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var specialties = await db.Specialties.OrderBy(s => s.Id).Take(5).ToListAsync();

        var doctor = new DoctorFaker(doctorRole).Generate();
        db.Doctors.Add(doctor);

        foreach (var specialty in specialties.Take(4))
        {
            var rqeDoctor = new RqeDoctor
            {
                DoctorId = doctor.Id,
                SpecialtyId = specialty.Id,
            };
            rqeDoctor.SetRqeCode($"{specialty.Id}");


            db.RqeDoctors.Add(rqeDoctor);
        }

        await db.SaveChangesAsync();

        _doctorUserId = doctor.Person.UserId;
        _doctorFullName = doctor.Person.FullName;
        _doctorSpecialtyIds = specialties.Take(4).Select(s => s.Id).ToList();
        _foreignSpecialtyId = specialties[4].Id;
    }


    private void AuthenticateAsDoctor()
    {
        using var scope = Factory.Services.CreateScope(); 
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtService>();
        var token = jwtService.GenerateAccessToken(_doctorUserId.ToString(), "DOCTOR");

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<Dictionary<long, short?>> GetPrioritiesFromDb()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.RqeDoctors
            .AsNoTracking()
            .Where(r => _doctorSpecialtyIds.Contains(r.SpecialtyId))
            .ToDictionaryAsync(r => r.SpecialtyId, r => r.Priority);
    }

    private Task<HttpResponseMessage> PatchPriorities(params long[] specialtyIds) =>
        Client.PatchAsJsonAsync(PatchUrl, new { specialtyIds });


    [Fact]
    public async Task GetRqes_WhenAuthenticated_ReturnsDoctorNameAndRqesWithoutPriority()
    {
        AuthenticateAsDoctor();

        var response = await Client.GetAsync(GetUrl);
        var content = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Status: {response.StatusCode} | Body: {content}");

        var body = await response.Content.ReadFromJsonAsync<DoctorRqesOutput>();
        Assert.NotNull(body);
        Assert.Equal(_doctorFullName, body.DoctorName);
        Assert.Equal(4, body.Rqes.Count);
        Assert.All(body.Rqes, r => Assert.Null(r.Priority));
        Assert.DoesNotContain(body.Rqes, r => r.SpecialtyId == _foreignSpecialtyId);
    }

    [Fact]
    public async Task GetRqes_AfterSavingPriorities_ReturnsRankedRqesFirst()
    {
        AuthenticateAsDoctor();
        var (first, second) = (_doctorSpecialtyIds[2], _doctorSpecialtyIds[0]);
        await PatchPriorities(first, second);

        var body = await Client.GetFromJsonAsync<DoctorRqesOutput>(GetUrl);

        Assert.NotNull(body);
        Assert.Equal(first, body.Rqes[0].SpecialtyId);
        Assert.Equal((short)1, body.Rqes[0].Priority);
        Assert.Equal(second, body.Rqes[1].SpecialtyId);
        Assert.Equal((short)2, body.Rqes[1].Priority);
    }

    [Theory]
    [InlineData(GetUrl)]
    [InlineData("api/v1/Doctor/me/dashboard")]
    [InlineData("api/v1/Doctor/me/dashboard/weekly-flow")]
    public async Task MeEndpoints_WithoutToken_ReturnUnauthorized(string url)
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task PatchPriorities_WithValidList_SavesOrderInDatabase()
    {
        AuthenticateAsDoctor();
        var first = _doctorSpecialtyIds[3];
        var second = _doctorSpecialtyIds[1];

        var response = await PatchPriorities(first, second);
        var content = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.NoContent, $"Status: {response.StatusCode} | Body: {content}");

        var priorities = await GetPrioritiesFromDb();
        Assert.Equal((short)1, priorities[first]);
        Assert.Equal((short)2, priorities[second]);
        Assert.Null(priorities[_doctorSpecialtyIds[0]]);
        Assert.Null(priorities[_doctorSpecialtyIds[2]]);
    }

    [Fact]
    public async Task PatchPriorities_WhenReordering_ReplacesPreviousPriorities()
    {
        AuthenticateAsDoctor();
        var (a, b, c) = (_doctorSpecialtyIds[0], _doctorSpecialtyIds[1], _doctorSpecialtyIds[2]);

        await PatchPriorities(a, b, c);
        var response = await PatchPriorities(c, a);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var priorities = await GetPrioritiesFromDb();
        Assert.Equal((short)1, priorities[c]);
        Assert.Equal((short)2, priorities[a]);
        Assert.Null(priorities[b]);
    }


    [Fact]
    public async Task PatchPriorities_WithMoreThanThree_ReturnsBadRequestAndKeepsDatabase()
    {
        AuthenticateAsDoctor();

        var response = await PatchPriorities(_doctorSpecialtyIds.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.All(await GetPrioritiesFromDb(), p => Assert.Null(p.Value));
    }

    [Fact]
    public async Task PatchPriorities_WithDuplicatedIds_ReturnsBadRequest()
    {
        AuthenticateAsDoctor();
        var id = _doctorSpecialtyIds[0];

        var response = await PatchPriorities(id, id);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.All(await GetPrioritiesFromDb(), p => Assert.Null(p.Value));
    }

    [Fact]
    public async Task PatchPriorities_WithSpecialtyNotOwnedByDoctor_ReturnsBadRequest()
    {
        AuthenticateAsDoctor();

        var response = await PatchPriorities(_doctorSpecialtyIds[0], _foreignSpecialtyId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.All(await GetPrioritiesFromDb(), p => Assert.Null(p.Value));
    }

    [Fact]
    public async Task PatchPriorities_WithEmptyList_ReturnsBadRequest()
    {
        AuthenticateAsDoctor();

        var response = await PatchPriorities();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PatchPriorities_WithoutToken_ReturnsUnauthorized()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await PatchPriorities(_doctorSpecialtyIds[0]);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}