using System.Collections.Generic;
using System.Threading.Tasks;
namespace GoldenShop.Data.Repositories
{
    public class UserRepository
    {
        public async Task<int> CountAsync() { await Task.Yield(); return 1; }
    }
}
