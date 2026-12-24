using System.Net;
using System.Net.Http.Json;
using Hrm.Employee.Contracts;

namespace Hrm.Tests;

/// <summary>
/// Quy tắc dữ liệu đầu vào của module Employee phải trả về 400,
/// bất kể validation ở tầng HTTP có chạy hay không.
/// </summary>
public sealed class EmployeeValidationTests(HrmApiFixture fixture) : IClassFixture<HrmApiFixture>
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    [InlineData("two@@example.test")]
    [InlineData("Ten Nguoi <ten@example.test>")]
    public async Task CreateEmployee_WithInvalidEmail_ReturnsBadRequest(string email)
    {
        using var response = await PostEmployeeAsync(NewSuffix(), "Valid Name", email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateEmployee_WithBlankCodeOrName_ReturnsBadRequest()
    {
        var suffix = NewSuffix();

        using var blankCode = await PostEmployeeAsync("  ", "Valid Name", $"v-{suffix}@example.test");
        using var blankName = await PostEmployeeAsync(suffix, "  ", $"w-{suffix}@example.test");
        using var longCode = await PostEmployeeAsync(new string('X', 31), "Valid Name", $"x-{suffix}@example.test");

        Assert.Equal(HttpStatusCode.BadRequest, blankCode.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blankName.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longCode.StatusCode);
    }

    [Fact]
    public async Task CreateEmployee_TrimsSurroundingWhitespace()
    {
        var suffix = NewSuffix();

        using var response = await PostEmployeeAsync($" VAL-{suffix} ", " Trimmed Name ", $" t-{suffix}@example.test ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        fixture.TrackEmployee(employee.Id);
        Assert.Equal($"VAL-{suffix}", employee.EmployeeCode);
        Assert.Equal("Trimmed Name", employee.FullName);
        Assert.Equal($"t-{suffix}@example.test", employee.Email);
    }

    [Theory]
    [InlineData("", "valid@example.test")]
    [InlineData("Valid Name", "")]
    [InlineData("Valid Name", "not-an-email")]
    public async Task UpdateEmployee_WithInvalidData_ReturnsBadRequest(string fullName, string email)
    {
        var suffix = NewSuffix();
        using var created = await PostEmployeeAsync($"VAL-{suffix}", "Original", $"o-{suffix}@example.test");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var employee = await created.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        fixture.TrackEmployee(employee.Id);

        using var response = await fixture.Client.PutAsJsonAsync(
            $"/api/employees/{employee.Id}",
            new UpdateEmployeeRequest { FullName = fullName, Email = email });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostEmployeeAsync(string code, string name, string email) =>
        fixture.Client.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest { EmployeeCode = code, FullName = name, Email = email });

    private static string NewSuffix() => Guid.NewGuid().ToString("N")[..16];
}