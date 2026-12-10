using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hrm.Attendance.Persistence;
using Hrm.Employee.Contracts;
using Hrm.Leave.Contracts;
using Hrm.Leave.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Tests;

public sealed class ModuleFlowTests(HrmApiFixture fixture) : IClassFixture<HrmApiFixture>
{
    private static readonly JsonSerializerOptions ApiJsonOptions = CreateApiJsonOptions();

    [Fact]
    public async Task EmployeeLeaveAndAttendanceFlows_RespectBusinessRulesAndForeignKeys()
    {
        using var docsResponse = await fixture.Client.GetAsync("/swagger");
        Assert.Equal(HttpStatusCode.OK, docsResponse.StatusCode);
        Assert.Equal("text/html", docsResponse.Content.Headers.ContentType?.MediaType);

        var openApi = await fixture.Client.GetStringAsync("/openapi/v1.json");
        Assert.Contains("/api/employees", openApi, StringComparison.Ordinal);
        Assert.Contains("/api/leave-requests", openApi, StringComparison.Ordinal);
        Assert.Contains("/api/attendance", openApi, StringComparison.Ordinal);

        var firstEmployeeId = await CreateEmployeeAsync("Leave Only");
        var secondEmployeeId = await CreateEmployeeAsync("Attendance Wins");
        var thirdEmployeeId = await CreateEmployeeAsync("Pending And Rejected");
        var firstEmployee = await GetEmployeeAsync(firstEmployeeId);
        var secondEmployee = await GetEmployeeAsync(secondEmployeeId);
        var originalCode = firstEmployee.EmployeeCode;

        using (var duplicateCode = await fixture.Client.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest
            {
                EmployeeCode = firstEmployee.EmployeeCode,
                FullName = "Duplicate Code",
                Email = $"duplicate-code-{Guid.NewGuid():N}@example.test"
            }))
        {
            Assert.Equal(HttpStatusCode.Conflict, duplicateCode.StatusCode);
        }

