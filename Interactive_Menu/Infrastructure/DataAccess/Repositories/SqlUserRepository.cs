using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.Entities;
using FellowTravelers.Infrastructure.DataAccess.DataContext;
using FellowTravelers.Infrastructure.DataAccess.Mappings;
using LinqToDB;

namespace FellowTravelers.Infrastructure.DataAccess.Repositories
{
    internal class SqlUserRepository : IUserRepository
    {
        private readonly IDataContextFactory<TripDataContext> _factory;

        public SqlUserRepository(IDataContextFactory<TripDataContext> factory)
        {
            _factory = factory;
        }

        public async Task Add(TripUser user, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = ModelMapper.MapToModel(user);
            await dbContext.InsertAsync(model);
        }

        public async Task<TripUser?> GetUser(Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = await dbContext.TripUsers
                .FirstOrDefaultAsync(u => u.UserId == userId, ct);

            return model != null ? ModelMapper.MapFromModel(model) : null;

        }

        public async Task<TripUser?> GetUserByTelegramUserId(long telegramUserId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = await dbContext.TripUsers
                .FirstOrDefaultAsync(u => u.TelegramUserId == telegramUserId, ct);

            return model != null ? ModelMapper.MapFromModel(model) : null;
        }

        public async Task<IReadOnlyList<TripUser>> GetUsers(CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();

            var models = await dbContext.TripUsers.ToListAsync(ct);
            var entities = models.Select(model => ModelMapper.MapFromModel(model));
            return entities.ToList().AsReadOnly();

        }
    }
}
