using System.Runtime.InteropServices;
using Microsoft.Data.SqlClient;

const string connectionString =
    "Server=DESKTOP-C3DJRCL;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;";

Console.WriteLine("=== S1: SQL Server connection check ===");
Console.WriteLine($"Runtime: {RuntimeInformation.FrameworkDescription}");
Console.WriteLine($"OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
Console.WriteLine($"Process: {RuntimeInformation.ProcessArchitecture}, Is64BitProcess={Environment.Is64BitProcess}");
Console.WriteLine($"Connection: Server=DESKTOP-C3DJRCL;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;");
Console.WriteLine();

try
{
    using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    Console.WriteLine("Status: SUCCESS (connected to SQL Server)");
    Console.WriteLine($"DataSource: {connection.DataSource}");
    Console.WriteLine($"Database: {connection.Database}");
    Console.WriteLine($"ServerVersion: {connection.ServerVersion}");
    Console.WriteLine();

    await using var command = connection.CreateCommand();
    command.CommandText = "SELECT @@VERSION AS SqlVersion, DB_NAME() AS CurrentDatabase;";
    await using var reader = await command.ExecuteReaderAsync();

    if (await reader.ReadAsync())
    {
        Console.WriteLine("--- Query result ---");
        Console.WriteLine($"@@VERSION: {reader["SqlVersion"]}");
        Console.WriteLine($"DB_NAME(): {reader["CurrentDatabase"]}");
    }
}
catch (Exception ex)
{
    Console.WriteLine("Status: FAILED");
    Console.WriteLine($"Error: {ex.GetType().FullName}: {ex.Message}");
    if (ex.InnerException is not null)
    {
        Console.WriteLine($"Inner: {ex.InnerException.GetType().FullName}: {ex.InnerException.Message}");
    }
    Console.WriteLine();
    Console.WriteLine("--- Full exception ---");
    Console.WriteLine(ex.ToString());
    Environment.ExitCode = 1;
}
