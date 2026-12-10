using Hrm.Employee.Contracts;
using Hrm.Leave.Contracts;
using Hrm.Leave.Entities;
using Hrm.Leave.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Leave.Services;

internal sealed class LeaveService(
    LeaveDbContext dbContext,
    IEmployeeDirectory employeeDirectory) : ILeaveService, ILeaveDirectory
{
    public async Task<IReadOnlyList<LeaveRequestResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await dbContext.LeaveRequests
            .AsNoTracking()
            .OrderBy(request => request.Id)
            .Select(request => ToResponse(request))
            .ToListAsync(cancellationToken);
    }

    public async Task<LeaveRequestResponse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var request = await dbContext.LeaveRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(request => request.Id == id, cancellationToken);

        return request is null ? null : ToResponse(request);
    }

    public async Task<LeaveRequestResponse> CreateAsync(
        CreateLeaveRequest request,
        CancellationToken cancellationToken)
    {
        if (request.EndDate < request.StartDate)
        {
            throw new ArgumentException("EndDate must be on or after StartDate.");
        }

        if (!await employeeDirectory.ExistsAsync(request.EmployeeId, cancellationToken))
        {
            throw new ArgumentException("Employee does not exist.");
        }

        var leaveRequest = new LeaveRequest
        {
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = LeaveRequestStatus.Pending
        };

        dbContext.LeaveRequests.Add(leaveRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(leaveRequest);
    }

    public Task<LeaveRequestResponse> ApproveAsync(
        int id,
        int processedByEmployeeId,
        CancellationToken cancellationToken)
    {
        return ProcessAsync(
            id,
            processedByEmployeeId,
            LeaveRequestStatus.Approved,
            cancellationToken);
    }

    public Task<LeaveRequestResponse> RejectAsync(
        int id,
        int processedByEmployeeId,
        CancellationToken cancellationToken)
    {
        return ProcessAsync(
            id,
            processedByEmployeeId,
            LeaveRequestStatus.Rejected,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ApprovedLeaveResponse>> GetApprovedForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken)
    {
        return await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(request =>
                request.Status == LeaveRequestStatus.Approved
                && request.StartDate <= date
                && request.EndDate >= date)
            .Select(request => new ApprovedLeaveResponse(
                request.EmployeeId,
                request.StartDate,
                request.EndDate))
            .ToListAsync(cancellationToken);
    }

    private async Task<LeaveRequestResponse> ProcessAsync(
        int id,
        int processedByEmployeeId,
        LeaveRequestStatus status,
        CancellationToken cancellationToken)
    {
        var request = await dbContext.LeaveRequests
            .SingleOrDefaultAsync(request => request.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("Leave request was not found.");

        if (request.Status != LeaveRequestStatus.Pending)
        {
            throw new InvalidOperationException("Only pending requests can be processed.");
        }

        if (!await employeeDirectory.ExistsAsync(processedByEmployeeId, cancellationToken))
        {
            throw new ArgumentException("Processing employee does not exist.");
        }

        request.Status = status;
        request.ProcessedByEmployeeId = processedByEmployeeId;
        request.ProcessedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(request);
    }

    private static LeaveRequestResponse ToResponse(LeaveRequest request)
    {
        return new LeaveRequestResponse(
            request.Id,
            request.EmployeeId,
            request.StartDate,
            request.EndDate,
            request.Status,
            request.ProcessedByEmployeeId,
            request.ProcessedAt);
    }
}
