using System.ComponentModel.DataAnnotations;

namespace Hrm.Leave.Contracts;

/// <summary>Lifecycle status of a leave request.</summary>
public enum LeaveRequestStatus
{
    Pending,
    Approved,
    Rejected
}

/// <summary>Leave request details exposed through APIs and module contracts.</summary>
public sealed record LeaveRequestResponse(
    int Id,
    int EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    LeaveRequestStatus Status,
    int? ProcessedByEmployeeId,
    DateTimeOffset? ProcessedAt);

/// <summary>Payload for requesting a leave period.</summary>
public sealed record CreateLeaveRequest
{
    [Range(1, int.MaxValue)]
    public required int EmployeeId { get; init; }

    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
}

/// <summary>Payload identifying the employee processing a leave request.</summary>
public sealed record ProcessLeaveRequest
{
    [Range(1, int.MaxValue)]
    public required int ProcessedByEmployeeId { get; init; }
}

/// <summary>Approved leave dates shared with the attendance module.</summary>
public sealed record ApprovedLeaveResponse(
    int EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate);

/// <summary>Leave request operations exposed through the module boundary.</summary>
public interface ILeaveService
{
    Task<IReadOnlyList<LeaveRequestResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<LeaveRequestResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<LeaveRequestResponse> CreateAsync(
        CreateLeaveRequest request,
        CancellationToken cancellationToken);
    Task<LeaveRequestResponse> ApproveAsync(
        int id,
        int processedByEmployeeId,
        CancellationToken cancellationToken);
    Task<LeaveRequestResponse> RejectAsync(
        int id,
        int processedByEmployeeId,
        CancellationToken cancellationToken);
}

/// <summary>Approved leave lookup used by attendance without accessing leave persistence.</summary>
public interface ILeaveDirectory
{
    Task<IReadOnlyList<ApprovedLeaveResponse>> GetApprovedForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken);
}
