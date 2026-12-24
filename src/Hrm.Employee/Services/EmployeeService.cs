using System.Net.Mail;
using Hrm.Employee.Contracts;
using Hrm.Employee.Entities;
using Hrm.Employee.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Employee.Services;

internal sealed class EmployeeService(EmployeeDbContext dbContext) : IEmployeeService
{
    private const int MaxCodeLength = 30;
    private const int MaxNameLength = 150;
    private const int MaxEmailLength = 254;

    public async Task<IReadOnlyList<EmployeeResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await dbContext.Employees
            .AsNoTracking()
            .OrderBy(employee => employee.Id)
            .Select(employee => ToResponse(employee))
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeeResponse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var employee = await dbContext.Employees
            .AsNoTracking()
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

        return employee is null ? null : ToResponse(employee);
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken)
    {
        return dbContext.Employees.AnyAsync(employee => employee.Id == id, cancellationToken);
    }

    public async Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var employeeCode = RequireText(request.EmployeeCode, "Employee code", MaxCodeLength);
        var fullName = RequireText(request.FullName, "Full name", MaxNameLength);
        var email = RequireEmail(request.Email);

        if (await dbContext.Employees.AnyAsync(
                employee => employee.EmployeeCode == employeeCode,
                cancellationToken))
        {
            throw new InvalidOperationException("Employee code is already in use.");
        }

        if (await dbContext.Employees.AnyAsync(
                employee => employee.Email == email,
                cancellationToken))
        {
            throw new InvalidOperationException("Email address is already in use.");
        }

        var employee = new EmployeeRecord
        {
            EmployeeCode = employeeCode,
            FullName = fullName,
            Email = email
        };

        dbContext.Employees.Add(employee);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(employee);
    }

    public async Task<EmployeeResponse> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var fullName = RequireText(request.FullName, "Full name", MaxNameLength);
        var email = RequireEmail(request.Email);

        var employee = await dbContext.Employees
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("Employee was not found.");

        if (await dbContext.Employees.AnyAsync(
                other => other.Id != id && other.Email == email,
                cancellationToken))
        {
            throw new InvalidOperationException("Email address is already in use.");
        }

        employee.FullName = fullName;
        employee.Email = email;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(employee);
    }

    // Quy tắc dữ liệu đầu vào thuộc về module Employee: kiểm tra tại service để áp dụng
    // cho cả lời gọi HTTP lẫn lời gọi trong tiến trình, không phụ thuộc cấu hình ở Host.
    private static string RequireText(string? value, string field, int maxLength)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > maxLength)
        {
            throw new ArgumentException(
                $"{field} is required and must be at most {maxLength} characters.");
        }

        return text;
    }

    private static string RequireEmail(string? value)
    {
        var email = value?.Trim();
        if (string.IsNullOrEmpty(email)
            || email.Length > MaxEmailLength
            || !MailAddress.TryCreate(email, out var address)
            || !string.Equals(address.Address, email, StringComparison.Ordinal))
        {
            throw new ArgumentException("Email address is required and must be a valid address.");
        }

        return email;
    }

    private static EmployeeResponse ToResponse(EmployeeRecord employee)
    {
        return new EmployeeResponse(
            employee.Id,
            employee.EmployeeCode,
            employee.FullName,
            employee.Email);
    }
}