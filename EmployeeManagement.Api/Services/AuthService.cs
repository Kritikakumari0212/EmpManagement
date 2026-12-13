using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Interfaces;
using EmployeeManagement.Api.Middleware;
using EmployeeManagement.Api.Models.Dtos;
using EmployeeManagement.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public sealed class AuthService(
    AppDbContext dbContext,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : IAuthService
{
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private const int MaximumFailedLogins = 5;

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        if (await dbContext.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            throw new RequestException(StatusCodes.Status409Conflict, "An account with this email already exists.");
        }

        var employeeRole = await dbContext.Roles.SingleAsync(role => role.Name == "Employee", cancellationToken);
        var user = new AppUser
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            RoleId = employeeRole.Id
        };
        user.PasswordHash = passwordHasher.Hash(user, request.Password);
        user.Employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Department = request.Department.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Phone = request.Phone?.Trim(),
            HireDate = request.HireDate
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new RegisterResponse(user.Id, user.Email);
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await dbContext.Users.Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw InvalidCredentials();
        }

        if (user.LockoutEnd is { } lockoutEnd && lockoutEnd > DateTimeOffset.UtcNow)
        {
            throw InvalidCredentials();
        }

        if (!passwordHasher.Verify(user, request.Password))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaximumFailedLogins)
            {
                user.LockoutEnd = DateTimeOffset.UtcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }
            await dbContext.SaveChangesAsync(cancellationToken);
            throw InvalidCredentials();
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await tokenService.IssueAsync(user, cancellationToken);
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = tokenService.HashRefreshToken(request.RefreshToken);
        var existing = await dbContext.RefreshTokens.Include(token => token.User).ThenInclude(user => user.Role)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        if (existing is null || existing.RevokedAt is not null || existing.ExpiresAt <= DateTimeOffset.UtcNow ||
            !existing.User.IsActive)
        {
            throw InvalidRefreshToken();
        }

        existing.RevokedAt = DateTimeOffset.UtcNow;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw InvalidRefreshToken();
        }

        return await tokenService.IssueAsync(existing.User, cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(
        Guid userId, RefreshRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = tokenService.HashRefreshToken(request.RefreshToken);
        var token = await dbContext.RefreshTokens.SingleOrDefaultAsync(
            item => item.TokenHash == tokenHash && item.UserId == userId, cancellationToken);
        if (token is null || token.RevokedAt is not null)
        {
            throw InvalidRefreshToken();
        }
        token.RevokedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<EmployeeResponse> CreateEmployeeAsync(
        CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        if (await dbContext.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            throw new RequestException(StatusCodes.Status409Conflict, "An account with this email already exists.");
        }

        var employeeRole = await dbContext.Roles.SingleAsync(role => role.Name == "Employee", cancellationToken);
        var user = new AppUser
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            RoleId = employeeRole.Id
        };
        user.PasswordHash = passwordHasher.Hash(user, request.TemporaryPassword);
        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Department = request.Department.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Phone = request.Phone?.Trim(),
            HireDate = request.HireDate
        };
        user.Employee = employee;
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(employee, user);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static RequestException InvalidCredentials() =>
        new(StatusCodes.Status401Unauthorized, "Invalid email or password.");

    private static RequestException InvalidRefreshToken() =>
        new(StatusCodes.Status401Unauthorized, "The refresh token is invalid or expired.");

    private static EmployeeResponse ToResponse(Employee employee, AppUser user) =>
        new(employee.Id, user.Id, user.Email, employee.FirstName, employee.LastName, employee.Department,
            employee.JobTitle, employee.Phone, employee.HireDate);
}
