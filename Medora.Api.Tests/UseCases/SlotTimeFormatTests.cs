using System.Globalization;

namespace Medora.Api.Tests.UseCases;

public class SlotTimeFormatTests
{
    [Fact]
    public void ToString_HHmm_DependsOnCurrentCulture()
    {
        var time = new TimeOnly(8, 30);
        var original = CultureInfo.CurrentCulture;

        try
        {
            // fi-FI pq usa '.' como separador de hora
            CultureInfo.CurrentCulture = new CultureInfo("fi-FI");
            var finnish = time.ToString("HH:mm");

            CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
            var brazilian = time.ToString("HH:mm");

            Assert.Equal("08.30", finnish);
            Assert.Equal("08:30", brazilian);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ToString_WithInvariantCulture_IsStable()
    {
        var time = new TimeOnly(8, 30);
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fi-FI");

            Assert.Equal("08:30", time.ToString("HH:mm", CultureInfo.InvariantCulture));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ToString_HH_IsAlways24Hour()
    {
        var afternoon = new TimeOnly(15, 45);

        Assert.Equal("15:45", afternoon.ToString("HH:mm", CultureInfo.InvariantCulture));
    }
}
