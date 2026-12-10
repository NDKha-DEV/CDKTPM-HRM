using Hrm.Employee.Contracts;
using Hrm.Employee.Endpoints;
using Hrm.Employee.Persistence;
using Hrm.Employee.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Employee;

public static class EmployeeModule
{
    public static IServiceCollection AddEmployeeModule(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<EmployeeDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<EmployeeService>();
        services.AddScoped<IEmployeeService>(
            provider => provider.GetRequiredService<EmployeeService>());
        services.AddScoped<IEmployeeDirectory>(
            provider => provider.GetRequiredService<EmployeeService>());
        return services;
    }
}
