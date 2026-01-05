using System;
using System.Threading.Tasks;

namespace Assignment.Repositories
{
    public interface IUnitOfWork : IDisposable
    {
        Task<int> CompleteAsync();
    }
}
