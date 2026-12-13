using EmployeeManagement.Api.Models.Dtos;
using EmployeeManagement.Api.Models.Entities;

namespace EmployeeManagement.Api.Interfaces;

public interface ITokenService
{
    Task<TokenResponse> IssueAsync(AppUser user, CancellationToken cancellationToken);
    string HashRefreshToken(string token);
}
