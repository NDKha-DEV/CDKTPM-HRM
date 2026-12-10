using System.Xml.Linq;

namespace Hrm.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void ProjectReferences_MatchTheModuleDependencyRules()
    {
        var root = FindRepositoryRoot();
        var expectedReferences = new Dictionary<string, string[]>
        {
            ["Hrm.Employee.Contracts"] = [],
            ["Hrm.Employee"] = ["Hrm.Employee.Contracts"],
            ["Hrm.Leave.Contracts"] = [],
            ["Hrm.Leave"] = ["Hrm.Employee.Contracts", "Hrm.Leave.Contracts"],
            ["Hrm.Attendance"] = ["Hrm.Employee.Contracts", "Hrm.Leave.Contracts"],
            ["Hrm.Host"] = ["Hrm.Attendance", "Hrm.Employee", "Hrm.Leave"],
            ["Hrm.Tests"] = ["Hrm.Attendance", "Hrm.Employee", "Hrm.Host", "Hrm.Leave"]
        };

        foreach (var (projectName, expected) in expectedReferences)
        {
            var projectPath = Path.Combine(root, "src", projectName, $"{projectName}.csproj");
            var project = XDocument.Load(projectPath);
            var actual = project
                .Descendants("ProjectReference")
                .Select(reference => Path.GetFileNameWithoutExtension(
                    (string?)reference.Attribute("Include")))
                .Order(StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(expected.Order(StringComparer.Ordinal), actual);
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Hrm.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate Hrm.slnx.");
    }
}
