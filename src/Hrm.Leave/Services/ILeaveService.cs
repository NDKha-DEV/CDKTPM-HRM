using Hrm.Leave.Contracts;

namespace Hrm.Leave.Services;

/// <summary>Leave request operations used inside the module; other modules only see ILeaveDirectory.</summary>
internal interface ILeaveService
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