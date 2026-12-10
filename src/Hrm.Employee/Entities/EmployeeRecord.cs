namespace Hrm.Employee.Entities;

internal sealed class EmployeeRecord
{
    public int Id { get; set; }
    public required string EmployeeCode { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
}
