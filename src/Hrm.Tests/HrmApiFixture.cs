using Hrm.Attendance.Persistence;
using Hrm.Employee.Persistence;
using Hrm.Leave.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Tests;

public sealed class HrmApiFixture : IAsyncLifetime
{
    private readonly List<int> _employeeIds = [];
    private readonly WebApplicationFactory<Program> _factory;

    public HrmApiFixture()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            var testConnectionString = Environment.GetEnvironmentVariable(
                "HRM_TEST_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(testConnectionString))
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:HrmDb"] = testConnectionString
                    }));
            }
        });
    }

    public HttpClient Client { get; private set; } = null!;
    public IServiceProvider Services => _factory.Services;

    public async Task InitializeAsync()
    {
        Client = _factory.CreateClient();
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider
            .GetRequiredService<EmployeeDbContext>()
            .Database.MigrateAsync();
        await scope.ServiceProvider
            .GetRequiredService<LeaveDbContext>()
            .Database.MigrateAsync();
        await scope.ServiceProvider
            .GetRequiredService<AttendanceDbContext>()
            .Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_employeeIds.Count > 0)
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var attendance = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
            var leave = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
            var employee = scope.ServiceProvider.GetRequiredService<EmployeeDbContext>();

            foreach (var employeeId in _employeeIds.Distinct())
            {
                await attendance.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [attendance].[AttendanceRecords] WHERE [EmployeeId] = {employeeId}");
                await leave.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [leave].[LeaveRequests] WHERE [EmployeeId] = {employeeId} OR [ProcessedByEmployeeId] = {employeeId}");
                await employee.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [employee].[Employees] WHERE [Id] = {employeeId}");
            }
        }

        Client?.Dispose();
        await _factory.DisposeAsync();
    }

    public void TrackEmployee(int employeeId) => _employeeIds.Add(employeeId);
}
