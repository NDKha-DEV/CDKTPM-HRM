using Hrm.Employee.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Employee.Persistence;

public sealed class EmployeeDbContext(DbContextOptions<EmployeeDbContext> options) : DbContext(options)
{
    internal DbSet<EmployeeRecord> Employees => Set<EmployeeRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EmployeeRecord>(entity =>
        {
            entity.ToTable("Employees", "employee");
            entity.HasKey(employee => employee.Id);
            entity.Property(employee => employee.Id).UseIdentityColumn();
            entity.Property(employee => employee.EmployeeCode).HasMaxLength(30).IsRequired();
            entity.Property(employee => employee.FullName).HasMaxLength(150).IsRequired();
            entity.Property(employee => employee.Email).HasMaxLength(254).IsRequired();
            entity.HasIndex(employee => employee.EmployeeCode).IsUnique();
            entity.HasIndex(employee => employee.Email).IsUnique();
        });
    }
}
