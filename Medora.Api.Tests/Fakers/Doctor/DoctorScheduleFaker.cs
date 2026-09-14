using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Fakers.Doctor;

public class DoctorScheduleFaker : Faker<DoctorSchedule>
{
    public Medora.Domain.Models.Doctor Doctor { get; }
    private static readonly int[] SlotDurations = {15, 30 ,60};
    
    

    public DoctorScheduleFaker(Medora.Domain.Models.Doctor doctor, DayOfWeek weekDay, AvailabilityType? type = null) : base ("pt_BR")
    {
        Doctor = doctor;
        
        RuleFor(a => a.Doctor, f => Doctor);
        RuleFor(a => a.DoctorId, (f, a) => a.Doctor.Id);
        RuleFor(a => a.CreatedAt, f => DateTime.UtcNow);
        RuleFor(a => a.UpdatedAt, f => DateTime.UtcNow);


        FinishWith((f, s) =>
        {
            var slotDuration = f.PickRandom(SlotDurations);

            var possibleWindows = new[] { 2, 3, 4 }
                .Where(hours => (hours * 60) % slotDuration == 0)
                .ToArray();
            var windowHours = f.PickRandom(possibleWindows);

            var startHour = f.Random.Int(7, 18 - windowHours);
            
            s.SetRecurringAvailability(
                    weekDay: weekDay,
                    startTime: new TimeOnly(startHour, 0),
                    endTime: new TimeOnly(startHour + windowHours, 0),
                    slotDurationMinutes: slotDuration,
                    recurrenceStartDate: new DateOnly(2026, 1, 1),
                    recurrenceEndDate: null,
                    type:  type ?? f.PickRandom<AvailabilityType>(),
                    timeZoneId: DoctorSchedule.DefaultTimeZoneId);
        });
    }
}