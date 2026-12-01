public interface IGenericRepo<T> where T : class
{
    Task<IEnumerable <T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task AddSync(T enitiy);
    void Update(T entity);
    void Delete(T entity);
    Task SaveAsync();
}