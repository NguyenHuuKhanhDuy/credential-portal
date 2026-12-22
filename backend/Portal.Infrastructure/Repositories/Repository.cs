using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Repositories;

public class Repository<T>(AppDbContext db) : IRepository<T> where T : class
{
    public IQueryable<T> GetAll()
    {
        return db.Set<T>();
    }
    public async Task<T?> FindAsync(object id, CancellationToken ct = default)
    {
        return await db.Set<T>().FindAsync([id], ct);
    }
    public void Add(T entity)
    {
        db.Set<T>().Add(entity);
    }
    public void AddRange(IEnumerable<T> entities)
    {
        db.Set<T>().AddRange(entities);
    }
    public void Remove(T entity)
    {
        db.Set<T>().Remove(entity);
    }
    public void RemoveRange(IEnumerable<T> entities)
    {
        db.Set<T>().RemoveRange(entities);
    }
}
