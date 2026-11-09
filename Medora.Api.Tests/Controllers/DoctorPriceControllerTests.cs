using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Helpers;
using Medora.Application.UseCases.Doctors.GetDoctorDetail;
using Medora.Application.UseCases.Doctors.ListDoctors;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Medora.Api.Tests.Controllers;

public class DoctorPriceControllerTests : IntegrationTestBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private Guid _pricedDoctorId;
    private Guid _unpricedDoctorId;
    private Guid _inPersonDoctorId;

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");

        var priced = new DoctorFaker(doctorRole).Generate();
        priced.SetTeleconsultationPrice(180m);
        var unpriced = new DoctorFaker(doctorRole).Generate();
        var inPerson = new DoctorFaker(doctorRole).Generate();
        inPerson.SetTeleconsultationPrice(90m);

        db.Doctors.AddRange(priced, unpriced, inPerson);
        await db.SaveChangesAsync();

        db.DoctorSchedules.AddRange(
            new DoctorScheduleFaker(priced, DayOfWeek.Monday, AvailabilityType.Online).Generate(),
            new DoctorScheduleFaker(unpriced, DayOfWeek.Tuesday, AvailabilityType.Any).Generate(),
            new DoctorScheduleFaker(inPerson, DayOfWeek.Wednesday, AvailabilityType.InPerson).Generate());
        await db.SaveChangesAsync();

        _pricedDoctorId = priced.Id;
        _unpricedDoctorId = unpriced.Id;
        _inPersonDoctorId = inPerson.Id;
    }

    // o preço padrão vem da configuração do ambiente; o teste confere contra o mesmo valor
    private decimal? DefaultPrice()
    {
        var configuration = Factory.Services.GetRequiredService<IConfiguration>();

        return decimal.TryParse(configuration[TeleconsultationPriceHelper.DefaultPriceKey], NumberStyles.Number,
            CultureInfo.InvariantCulture, out var price) && price > 0
            ? price
            : null;
    }

    private async Task<Dictionary<Guid, DoctorListItemOutput>> ListById()
    {
        var items = await Client.GetFromJsonAsync<List<DoctorListItemOutput>>("api/v1/Doctor", Json);
        Assert.NotNull(items);
        return items.ToDictionary(i => i.Id);
    }

    [Fact]
    public async Task List_ShowsDoctorsOwnTeleconsultationPrice()
    {
        var doctors = await ListById();

        Assert.Equal(180m, doctors[_pricedDoctorId].TeleconsultationPrice);
    }

    [Fact]
    public async Task List_FallsBackToDefaultPriceForOnlineDoctorWithoutPrice()
    {
        var doctors = await ListById();

        Assert.Equal(DefaultPrice(), doctors[_unpricedDoctorId].TeleconsultationPrice);
    }

    [Fact]
    public async Task List_HasNoPriceForInPersonOnlyDoctor()
    {
        var doctors = await ListById();

        Assert.False(doctors[_inPersonDoctorId].Online);
        Assert.Null(doctors[_inPersonDoctorId].TeleconsultationPrice);
    }

    [Fact]
    public async Task Detail_ShowsTheSamePriceAsTheList()
    {
        var detail = await Client.GetFromJsonAsync<GetDoctorDetailOutput>($"api/v1/Doctor/{_pricedDoctorId}", Json);

        Assert.NotNull(detail);
        Assert.Equal(180m, detail.TeleconsultationPrice);
    }
}
