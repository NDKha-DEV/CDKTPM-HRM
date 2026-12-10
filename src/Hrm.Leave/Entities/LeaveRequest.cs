using Hrm.Leave.Contracts;

namespace Hrm.Leave.Entities;

internal sealed class LeaveRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public LeaveRequestStatus Status { get; set; }
    public int? ProcessedByEmployeeId { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
}
