using Microsoft.EntityFrameworkCore;
using WebApi.Models;
using System.Globalization;

namespace WebApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Employee> Employees { get; set; }
    public DbSet<Department> Departments { get; set; }
    public DbSet<Room> Rooms { get; set; }
    public DbSet<AccessEvent> AccessEvents { get; set; }

    public DbSet<DepartmentRoomAccess> DepartmentRoomAccess { get; set; } 

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Employee -> Department (ON DELETE SET NULL)
        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Department>()
            .HasIndex(d => d.Name)
            .IsUnique();

        // AccessEvent -> Employee (ON DELETE CASCADE)
        modelBuilder.Entity<AccessEvent>()
            .HasOne(a => a.Employee)
            .WithMany(e => e.AccessEvents)
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        // AccessEvent -> Room (ON DELETE CASCADE)
        modelBuilder.Entity<AccessEvent>()
            .HasOne(a => a.Room)
            .WithMany(r => r.AccessEvents)
            .HasForeignKey(a => a.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AccessEvent>()
            .Property(a => a.Direction)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<AccessDirection>(
                    CultureInfo.InvariantCulture.TextInfo.ToTitleCase(v)))
            .HasColumnType("ENUM('in','out')")
            .IsRequired();

        modelBuilder.Entity<AccessEvent>()
            .Property(a => a.Status)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<AccessStatus>(
                    CultureInfo.InvariantCulture.TextInfo.ToTitleCase(v)))
            .HasColumnType("ENUM('allowed','denied')")
            .IsRequired();

        modelBuilder.Entity<AccessEvent>()
            .Property(a => a.Reason)
            .HasMaxLength(100);

        modelBuilder.Entity<AccessEvent>()
            .HasIndex(a => new { a.EmployeeId, a.EventTime });
        modelBuilder.Entity<AccessEvent>()
            .HasIndex(a => new { a.RoomId, a.EventTime });
        modelBuilder.Entity<AccessEvent>()
            .HasIndex(a => a.Status);

        modelBuilder.Entity<Room>()
            .Property(r => r.IsMainGate)
            .HasColumnType("TINYINT(1)")
            .HasDefaultValue(false);

        modelBuilder.Entity<DepartmentRoomAccess>()
            .HasKey(x => new { x.DepartmentId, x.RoomId });

        modelBuilder.Entity<DepartmentRoomAccess>()
            .HasOne(x => x.Department)
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DepartmentRoomAccess>()
            .HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DepartmentRoomAccess>()
            .Property(x => x.Allowed)
            .IsRequired();
    }
}
