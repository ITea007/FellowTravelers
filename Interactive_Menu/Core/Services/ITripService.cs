using FellowTravelers.Core.Entities;

namespace FellowTravelers.Core.Services
{
    public interface ITripService
    {
        // Основные операции
        Task<TripItem> CreateTrip(TripUser user, string name, string comment,
            double departureLat, double departureLon,
            double arrivalLat, double arrivalLon,
            DateTime plannedDateTime, int maxTravelersCount,
            CancellationToken ct);

        Task<bool> StartTrip(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> FinishTrip(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> JoinTrip(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> LeaveTrip(Guid tripId, Guid userId, CancellationToken ct);

        // Получение данных
        Task<TripItem?> GetTrip(Guid tripId, CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetAllTrips(CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetUserTrips(Guid userId, CancellationToken ct);
        Task<IReadOnlyList<TripItem>> GetMyTrips(Guid userId, CancellationToken ct);

        // Вспомогательные методы
        Task<bool> CanUserStartTrip(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> CanUserFinishTrip(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> CanUserJoinTrip(Guid tripId, Guid userId, CancellationToken ct);
        Task<bool> CanUserLeaveTrip(Guid tripId, Guid userId, CancellationToken ct);
    }
}