using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using StudentFeeLedger.Application.Interfaces.Services;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IProgramService, ProgramService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
