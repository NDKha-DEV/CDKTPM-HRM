using Hrm.Leave.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Leave.Persistence;

public sealed class LeaveDbContext(DbContextOptions<LeaveDbContext> options) : DbContext(options)
{
    internal DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("LeaveRequests", "leave");
            entity.HasKey(request => request.Id);
            entity.Property(request => request.Id).UseIdentityColumn();
            entity.Property(request => request.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(request => request.EmployeeId);
        });
    }
}
