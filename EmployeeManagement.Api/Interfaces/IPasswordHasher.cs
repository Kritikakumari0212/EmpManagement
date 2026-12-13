using EmployeeManagement.Api.Models.Entities;

namespace EmployeeManagement.Api.Interfaces;

public interface IPasswordHasher
{
    string Hash(AppUser user, string password);
    bool Verify(AppUser user, string password);
}
