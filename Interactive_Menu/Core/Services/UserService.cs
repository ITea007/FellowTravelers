using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FellowTravelers.Core.Services
{
    internal class UserService : IUserService
    {

        private IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public Task<ToDoUser?> GetUser(long telegramUserId, CancellationToken ct)
        {
            return _userRepository.GetUserByTelegramUserId(telegramUserId, ct);
        }

        public async Task<ToDoUser> RegisterUser(long telegramUserId, string telegramUserName, CancellationToken ct)
        {
            var user = new ToDoUser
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
