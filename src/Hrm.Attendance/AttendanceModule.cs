using Hrm.Attendance.Endpoints;
using Hrm.Attendance.Persistence;
using Hrm.Attendance.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Attendance;

public static class AttendanceModule
{
    public static IServiceCollection AddAttendanceModule(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AttendanceDbContext>(
            options => options.UseSqlServer(connectionString));
        services.AddScoped<IAttendanceService, AttendanceService>();
        return services;
    }
}
