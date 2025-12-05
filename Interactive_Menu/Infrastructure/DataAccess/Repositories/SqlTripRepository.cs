using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.DataAccess.Models;
using FellowTravelers.Core.Entities;
using FellowTravelers.Infrastructure.DataAccess.DataContext;
using FellowTravelers.Infrastructure.DataAccess.Mappings;
using LinqToDB;

namespace FellowTravelers.Infrastructure.DataAccess.Repositories
{
    internal class SqlTripRepository : ITripRepository
    {
        private readonly IDataContextFactory<TripDataContext> _factory;

        public SqlTripRepository(IDataContextFactory<TripDataContext> factory)
        {
            _factory = factory;
        }

        public async Task<TripItem> Add(TripItem item, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = ModelMapper.MapToModel(item);
            await dbContext.InsertAsync(model);
            return item;
        }

        public async Task AddTraveler(Guid tripId, Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = new TripItemTravelerModel
            {
                TripItemId = tripId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };
            await dbContext.InsertAsync(model);
        }

        public async Task Delete(Guid id, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            // Сначала удаляем попутчиков
            await dbContext.TripItemTravelers
                .Where(t => t.TripItemId == id)
                .DeleteAsync(ct);
            // Затем удаляем поездку
            await dbContext.TripItems
                .Where(t => t.Id == id)
                .DeleteAsync(ct);
        }

        public async Task<bool> ExistsByName(Guid userId, string name, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            return await dbContext.TripItems
                .AnyAsync(t => t.UserId == userId && t.Name == name, ct);
        }

        public async Task<TripItem?> Get(Guid id, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();

            // Загружаем поездку с создателем
            var model = await dbContext.TripItems
                .LoadWith(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id, ct);

            if (model == null)
                return null;

            // Отдельно загружаем попутчиков с их пользователями
            var travelers = await dbContext.TripItemTravelers
                .LoadWith(t => t.User)
                .Where(t => t.TripItemId == id)
                .ToListAsync(ct);

            model.TripItemTravelers = travelers;

            return ModelMapper.MapFromModel(model);
        }

        public async Task<IReadOnlyList<TripItem>> GetAllTrips(CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();

            var models = await dbContext.TripItems
                .LoadWith(t => t.User)
                .Where(t => t.State != (int)TripState.Completed)
                .ToListAsync(ct);

            // Для каждой поездки загружаем попутчиков
            var result = new List<TripItem>();
            foreach (var model in models)
            {
                var travelers = await dbContext.TripItemTravelers
                    .LoadWith(t => t.User)
                    .Where(t => t.TripItemId == model.Id)
                    .ToListAsync(ct);

                model.TripItemTravelers = travelers;
                result.Add(ModelMapper.MapFromModel(model));
            }

            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<TripUser>> GetTravelers(Guid tripId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var models = await dbContext.TripItemTravelers
                .LoadWith(t => t.User)
                .Where(t => t.TripItemId == tripId)
                .Select(t => t.User)
                .ToListAsync(ct);

            return models.Select(ModelMapper.MapFromModel).ToList().AsReadOnly();
        }

        public async Task<int> GetTravelersCount(Guid tripId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            return await dbContext.TripItemTravelers
                .CountAsync(t => t.TripItemId == tripId, ct);
        }

        public async Task<IReadOnlyList<TripItem>> GetTodayTrips(Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);

            var models = await dbContext.TripItems
                .LoadWith(t => t.User)
                .Where(t => (t.UserId == userId ||
                           dbContext.TripItemTravelers.Any(tt =>
                               tt.TripItemId == t.Id && tt.UserId == userId)) &&
                           t.PlannedDateTime >= today && t.PlannedDateTime < tomorrow &&
                           t.State != (int)TripState.Completed)
                .ToListAsync(ct);

            // Для каждой поездки загружаем попутчиков
            var result = new List<TripItem>();
            foreach (var model in models)
            {
                var travelers = await dbContext.TripItemTravelers
                    .LoadWith(t => t.User)
                    .Where(t => t.TripItemId == model.Id)
                    .ToListAsync(ct);

                model.TripItemTravelers = travelers;
                result.Add(ModelMapper.MapFromModel(model));
            }

            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<TripItem>> GetTripsByState(TripState state, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var models = await dbContext.TripItems
                .LoadWith(t => t.User)
                .Where(t => t.State == (int)state)
                .ToListAsync(ct);

            // Для каждой поездки загружаем попутчиков
            var result = new List<TripItem>();
            foreach (var model in models)
            {
                var travelers = await dbContext.TripItemTravelers
                    .LoadWith(t => t.User)
                    .Where(t => t.TripItemId == model.Id)
                    .ToListAsync(ct);

                model.TripItemTravelers = travelers;
                result.Add(ModelMapper.MapFromModel(model));
            }

            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<TripItem>> GetUserTrips(Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();

            // Получаем поездки, где пользователь является создателем или попутчиком
            var models = await dbContext.TripItems
                .LoadWith(t => t.User)
                .Where(t => t.UserId == userId ||
                           dbContext.TripItemTravelers.Any(tt =>
                               tt.TripItemId == t.Id && tt.UserId == userId))
                .ToListAsync(ct);

            // Для каждой поездки загружаем попутчиков
            var result = new List<TripItem>();
            foreach (var model in models)
            {
                var travelers = await dbContext.TripItemTravelers
                    .LoadWith(t => t.User)
                    .Where(t => t.TripItemId == model.Id)
                    .ToListAsync(ct);

                model.TripItemTravelers = travelers;
                result.Add(ModelMapper.MapFromModel(model));
            }

            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<TripItem>> GetByUserId(Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var models = await dbContext.TripItems
                .LoadWith(t => t.User)
                .Where(t => t.UserId == userId && t.State != (int)TripState.Completed)
                .ToListAsync(ct);

            // Для каждой поездки загружаем попутчиков
            var result = new List<TripItem>();
            foreach (var model in models)
            {
                var travelers = await dbContext.TripItemTravelers
                    .LoadWith(t => t.User)
                    .Where(t => t.TripItemId == model.Id)
                    .ToListAsync(ct);

                model.TripItemTravelers = travelers;
                result.Add(ModelMapper.MapFromModel(model));
            }

            return result.AsReadOnly();
        }

        public async Task<bool> IsTraveler(Guid tripId, Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            return await dbContext.TripItemTravelers
                .AnyAsync(t => t.TripItemId == tripId && t.UserId == userId, ct);
        }

        public async Task RemoveTraveler(Guid tripId, Guid userId, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            await dbContext.TripItemTravelers
                .Where(t => t.TripItemId == tripId && t.UserId == userId)
                .DeleteAsync(ct);
        }

        public async Task Update(TripItem item, CancellationToken ct)
        {
            using var dbContext = _factory.CreateDataContext();
            var model = ModelMapper.MapToModel(item);
            await dbContext.UpdateAsync(model);
        }
    }
}