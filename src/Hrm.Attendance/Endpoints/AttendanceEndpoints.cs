using Hrm.Attendance.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Hrm.Attendance.Endpoints;

public static class AttendanceEndpoints
{
    public static IEndpointRouteBuilder MapAttendanceEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/attendance").WithTags("Attendance");

        group.MapGet("/", async Task<Ok<IReadOnlyList<AttendanceResponse>>> (
            [FromQuery] DateOnly date,
            IAttendanceService service,
            CancellationToken cancellationToken) =>
        {
            var records = await service.GetForDateAsync(date, cancellationToken);
            return TypedResults.Ok(records);
        })
        .WithName("GetAttendanceByDate")
        .WithSummary("List attendance for a date")
        .WithDescription(
            "Returns all employees with attendance, approved-leave, or no-data status.")
        .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/", async Task<Created<AttendanceResponse>> (
            RecordAttendanceRequest request,
            IAttendanceService service,
            CancellationToken cancellationToken) =>
        {
            var record = await service.RecordAsync(request, cancellationToken);
            return TypedResults.Created(
                $"/api/attendance?date={request.Date:yyyy-MM-dd}",
                record);
        })
        .WithName("RecordAttendance")
        .WithSummary("Record attendance")
        .WithDescription(
            "Creates the employee's only attendance record for the supplied date.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
