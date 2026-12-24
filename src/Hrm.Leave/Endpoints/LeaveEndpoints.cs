using Hrm.Leave.Contracts;
using Hrm.Leave.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Hrm.Leave.Endpoints;

public static class LeaveEndpoints
{
    public static IEndpointRouteBuilder MapLeaveEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/leave-requests").WithTags("Leave requests");

        group.MapGet("/", async Task<Ok<IReadOnlyList<LeaveRequestResponse>>> (
            ILeaveService service,
            CancellationToken cancellationToken) =>
        {
            var requests = await service.GetAllAsync(cancellationToken);
            return TypedResults.Ok(requests);
        })
        .WithName("GetLeaveRequests")
        .WithSummary("List leave requests")
        .WithDescription("Returns all leave requests ordered by ID.")
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/{id:int}", async Task<Results<Ok<LeaveRequestResponse>, NotFound>> (
            int id,
            ILeaveService service,
            CancellationToken cancellationToken) =>
        {
            var request = await service.GetByIdAsync(id, cancellationToken);
            return request is null
                ? TypedResults.NotFound()
                : TypedResults.Ok(request);
        })
        .WithName("GetLeaveRequestById")
        .WithSummary("Get a leave request")
        .WithDescription("Returns a leave request and its processing details.")
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async Task<Created<LeaveRequestResponse>> (
            CreateLeaveRequest request,
            ILeaveService service,
            CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return TypedResults.Created($"/api/leave-requests/{created.Id}", created);
        })
        .WithName("CreateLeaveRequest")
        .WithSummary("Request leave")
        .WithDescription("Creates a pending request when the employee exists and dates are valid.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:int}/approve", async Task<Results<Ok<LeaveRequestResponse>, NotFound>> (
            int id,
            ProcessLeaveRequest request,
            ILeaveService service,
            CancellationToken cancellationToken) =>
        {
            var processed = await service.ApproveAsync(
                id,
                request.ProcessedByEmployeeId,
                cancellationToken);
            return TypedResults.Ok(processed);
        })
        .WithName("ApproveLeaveRequest")
        .WithSummary("Approve a pending leave request")
        .WithDescription("Records the approving employee and processing timestamp.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:int}/reject", async Task<Results<Ok<LeaveRequestResponse>, NotFound>> (
            int id,
            ProcessLeaveRequest request,
            ILeaveService service,
            CancellationToken cancellationToken) =>
        {
            var processed = await service.RejectAsync(
                id,
                request.ProcessedByEmployeeId,
                cancellationToken);
            return TypedResults.Ok(processed);
        })
        .WithName("RejectLeaveRequest")
        .WithSummary("Reject a pending leave request")
        .WithDescription("Records the rejecting employee and processing timestamp.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}