#nullable enable
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Domain.Interfaces
{
    public interface IECountSessionService
    {
        Task<ECountSessionContext> GetSessionAsync(CancellationToken ct = default);
        void Invalidate();
    }
}