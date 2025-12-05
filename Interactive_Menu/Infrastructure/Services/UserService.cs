using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Services;

namespace FellowTravelers.Infrastructure.Services
{
    internal class UserService : IUserService
    {

        private IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public Task<TripUser?> GetUser(long telegramUserId, CancellationToken ct)
        {
            return _userRepository.GetUserByTelegramUserId(telegramUserId, ct);
        }

        public async Task<TripUser> RegisterUser(long telegramUserId, string telegramUserName, CancellationToken ct)
        {
            var user = new TripUser
            {
                UserId = Guid.NewGuid(),
                TelegramUserId = telegramUserId,
                TelegramUserName = telegramUserName,
                RegisteredAt = DateTime.UtcNow
            };
            await _userRepository.Add(user, ct);
            return user;  
        }
    }
}
