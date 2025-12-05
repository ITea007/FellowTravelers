using FellowTravelers.Core.Entities;

namespace FellowTravelers.Core.DataAccess
{
    public interface IUserRepository
    {
        Task <TripUser?> GetUser(Guid userId, CancellationToken ct);
        Task <TripUser?> GetUserByTelegramUserId(long telegramUserId, CancellationToken ct);
        Task Add(TripUser user, CancellationToken ct);
        Task<IReadOnlyList<TripUser>> GetUsers(CancellationToken ct);
    }

}
