using Hrm.Employee.Contracts;
using Hrm.Employee.Entities;
using Hrm.Employee.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Employee.Services;

internal sealed class EmployeeService(EmployeeDbContext dbContext) : IEmployeeService
{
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
        if (await dbContext.Employees.AnyAsync(
                employee => employee.EmployeeCode == request.EmployeeCode,
                cancellationToken))
        {
            throw new InvalidOperationException("Employee code is already in use.");
        }

        if (await dbContext.Employees.AnyAsync(
                employee => employee.Email == request.Email,
                cancellationToken))
        {
            throw new InvalidOperationException("Email address is already in use.");
        }

        var employee = new EmployeeRecord
        {
            EmployeeCode = request.EmployeeCode,
            FullName = request.FullName,
            Email = request.Email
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
        var employee = await dbContext.Employees
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("Employee was not found.");

        if (await dbContext.Employees.AnyAsync(
                other => other.Id != id && other.Email == request.Email,
                cancellationToken))
        {
            throw new InvalidOperationException("Email address is already in use.");
        }

        employee.FullName = request.FullName;
        employee.Email = request.Email;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(employee);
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
