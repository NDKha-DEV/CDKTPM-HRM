using System.Text.Json.Serialization;
using Hrm.Attendance;
using Hrm.Attendance.Endpoints;
using Hrm.Employee;
using Hrm.Employee.Endpoints;
using Hrm.Host.Middleware;
using Hrm.Leave;
using Hrm.Leave.Endpoints;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("HrmDb")
    ?? throw new InvalidOperationException("Connection string 'HrmDb' is required.");

builder.Services.AddEmployeeModule(connectionString);
builder.Services.AddLeaveModule(connectionString);
builder.Services.AddAttendanceModule(connectionString);
builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapOpenApi();
app.MapScalarApiReference("/swagger", options =>
{
    options
        .WithTitle("HRM API")
        .WithOpenApiRoutePattern("/openapi/{documentName}.json");
});
app.MapEmployeeEndpoints();
app.MapLeaveEndpoints();
app.MapAttendanceEndpoints();

app.Run();

public partial class Program
{
}