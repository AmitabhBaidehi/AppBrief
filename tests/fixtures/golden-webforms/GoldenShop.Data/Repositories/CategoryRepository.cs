using System.Collections.Generic;
using System.Threading.Tasks;
namespace GoldenShop.Data.Repositories
{
    public class CategoryRepository
    {
        public async Task<int> CountAsync() { await Task.Yield(); return 1; }
    }
}
