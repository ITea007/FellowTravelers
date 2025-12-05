using FellowTravelers.Core.Entities;

namespace FellowTravelers.Core.Services
{
    internal interface IUserService
    {
            Task<TripUser> RegisterUser(long telegramUserId, string telegramUserName, CancellationToken ct);
            Task<TripUser?> GetUser(long telegramUserId, CancellationToken ct);
    }
}
