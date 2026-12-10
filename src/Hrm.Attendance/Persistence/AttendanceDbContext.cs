using Hrm.Attendance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Attendance.Persistence;

public sealed class AttendanceDbContext(DbContextOptions<AttendanceDbContext> options)
    : DbContext(options)
{
    internal DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AttendanceRecord>(entity =>
        {
            entity.ToTable("AttendanceRecords", "attendance");
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Id).UseIdentityColumn();
            entity.Property(record => record.AttendanceDate).HasColumnName("Date");
            entity.Property(record => record.CheckInTime).IsRequired();
            entity.HasIndex(record => new { record.EmployeeId, record.AttendanceDate }).IsUnique();
        });
    }
}