        using (var duplicateEmail = await fixture.Client.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest
            {
                EmployeeCode = $"TEST-{Guid.NewGuid():N}"[..21],
                FullName = "Duplicate Email",
                Email = firstEmployee.Email
            }))
        {
            Assert.Equal(HttpStatusCode.Conflict, duplicateEmail.StatusCode);
        }

        using (var duplicateUpdateEmail = await fixture.Client.PutAsJsonAsync(
            $"/api/employees/{secondEmployeeId}",
            new UpdateEmployeeRequest
            {
                FullName = secondEmployee.FullName,
                Email = firstEmployee.Email
            }))
        {
            Assert.Equal(HttpStatusCode.Conflict, duplicateUpdateEmail.StatusCode);
        }

        var employees = await fixture.Client.GetFromJsonAsync<List<EmployeeResponse>>(
            "/api/employees");
        Assert.NotNull(employees);
        Assert.Contains(employees, employee => employee.Id == firstEmployeeId);
        Assert.Contains(employees, employee => employee.Id == secondEmployeeId);
        Assert.Contains(employees, employee => employee.Id == thirdEmployeeId);

        using (var updateResponse = await fixture.Client.PutAsJsonAsync(
            $"/api/employees/{firstEmployeeId}",
            new UpdateEmployeeRequest
            {
                FullName = "Updated Name",
                Email = $"updated-{Guid.NewGuid():N}@example.test"
            }))
        {
            Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
            var updated = await updateResponse.Content.ReadFromJsonAsync<EmployeeResponse>();
            Assert.NotNull(updated);
            Assert.Equal(originalCode, updated.EmployeeCode);
            Assert.Equal("Updated Name", updated.FullName);
        }

        var attendanceDate = new DateOnly(2001, 10, 12);
        var firstLeaveId = await CreateLeaveAsync(firstEmployeeId, attendanceDate, attendanceDate);
        var leaveById = await fixture.Client.GetFromJsonAsync<LeaveRequestResponse>(
            $"/api/leave-requests/{firstLeaveId}",
            ApiJsonOptions);
        Assert.NotNull(leaveById);
        Assert.Equal(LeaveRequestStatus.Pending, leaveById.Status);
        var leaveRequests = await fixture.Client.GetFromJsonAsync<List<LeaveRequestResponse>>(
            "/api/leave-requests",
            ApiJsonOptions);
        Assert.NotNull(leaveRequests);
        Assert.Contains(leaveRequests, request => request.Id == firstLeaveId);
        using (var approveResponse = await fixture.Client.PostAsJsonAsync(
            $"/api/leave-requests/{firstLeaveId}/approve",
            new ProcessLeaveRequest { ProcessedByEmployeeId = secondEmployeeId }))
        {
            Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
            var approvedLeave =
                await approveResponse.Content.ReadFromJsonAsync<LeaveRequestResponse>(
                    ApiJsonOptions);
            Assert.NotNull(approvedLeave);
            Assert.Equal(LeaveRequestStatus.Approved, approvedLeave.Status);
            Assert.Equal(secondEmployeeId, approvedLeave.ProcessedByEmployeeId);
            Assert.NotNull(approvedLeave.ProcessedAt);
        }

        var secondLeaveId = await CreateLeaveAsync(secondEmployeeId, attendanceDate, attendanceDate);
        using (var approveSecond = await fixture.Client.PostAsJsonAsync(
            $"/api/leave-requests/{secondLeaveId}/approve",
            new ProcessLeaveRequest { ProcessedByEmployeeId = firstEmployeeId }))
        {
            Assert.Equal(HttpStatusCode.OK, approveSecond.StatusCode);
        }

        using (var invalidDate = await fixture.Client.PostAsJsonAsync(
            "/api/leave-requests",
            new CreateLeaveRequest
            {
                EmployeeId = firstEmployeeId,
                StartDate = attendanceDate,
                EndDate = attendanceDate.AddDays(-1)
            }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, invalidDate.StatusCode);
        }

        using (var unknownEmployee = await fixture.Client.PostAsJsonAsync(
            "/api/leave-requests",
            new CreateLeaveRequest
            {
                EmployeeId = int.MaxValue,
                StartDate = attendanceDate,
                EndDate = attendanceDate
            }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, unknownEmployee.StatusCode);
        }

        var pendingLeaveId = await CreateLeaveAsync(
            thirdEmployeeId,
            attendanceDate,
            attendanceDate);
        using (var invalidProcessor = await fixture.Client.PostAsJsonAsync(
            $"/api/leave-requests/{pendingLeaveId}/approve",
            new ProcessLeaveRequest { ProcessedByEmployeeId = int.MaxValue }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, invalidProcessor.StatusCode);
        }

        var rejectedLeaveId = await CreateLeaveAsync(
            thirdEmployeeId,
            attendanceDate,
            attendanceDate);
        using (var rejectResponse = await fixture.Client.PostAsJsonAsync(
            $"/api/leave-requests/{rejectedLeaveId}/reject",
            new ProcessLeaveRequest { ProcessedByEmployeeId = firstEmployeeId }))
        {
            Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);
            var rejectedLeave =
                await rejectResponse.Content.ReadFromJsonAsync<LeaveRequestResponse>(
                    ApiJsonOptions);
            Assert.NotNull(rejectedLeave);
            Assert.Equal(LeaveRequestStatus.Rejected, rejectedLeave.Status);
            Assert.Equal(firstEmployeeId, rejectedLeave.ProcessedByEmployeeId);
            Assert.NotNull(rejectedLeave.ProcessedAt);
        }

        using (var reprocess = await fixture.Client.PostAsJsonAsync(
            $"/api/leave-requests/{rejectedLeaveId}/approve",
            new ProcessLeaveRequest { ProcessedByEmployeeId = firstEmployeeId }))
        {
            Assert.Equal(HttpStatusCode.Conflict, reprocess.StatusCode);
        }

        using (var record = await fixture.Client.PostAsJsonAsync(
            "/api/attendance",
            new
            {
                EmployeeId = secondEmployeeId,
                Date = attendanceDate,
                CheckInTime = new TimeOnly(8, 30),
                CheckOutTime = (TimeOnly?)new TimeOnly(17, 0)
            }))
        {
            Assert.Equal(HttpStatusCode.Created, record.StatusCode);
        }

        using (var duplicateRecord = await fixture.Client.PostAsJsonAsync(
            "/api/attendance",
            new
            {
                EmployeeId = secondEmployeeId,
                Date = attendanceDate,
                CheckInTime = new TimeOnly(9, 0),
                CheckOutTime = (TimeOnly?)null
            }))
        {
            Assert.Equal(HttpStatusCode.Conflict, duplicateRecord.StatusCode);
        }

        using (var unknownAttendanceEmployee = await fixture.Client.PostAsJsonAsync(
            "/api/attendance",
            new
            {
                EmployeeId = int.MaxValue,
                Date = attendanceDate,
                CheckInTime = new TimeOnly(9, 0),
                CheckOutTime = (TimeOnly?)null
            }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, unknownAttendanceEmployee.StatusCode);
        }

        var attendance = await fixture.Client.GetFromJsonAsync<List<AttendanceItem>>(
            $"/api/attendance?date={attendanceDate:yyyy-MM-dd}");
        Assert.NotNull(attendance);
        Assert.Equal("Nghỉ phép đã duyệt", FindAttendance(attendance, firstEmployeeId).Status);
        Assert.Equal("Đã chấm công", FindAttendance(attendance, secondEmployeeId).Status);
        Assert.Equal("Chưa có dữ liệu", FindAttendance(attendance, thirdEmployeeId).Status);
        Assert.Equal(new TimeOnly(8, 30), FindAttendance(attendance, secondEmployeeId).CheckInTime);
        Assert.Equal(new TimeOnly(17, 0), FindAttendance(attendance, secondEmployeeId).CheckOutTime);

        await AssertForeignKeysEnforcedAsync();
    }

    private async Task<int> CreateEmployeeAsync(string name)
    {
        var suffix = Guid.NewGuid().ToString("N")[..16];
        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest
            {
                EmployeeCode = $"TEST-{suffix}",
                FullName = name,
                Email = $"test-{suffix}@example.test"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        fixture.TrackEmployee(employee.Id);
        return employee.Id;
    }

    private async Task<EmployeeResponse> GetEmployeeAsync(int employeeId)
    {
        var employee = await fixture.Client.GetFromJsonAsync<EmployeeResponse>(
            $"/api/employees/{employeeId}");
        Assert.NotNull(employee);
        return employee;
    }

    private async Task<int> CreateLeaveAsync(int employeeId, DateOnly start, DateOnly end)
    {
        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/leave-requests",
            new CreateLeaveRequest
            {
                EmployeeId = employeeId,
                StartDate = start,
                EndDate = end
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var request = await response.Content.ReadFromJsonAsync<LeaveRequestResponse>(
            ApiJsonOptions);
        Assert.NotNull(request);
        return request.Id;
    }

    private async Task AssertForeignKeysEnforcedAsync()
    {
        await using var contextScope = fixture.Services.CreateAsyncScope();
        var leaveDb = contextScope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        var attendanceDb = contextScope.ServiceProvider.GetRequiredService<AttendanceDbContext>();

        var foreignKeyCount = await leaveDb.Database.SqlQueryRaw<int>(
                """
                SELECT COUNT(*) AS [Value]
                FROM sys.foreign_keys
                WHERE [name] IN (
                    N'FK_LeaveRequests_Employees_EmployeeId',
                    N'FK_LeaveRequests_Employees_ProcessedByEmployeeId',
                    N'FK_AttendanceRecords_Employees_EmployeeId')
                """)
            .SingleAsync();
        Assert.Equal(3, foreignKeyCount);

        const int orphanEmployeeId = int.MaxValue;
        const string pendingStatus = "Pending";
        var testDate = new DateOnly(2001, 10, 12);
        var leaveException = await Assert.ThrowsAsync<SqlException>(() =>
            leaveDb.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [leave].[LeaveRequests] ([EmployeeId], [StartDate], [EndDate], [Status], [ProcessedByEmployeeId], [ProcessedAt]) VALUES ({orphanEmployeeId}, {testDate}, {testDate}, {pendingStatus}, NULL, NULL)"));
        Assert.Equal(547, leaveException.Number);

        var attendanceException = await Assert.ThrowsAsync<SqlException>(() =>
            attendanceDb.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO [attendance].[AttendanceRecords] ([EmployeeId], [Date], [CheckInTime], [CheckOutTime]) VALUES ({orphanEmployeeId}, {testDate}, {new TimeOnly(9, 0)}, NULL)"));
        Assert.Equal(547, attendanceException.Number);
    }

    private static AttendanceItem FindAttendance(
        IEnumerable<AttendanceItem> attendance,
        int employeeId)
    {
        return Assert.Single(attendance, item => item.EmployeeId == employeeId);
    }

    private static JsonSerializerOptions CreateApiJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private sealed record AttendanceItem(
        int EmployeeId,
        string EmployeeCode,
        string FullName,
        DateOnly Date,
        TimeOnly? CheckInTime,
        TimeOnly? CheckOutTime,
        string Status);
}
