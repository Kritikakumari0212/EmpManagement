using EmployeeManagement.Api.Interfaces;
using EmployeeManagement.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Data;

public sealed class DatabaseInitializer(
    AppDbContext dbContext,
    IConfiguration configuration,
    IPasswordHasher passwordHasher,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync()
    {
        await dbContext.Database.MigrateAsync();

        var adminEmail = configuration["AdminBootstrap:Email"];
        var adminPassword = configuration["AdminBootstrap:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) && string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("No bootstrap admin configured. Set AdminBootstrap:Email and AdminBootstrap:Password to create the first administrator.");
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword) || adminPassword.Length < 12)
        {
            throw new InvalidOperationException("Bootstrap admin email and a password of at least 12 characters must both be configured.");
        }

        var normalizedEmail = adminEmail.Trim().ToUpperInvariant();
        if (await dbContext.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail))
        {
            return;
        }

        var adminRole = await dbContext.Roles.SingleAsync(role => role.Name == "Admin");
        var admin = new AppUser
        {
            Email = adminEmail.Trim(),
            NormalizedEmail = normalizedEmail,
            RoleId = adminRole.Id
        };
        admin.PasswordHash = passwordHasher.Hash(admin, adminPassword);
        dbContext.Users.Add(admin);
        await dbContext.SaveChangesAsync();
        logger.LogInformation("Created the configured bootstrap administrator {AdminEmail}.", admin.Email);
    }
}
