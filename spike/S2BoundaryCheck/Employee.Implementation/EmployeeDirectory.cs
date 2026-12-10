using Employee.Contracts;

namespace Employee.Implementation;

public sealed class EmployeeDirectory : IEmployeeDirectory
{
    public string GetDisplayName(Guid employeeId) => $"EMP-{employeeId:N}";
}
