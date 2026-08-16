using System.Reflection;
using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Auth.Logout;
using Medora.Application.UseCases.Auth.RefreshToken;
using Medora.Application.UseCases.DoctorSchedule.CreateBlock;
using Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;
using Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;
using Medora.Application.UseCases.DoctorSchedule.RemoveBlock;
using Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;
using Medora.Application.UseCases.Communications;
using Medora.Application.UseCases.Mfa.InitiateMfa;
using Medora.Application.UseCases.Mfa.VerifyMfa;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Application.Configuration;

public static class ApplicationModule
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddAutoMapper(_ => { },Assembly.GetExecutingAssembly());
        
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        
        // Auth
        services.AddScoped<LoginUseCase>();
        services.AddScoped<RefreshUseCase>();
        services.AddScoped<LogoutUseCase>();

        // DoctorSchedule
        services.AddScoped<GetDoctorDailyScheduleUseCase>();
        services.AddScoped<GetDoctorAvailableSlotsUseCase>();
        services.AddScoped<CreateRecurringScheduleUseCase>();
        services.AddScoped<CreateBlockUseCase>();
        services.AddScoped<RemoveBlockUseCase>();
        services.AddScoped<UpdateRecurringScheduleUseCase>();
        services.AddScoped<CreateSpecificAvailabilityUseCase>();
        
        // Communications
        services.AddScoped<SendEmailUseCase>();
        
        // Mfa
        services.AddScoped<InitiateMfaUseCase>();
        services.AddScoped<VerifyMfaUseCase>();
        services.AddScoped<SendVerificationEmailHelper>();
        services.AddScoped<CurrentDoctorHelper>();
    }
}