using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.WeekFlow.dtos;

public record WeekFlowDayItem(int DayOfWeek, long Count);
