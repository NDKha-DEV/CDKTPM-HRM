using Hrm.Attendance.Persistence;
using Hrm.Employee.Persistence;
using Hrm.Leave.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Tests;

/// <summary>
/// Chứng minh phạm vi dữ liệu của từng module: mỗi DbContext chỉ biết đúng một bảng
/// trong schema của chính module đó và không có quan hệ EF trỏ sang module khác.
/// Test chỉ dựng mô hình EF, không cần kết nối SQL Server.
/// </summary>
public sealed class DataOwnershipTests
{
    private const string OfflineConnection =
        "Server=(local);Database=HrmModelOnly;Integrated Security=True;TrustServerCertificate=True;";

    [Fact]
    public void EmployeeDbContext_OwnsOnlyEmployeesInEmployeeSchema()
    {
        var options = new DbContextOptionsBuilder<EmployeeDbContext>()
            .UseSqlServer(OfflineConnection).Options;
        using var context = new EmployeeDbContext(options);

        AssertOwnsSingleTable(context, "employee", "Employees");
    }

    [Fact]
    public void LeaveDbContext_OwnsOnlyLeaveRequestsInLeaveSchema()
    {
        var options = new DbContextOptionsBuilder<LeaveDbContext>()
            .UseSqlServer(OfflineConnection).Options;
        using var context = new LeaveDbContext(options);

        AssertOwnsSingleTable(context, "leave", "LeaveRequests");
    }

    [Fact]
    public void AttendanceDbContext_OwnsOnlyAttendanceRecordsInAttendanceSchema()
    {
        var options = new DbContextOptionsBuilder<AttendanceDbContext>()
            .UseSqlServer(OfflineConnection).Options;
        using var context = new AttendanceDbContext(options);

        AssertOwnsSingleTable(context, "attendance", "AttendanceRecords");
    }

    private static void AssertOwnsSingleTable(DbContext context, string schema, string table)
    {
        var entityType = Assert.Single(context.Model.GetEntityTypes());

        Assert.Equal(schema, entityType.GetSchema());
        Assert.Equal(table, entityType.GetTableName());

        // Không có quan hệ EF sang bảng của module khác: liên kết xuyên module chỉ là cột EmployeeId.
        Assert.Empty(entityType.GetForeignKeys());
    }
}