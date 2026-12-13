using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.Models.Dtos;

public sealed class CreateEmployeeRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(12), StringLength(128)]
    public string TemporaryPassword { get; set; } = string.Empty;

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

public sealed class UpdateEmployeeRequest
{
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

    public DateOnly HireDate { get; set; }
}

public sealed record EmployeeResponse(
    int Id,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string Department,
    string JobTitle,
    string? Phone,
    DateOnly HireDate);

public sealed record RoleAssignmentResponse(Guid UserId, string RoleName, string Message);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed class AssignRoleRequest
{
    [Required, RegularExpression("^(Admin|Manager|Employee)$")]
    public string RoleName { get; set; } = string.Empty;
}
