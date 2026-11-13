using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Medora.Api.Tests.UseCases;

public class TeleconsultationPriceHelperTests
{
    [Fact]
    public async Task Resolve_WithDoctorPrice_UsesDoctorPrice()
    {
        var helper = Create(doctorPrice: 300m, defaultPrice: "150");

        Assert.Equal(300m, await helper.Resolve(Guid.NewGuid()));
    }

    [Fact]
    public async Task Resolve_WithoutDoctorPrice_UsesDefault()
    {
        var helper = Create(doctorPrice: null, defaultPrice: "150.50");

        Assert.Equal(150.50m, await helper.Resolve(Guid.NewGuid()));
    }

    [Fact]
    public async Task Resolve_WithoutAnyPrice_Throws()
    {
        var helper = Create(doctorPrice: null, defaultPrice: null);

        await Assert.ThrowsAsync<ConflictException>(() => helper.Resolve(Guid.NewGuid()));
    }

    private static TeleconsultationPriceHelper Create(decimal? doctorPrice, string? defaultPrice)
    {
        var settings = new Dictionary<string, string?> { [TeleconsultationPriceHelper.DefaultPriceKey] = defaultPrice };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        return new TeleconsultationPriceHelper(new StubRepository(doctorPrice), configuration);
    }

    private sealed class StubRepository(decimal? doctorPrice) : IAppointmentRepository
    {
        public Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId) => Task.FromResult(doctorPrice);

        public Task AddAsync(Appointment appointment) => throw new NotSupportedException();

        public Task<Appointment?> GetByIdAsync(long appointmentId) => throw new NotSupportedException();

        public Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end) =>
            throw new NotSupportedException();

        public Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId) => throw new NotSupportedException();

        public Task AddPaymentAsync(Payment payment) => throw new NotSupportedException();

        public Task<List<Appointment>> GetAwaitingConfirmationPastDeadlineAsync(DateTimeOffset authorizedBefore, DateTimeOffset now) =>
            throw new NotSupportedException();
    }
}
