namespace Medora.Application.UseCases.Doctors.ListDoctors;

public record ListDoctorsInput(
    double? Latitude = null,
    double? Longitude = null);
