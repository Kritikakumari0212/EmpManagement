using EmployeeManagement.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppRole>(entity =>
        {
            entity.ToTable("Kritika_Roles");
            entity.HasKey(role => role.Id).HasName("Kritika_PK_Roles");
            entity.Property(role => role.Name).HasMaxLength(30).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique().HasDatabaseName("Kritika_UQ_Roles_Name");
            entity.HasData(
                new AppRole { Id = 1, Name = "Admin" },
                new AppRole { Id = 2, Name = "Manager" },
                new AppRole { Id = 3, Name = "Employee" });
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Kritika_Users");
            entity.HasKey(user => user.Id).HasName("Kritika_PK_Users");
            entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(254).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique().HasDatabaseName("Kritika_UQ_Users_NormalizedEmail");
            entity.HasIndex(user => user.RoleId).HasDatabaseName("Kritika_IX_Users_RoleId");
            entity.HasOne(user => user.Role).WithMany(role => role.Users).HasForeignKey(user => user.RoleId)
                .OnDelete(DeleteBehavior.Restrict).HasConstraintName("Kritika_FK_Users_Roles");
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Kritika_Employees");
            entity.HasKey(employee => employee.Id).HasName("Kritika_PK_Employees");
            entity.Property(employee => employee.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(employee => employee.LastName).HasMaxLength(100).IsRequired();
            entity.Property(employee => employee.Department).HasMaxLength(100).IsRequired();
            entity.Property(employee => employee.JobTitle).HasMaxLength(100).IsRequired();
            entity.Property(employee => employee.Phone).HasMaxLength(30);
            entity.HasIndex(employee => employee.UserId).IsUnique().HasDatabaseName("Kritika_UQ_Employees_UserId");
            entity.HasOne(employee => employee.User).WithOne(user => user.Employee).HasForeignKey<Employee>(employee => employee.UserId)
                .OnDelete(DeleteBehavior.Cascade).HasConstraintName("Kritika_FK_Employees_Users");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("Kritika_RefreshTokens");
            entity.HasKey(token => token.Id).HasName("Kritika_PK_RefreshTokens");
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(token => token.RowVersion).IsRowVersion();
            entity.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("Kritika_UQ_RefreshTokens_TokenHash");
            entity.HasIndex(token => token.UserId).HasDatabaseName("Kritika_IX_RefreshTokens_UserId");
            entity.HasOne(token => token.User).WithMany(user => user.RefreshTokens).HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade).HasConstraintName("Kritika_FK_RefreshTokens_Users");
        });
    }
}
