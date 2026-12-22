using LabLedger.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

public class GenericRepo<T> : IGenericRepo<T>
 where T : class
{
    private readonly ApplicationDbContext _Context;
    private readonly DbSet<T> _dbSet;
    public GenericRepo(ApplicationDbContext context)
    {
        _Context = context;
        _dbSet = context.Set<T>();
    }
     public async Task<T?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>>? filter = null)
    {
        IQueryable<T> query = _dbSet;
        if (filter != null)
            query = query.Where(filter);

        return await query.ToListAsync();
    }
    public async Task AddSync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public void Update(T entity)
    {
        _dbSet.Update(entity);
    }
    public void Delete(T entity)
    {
        _dbSet.Remove(entity);
    }
    public async Task SaveAsync()
    {
        await _Context.SaveChangesAsync();
    }
}