using System.Xml.Linq;

namespace S2BoundaryTests;

public class BoundaryRuleTests
{
    private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));

    private static string CsprojPath(string relativeFromRepo)
        => Path.Combine(RepoRoot, relativeFromRepo.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void LeaveImplementation_Should_Not_Reference_EmployeeImplementation()
    {
        var csproj = CsprojPath("spike/S2BoundaryCheck/Leave.Implementation/Leave.Implementation.csproj");
        var doc = XDocument.Load(csproj);
        var refs = doc.Descendants("ProjectReference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(refs, r => r.Contains("Employee.Implementation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void LeaveImplementation_Should_Reference_EmployeeContracts()
    {
        var csproj = CsprojPath("spike/S2BoundaryCheck/Leave.Implementation/Leave.Implementation.csproj");
        var doc = XDocument.Load(csproj);
        var refs = doc.Descendants("ProjectReference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .ToList();

        Assert.Contains(refs, r => r.Contains("Employee.Contracts", StringComparison.OrdinalIgnoreCase));
    }
}
