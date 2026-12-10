using Hrm.Attendance.Entities;
using Hrm.Attendance.Persistence;
using Hrm.Employee.Contracts;
using Hrm.Leave.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Attendance.Services;

internal interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceResponse>> GetForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken);

    Task<AttendanceResponse> RecordAsync(
        RecordAttendanceRequest request,
        CancellationToken cancellationToken);
}

internal sealed class AttendanceResponse(
    int employeeId,
    string employeeCode,
    string fullName,
    DateOnly date,
    TimeOnly? checkInTime,
    TimeOnly? checkOutTime,
    string status)
{
    public int EmployeeId { get; } = employeeId;
    public string EmployeeCode { get; } = employeeCode;
    public string FullName { get; } = fullName;
    public DateOnly Date { get; } = date;
    public TimeOnly? CheckInTime { get; } = checkInTime;
    public TimeOnly? CheckOutTime { get; } = checkOutTime;
    public string Status { get; } = status;
}

internal sealed record RecordAttendanceRequest
{
    public required int EmployeeId { get; init; }
    public required DateOnly Date { get; init; }
    public required TimeOnly CheckInTime { get; init; }
    public TimeOnly? CheckOutTime { get; init; }
}

internal sealed class AttendanceService(
    AttendanceDbContext dbContext,
    IEmployeeDirectory employeeDirectory,
    ILeaveDirectory leaveDirectory) : IAttendanceService
{
    public async Task<IReadOnlyList<AttendanceResponse>> GetForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var employees = await employeeDirectory.GetAllAsync(cancellationToken);
        var records = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.AttendanceDate == date)
            .ToDictionaryAsync(record => record.EmployeeId, cancellationToken);
        var approvedLeaves = await leaveDirectory.GetApprovedForDateAsync(date, cancellationToken);
        var employeesOnApprovedLeave = approvedLeaves
            .Select(leave => leave.EmployeeId)
            .ToHashSet();

        return employees
            .Select(employee =>
            {
                if (records.TryGetValue(employee.Id, out var record))
                {
                    return new AttendanceResponse(
                        employee.Id,
                        employee.EmployeeCode,
                        employee.FullName,
                        date,
                        record.CheckInTime,
                        record.CheckOutTime,
                        "Đã chấm công");
                }

                return employeesOnApprovedLeave.Contains(employee.Id)
                    ? new AttendanceResponse(
                        employee.Id,
                        employee.EmployeeCode,
                        employee.FullName,
                        date,
                        null,
                        null,
                        "Nghỉ phép đã duyệt")
                    : new AttendanceResponse(
                        employee.Id,
                        employee.EmployeeCode,
                        employee.FullName,
                        date,
                        null,
                        null,
                        "Chưa có dữ liệu");
            })
            .ToArray();
    }

    public async Task<AttendanceResponse> RecordAsync(
        RecordAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        var employee = await employeeDirectory.GetByIdAsync(request.EmployeeId, cancellationToken)
            ?? throw new ArgumentException("Employee does not exist.");

        if (await dbContext.AttendanceRecords.AnyAsync(
                record => record.EmployeeId == request.EmployeeId
                    && record.AttendanceDate == request.Date,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Attendance has already been recorded for this employee and date.");
        }

        var record = new AttendanceRecord
        {
            EmployeeId = request.EmployeeId,
            AttendanceDate = request.Date,
            CheckInTime = request.CheckInTime,
            CheckOutTime = request.CheckOutTime
        };

        dbContext.AttendanceRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AttendanceResponse(
            employee.Id,
            employee.EmployeeCode,
            employee.FullName,
            request.Date,
            request.CheckInTime,
            request.CheckOutTime,
            "Đã chấm công");
    }
}
