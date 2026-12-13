using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.Models.Dtos;

public sealed class RegisterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(12), StringLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Department { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string JobTitle { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    public DateOnly HireDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(128)]
    public string Password { get; set; } = string.Empty;
}

public sealed class RefreshRequest
{
    [Required, StringLength(512)]
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed record RegisterResponse(Guid UserId, string Email);
public sealed record TokenResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);
