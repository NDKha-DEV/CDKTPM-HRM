namespace Leave.Implementation;

using Employee.Contracts;

public sealed class LeaveRequester
{
    public string Describe(IEmployeeDirectory directory, Guid employeeId) => directory.GetDisplayName(employeeId);
}
