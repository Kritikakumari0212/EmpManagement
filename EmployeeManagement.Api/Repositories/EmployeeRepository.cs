using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Interfaces;
using EmployeeManagement.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Repositories;

public sealed class EmployeeRepository(AppDbContext dbContext) : IEmployeeRepository
{
    public async Task<(IReadOnlyList<Employee> Items, int TotalCount)> GetPageAsync(
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Employees.AsNoTracking().Include(employee => employee.User)
            .OrderBy(employee => employee.Id);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Employees.Include(employee => employee.User)
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public Task<Employee?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Employees.AsNoTracking().Include(employee => employee.User)
            .SingleOrDefaultAsync(employee => employee.UserId == userId, cancellationToken);

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken) =>
        await dbContext.Employees.AddAsync(employee, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public Task DeleteAsync(Employee employee, CancellationToken cancellationToken)
    {
        dbContext.Users.Remove(employee.User);
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
