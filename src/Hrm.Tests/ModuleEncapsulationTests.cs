using Hrm.Attendance;
using Hrm.Employee;
using Hrm.Employee.Contracts;
using Hrm.Leave;
using Hrm.Leave.Contracts;

namespace Hrm.Tests;

/// <summary>
/// Chứng minh Encapsulation và Explicit Contracts ở mức assembly,
/// bổ sung cho ArchitectureTests (chỉ kiểm tra ProjectReference).
/// </summary>
public sealed class ModuleEncapsulationTests
{
    [Theory]
    [InlineData(typeof(EmployeeModule))]
    [InlineData(typeof(LeaveModule))]
    [InlineData(typeof(AttendanceModule))]
    public void ImplementationAssembly_ExposesOnlyModuleEndpointsAndDbContext(Type anchor)
    {
        var unexpected = anchor.Assembly.GetExportedTypes()
            .Where(type => !IsAllowed(type))
            .Select(type => type.FullName)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(unexpected);
    }

    [Theory]
    [InlineData(typeof(IEmployeeDirectory), "IEmployeeDirectory")]
    [InlineData(typeof(ILeaveDirectory), "ILeaveDirectory")]
    public void ContractsAssembly_ExposesOnlyItsDirectoryAndReferencesNoImplementation(
        Type anchor,
        string expectedInterface)
    {
        var interfaces = anchor.Assembly.GetExportedTypes()
            .Where(type => type.IsInterface)
            .Select(type => type.Name)
            .ToArray();
        Assert.Equal([expectedInterface], interfaces);

        var implementations = new[] { "Hrm.Employee", "Hrm.Leave", "Hrm.Attendance", "Hrm.Host" };
        var referenced = anchor.Assembly.GetReferencedAssemblies().Select(name => name.Name);
        Assert.DoesNotContain(referenced, name => implementations.Contains(name));
    }

    private static bool IsAllowed(Type type)
    {
        return type.Name.EndsWith("Module", StringComparison.Ordinal)
            || type.Name.EndsWith("Endpoints", StringComparison.Ordinal)
            || type.Name.EndsWith("DbContext", StringComparison.Ordinal)
            || (type.Namespace?.EndsWith(".Migrations", StringComparison.Ordinal) ?? false);
    }
}