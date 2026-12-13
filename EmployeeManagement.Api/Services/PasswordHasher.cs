using EmployeeManagement.Api.Interfaces;
using EmployeeManagement.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace EmployeeManagement.Api.Services;

public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<AppUser> _hasher = new();

    public string Hash(AppUser user, string password) =>
        _hasher.HashPassword(user, password);

    public bool Verify(AppUser user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
