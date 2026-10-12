using Medora.Application.UseCases.Payments.PayAppointment;

namespace Medora.Api.Tests.UseCases;

public class PayAppointmentInputValidatorTests
{
    private static readonly PayAppointmentInputValidator Validator = new();

    private static PayAppointmentInput Input(string token = "tok", string method = "visa", int installments = 1) =>
        new(Guid.NewGuid(), 1, token, method, installments);

    [Fact]
    public void Valid_Input_Passes() => Assert.True(Validator.Validate(Input()).IsValid);

    [Theory]
    [InlineData("", "visa", 1)]
    [InlineData("tok", "", 1)]
    [InlineData("tok", "visa", 0)]
    [InlineData("tok", "visa", 13)]
    public void Invalid_Input_Fails(string token, string method, int installments) =>
        Assert.False(Validator.Validate(Input(token, method, installments)).IsValid);
}
