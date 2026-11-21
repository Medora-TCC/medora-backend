using Medora.Application.UseCases.Doctors.Profile.OfficeAddress;

namespace Medora.Api.Tests.UseCases;

public class DoctorAddressRequestValidatorTests
{
    private static readonly DoctorAddressRequestValidator Validator = new();

    private static DoctorAddressRequest Request(
        string postalCode = "80020310",
        string street = "Rua XV de Novembro",
        string number = "1000",
        string neighborhood = "Centro",
        string city = "Curitiba",
        string state = "PR",
        string? complement = null) =>
        new(street, number, neighborhood, city, state, postalCode, complement);

    [Fact]
    public void Valid_Address_Passes() => Assert.True(Validator.Validate(Request()).IsValid);

    [Theory]
    [InlineData("S/N")]
    [InlineData("s/n")]
    [InlineData("120A")]
    [InlineData("12-B")]
    public void Accepted_Numbers_Pass(string number) =>
        Assert.True(Validator.Validate(Request(number: number)).IsValid);

    [Fact]
    public void City_With_Accent_And_Apostrophe_Passes() =>
        Assert.True(Validator.Validate(Request(city: "Santa Bárbara d'Oeste", state: "SP")).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("8002031")]
    [InlineData("80020-310")]
    [InlineData("00000000")]
    [InlineData("abcdefgh")]
    public void Invalid_PostalCode_Fails(string postalCode) =>
        Assert.False(Validator.Validate(Request(postalCode: postalCode)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("Ru")]
    [InlineData("12345")]
    public void Invalid_Street_Fails(string street) =>
        Assert.False(Validator.Validate(Request(street: street)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("123456789")]
    public void Invalid_Number_Fails(string number) =>
        Assert.False(Validator.Validate(Request(number: number)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("Curitiba 2")]
    public void Invalid_City_Fails(string city) =>
        Assert.False(Validator.Validate(Request(city: city)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("XX")]
    [InlineData("PRR")]
    public void Invalid_State_Fails(string state) =>
        Assert.False(Validator.Validate(Request(state: state)).IsValid);

    [Fact]
    public void Too_Long_Complement_Fails() =>
        Assert.False(Validator.Validate(Request(complement: new string('x', 101))).IsValid);

    [Fact]
    public void Null_Fields_Fail_Without_Throwing() =>
        Assert.False(Validator.Validate(new DoctorAddressRequest(null!, null!, null!, null!, null!, null!, null)).IsValid);
}
