using FellowTravelers.Core.Entities;

namespace FellowTravelers.Core.DataAccess
{
    public interface ITripRepository
    {
        // Основные операции с поездками
        Task<TripItem?> Get(Guid id, CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetByUserId(Guid userId, CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetAllTrips(CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetTripsByState(TripState state, CancellationToken ct);
        Task<TripItem> Add(TripItem item, CancellationToken ct);
        Task Update(TripItem item, CancellationToken ct);
        Task Delete(Guid id, CancellationToken ct);

        // Операции с попутчиками
        Task AddTraveler(Guid tripId, Guid userId, CancellationToken ct);
        Task RemoveTraveler(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> IsTraveler(Guid tripId, Guid userId, CancellationToken ct);
        Task<IReadOnlyList<TripUser>> GetTravelers(Guid tripId, CancellationToken ct);
        Task<int> GetTravelersCount(Guid tripId, CancellationToken ct);

        // Вспомогательные методы
        Task<bool> ExistsByName(Guid userId, string name, CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetTodayTrips(Guid userId, CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetUserTrips(Guid userId, CancellationToken ct);
    }
}