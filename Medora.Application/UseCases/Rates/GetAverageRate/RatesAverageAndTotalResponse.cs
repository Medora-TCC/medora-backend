using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Rates.GetAvaregeRate;

public record RatesAverageAndTotalResponse(long Total, decimal? Average);
