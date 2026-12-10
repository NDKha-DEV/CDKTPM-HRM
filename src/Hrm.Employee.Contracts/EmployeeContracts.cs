using System.ComponentModel.DataAnnotations;

namespace Hrm.Employee.Contracts;

/// <summary>Employee information shared through module contracts and returned by the API.</summary>
public sealed record EmployeeResponse(
    int Id,
    string EmployeeCode,
    string FullName,
    string Email);

/// <summary>Payload for creating an employee.</summary>
public sealed record CreateEmployeeRequest
{
    [Required, StringLength(30, MinimumLength = 1)]
    public required string EmployeeCode { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }
}

/// <summary>Payload for changing an employee's name and email address.</summary>
public sealed record UpdateEmployeeRequest
{
    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }
}

/// <summary>Employee operations exposed to other modules through an in-process contract.</summary>
public interface IEmployeeDirectory
{
    Task<IReadOnlyList<EmployeeResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Employee API operations and the read-only directory shared with other modules.</summary>
public interface IEmployeeService : IEmployeeDirectory
{
    Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken);

    Task<EmployeeResponse> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken);
}
