using System.Collections.Generic;
using System.Threading.Tasks;
namespace GoldenShop.Common.Interfaces
{
    public interface IRepository<T> where T : class
    {
        Task<T> GetByIdAsync(int id);
        Task<IReadOnlyList<T>> ListAllAsync();
        Task<int> AddAsync(T entity);
    }
}
