using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EmployeeManagement.Api.Interfaces;
using EmployeeManagement.Api.Middleware;
using EmployeeManagement.Api.Models.Dtos;
using EmployeeManagement.Api.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/employees")]
[EnableRateLimiting("General")]
[RequestSizeLimit(1_048_576)]
public sealed class EmployeesController(
    IEmployeeRepository employees,
    IAuthService authService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType<PagedResponse<EmployeeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<EmployeeResponse>>> GetAll(
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await employees.GetPageAsync(page, pageSize, cancellationToken);
        return Ok(new PagedResponse<EmployeeResponse>(
            items.Select(ToResponse).ToArray(), page, pageSize, totalCount));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EmployeeResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        return employee is null ? NotFound() : Ok(ToResponse(employee));
    }

    [HttpGet("me")]
    [Authorize(Roles = "Admin,Employee")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EmployeeResponse>> GetMyProfile(CancellationToken cancellationToken)
    {
        var claimValue = User.FindFirstValue("userId");
        if (!Guid.TryParse(claimValue, out var userId))
        {
            return Unauthorized();
        }

        var employee = await employees.GetByUserIdAsync(userId, cancellationToken);
        return employee is null ? NotFound() : Ok(ToResponse(employee));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EmployeeResponse>> Create(
        CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var employee = await authService.CreateEmployeeAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EmployeeResponse>> Update(
        int id, UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Department = request.Department.Trim();
        employee.JobTitle = request.JobTitle.Trim();
        employee.Phone = request.Phone?.Trim();
        employee.HireDate = request.HireDate;
        await employees.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(employee));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        await employees.DeleteAsync(employee, cancellationToken);
        return NoContent();
    }

    private static EmployeeResponse ToResponse(Employee employee) =>
        new(employee.Id, employee.UserId, employee.User.Email, employee.FirstName, employee.LastName,
            employee.Department, employee.JobTitle, employee.Phone, employee.HireDate);
}
