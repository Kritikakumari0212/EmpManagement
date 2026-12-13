using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Middleware;
using EmployeeManagement.Api.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Roles = "Admin")]
[EnableRateLimiting("General")]
[RequestSizeLimit(1_048_576)]
public sealed class RolesController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await dbContext.Roles.AsNoTracking().OrderBy(role => role.Id)
            .Select(role => role.Name).ToListAsync(cancellationToken);
        return Ok(roles);
    }

    [HttpPut("users/{userId:guid}")]
    [ProducesResponseType<RoleAssignmentResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleAssignmentResponse>> AssignRole(
        Guid userId, AssignRoleRequest request, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        var role = await dbContext.Roles.SingleOrDefaultAsync(
            item => item.Name == request.RoleName, cancellationToken);
        if (role is null)
        {
            throw new RequestException(StatusCodes.Status400BadRequest, "The requested role does not exist.");
        }

        user.RoleId = role.Id;
        foreach (var token in await dbContext.RefreshTokens
                     .Where(item => item.UserId == userId && item.RevokedAt == null)
                     .ToListAsync(cancellationToken))
        {
            token.RevokedAt = DateTimeOffset.UtcNow;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new RoleAssignmentResponse(
            user.Id, role.Name, $"Role '{role.Name}' assigned successfully."));
    }
}
