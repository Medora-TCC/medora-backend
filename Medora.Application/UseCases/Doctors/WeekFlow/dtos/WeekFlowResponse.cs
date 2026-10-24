using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.WeekFlow.dtos;

public record WeekFlowResponse(WeekFlowPeriod Period, IReadOnlyList<WeekFlowDayItem> Days);
