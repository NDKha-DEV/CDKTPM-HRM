using Hrm.Leave.Contracts;
using Hrm.Leave.Endpoints;
using Hrm.Leave.Persistence;
using Hrm.Leave.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Leave;

public static class LeaveModule
{
    public static IServiceCollection AddLeaveModule(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<LeaveDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<LeaveService>();
        services.AddScoped<ILeaveService>(
            provider => provider.GetRequiredService<LeaveService>());
        services.AddScoped<ILeaveDirectory>(
            provider => provider.GetRequiredService<LeaveService>());
        return services;
    }
}
