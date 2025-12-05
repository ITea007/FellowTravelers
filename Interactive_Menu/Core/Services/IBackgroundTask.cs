
namespace FellowTravelers.Core.Services
{
    public interface IBackgroundTask
    {
        Task Start(CancellationToken ct);
    }
}
