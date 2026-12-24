using Hrm.Employee.Contracts;
using Hrm.Employee.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Hrm.Employee.Endpoints;

public static class EmployeeEndpoints
{
    public static IEndpointRouteBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/employees").WithTags("Employees");

        group.MapGet("/", async Task<Ok<IReadOnlyList<EmployeeResponse>>> (
            IEmployeeService service,
            CancellationToken cancellationToken) =>
        {
            var employees = await service.GetAllAsync(cancellationToken);
            return TypedResults.Ok(employees);
        })
        .WithName("GetEmployees")
        .WithSummary("List employees")
        .WithDescription("Returns all employees ordered by their generated ID.")
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/{id:int}", async Task<Results<Ok<EmployeeResponse>, NotFound>> (
            int id,
            IEmployeeService service,
            CancellationToken cancellationToken) =>
        {
            var employee = await service.GetByIdAsync(id, cancellationToken);
            return employee is null
                ? TypedResults.NotFound()
                : TypedResults.Ok(employee);
        })
        .WithName("GetEmployeeById")
        .WithSummary("Get an employee")
        .WithDescription("Returns one employee by ID.")
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async Task<Created<EmployeeResponse>> (
            CreateEmployeeRequest request,
            IEmployeeService service,
            CancellationToken cancellationToken) =>
        {
            var employee = await service.CreateAsync(request, cancellationToken);
            return TypedResults.Created($"/api/employees/{employee.Id}", employee);
        })
        .WithName("CreateEmployee")
        .WithSummary("Create an employee")
        .WithDescription("Creates an employee with a unique, immutable employee code and email.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:int}", async Task<Results<Ok<EmployeeResponse>, NotFound>> (
            int id,
            UpdateEmployeeRequest request,
            IEmployeeService service,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var employee = await service.UpdateAsync(id, request, cancellationToken);
                return TypedResults.Ok(employee);
            }
            catch (KeyNotFoundException)
            {
                return TypedResults.NotFound();
            }
        })
        .WithName("UpdateEmployee")
        .WithSummary("Update employee name and email")
        .WithDescription("Employee code and generated ID cannot be changed.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}