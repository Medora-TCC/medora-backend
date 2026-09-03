using Bogus;

namespace Medora.Api.Tests.Fakers;

public static class FakerExtensions
{
    public static string Cpf(this Faker faker)
    {
        var numbers = faker.Random.Digits(9).ToArray();
        var d1 = CalculateDigit(numbers, 10);
        var d2 = CalculateDigit(numbers.Append(d1).ToArray(), 11);
        return string.Concat(numbers.Concat(new[] { d1, d2 }));
    }

    private static int CalculateDigit(int[] numbers, int firstWeight)
    {
        var sum = numbers.Select((n, i) => n * (firstWeight - i)).Sum();
        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}