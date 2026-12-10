namespace Employee.Contracts;

public interface IEmployeeDirectory
{
    string GetDisplayName(Guid employeeId);
}
