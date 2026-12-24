using Hrm.Employee.Contracts;

namespace Hrm.Employee.Services;

/// <summary>Employee API operations used inside the module. Other modules only see IEmployeeDirectory.</summary>
internal interface IEmployeeService : IEmployeeDirectory
{
    Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken);

    Task<EmployeeResponse> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken);
}