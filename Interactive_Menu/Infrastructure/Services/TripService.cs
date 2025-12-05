using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Exceptions;
using FellowTravelers.Core.Services;

namespace FellowTravelers.Infrastructure.Services
{
    internal class TripService : ITripService
    {
        private readonly ITripRepository _tripRepository;

        public TripService(ITripRepository tripRepository)
        {
            _tripRepository = tripRepository;
        }

        public async Task<TripItem> CreateTrip(TripUser user, string name, string comment,
            double departureLat, double departureLon,
            double arrivalLat, double arrivalLon,
            DateTime plannedDateTime, int maxTravelersCount,
            CancellationToken ct)
        {
            // Проверка уникальности названия
            if (await _tripRepository.ExistsByName(user.UserId, name, ct))
                throw new DuplicateTripException(name);

            var trip = new TripItem
            {
                Id = Guid.NewGuid(),
                UserId = user.UserId,
                User = user,
                Name = name,
                Comment = comment,
                State = TripState.Planned,
                StartedAt = DateTime.MinValue,
                PlannedDateTime = plannedDateTime,
                DepartureLatitude = departureLat,
                DepartureLongitude = departureLon,
                ArrivalLatitude = arrivalLat,
                ArrivalLongitude = arrivalLon,
                MaxTravelersCount = maxTravelersCount,
                CreatedAt = DateTime.UtcNow
            };

            await _tripRepository.Add(trip, ct);
            return trip;
        }

        public async Task<bool> StartTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            if (trip == null || trip.UserId != userId || trip.State != TripState.Planned)
                return false;

            trip.State = TripState.Active;
            trip.StartedAt = DateTime.UtcNow;
            await _tripRepository.Update(trip, ct);
            return true;
        }

        public async Task<bool> FinishTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            if (trip == null || trip.UserId != userId || trip.State != TripState.Active)
                return false;

            trip.State = TripState.Completed;
            trip.FinishedAt = DateTime.UtcNow;
            await _tripRepository.Update(trip, ct);
            return true;
        }

        public async Task<bool> JoinTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            if (trip == null || trip.UserId == userId ||
                trip.State != TripState.Planned ||
                await _tripRepository.IsTraveler(tripId, userId, ct))
                return false;

            // Проверка на максимальное количество попутчиков
            var travelersCount = await _tripRepository.GetTravelersCount(tripId, ct);
            if (travelersCount >= trip.MaxTravelersCount)
                return false;

            await _tripRepository.AddTraveler(tripId, userId, ct);
            return true;
        }

        public async Task<bool> LeaveTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            if (trip == null || trip.UserId == userId || !await _tripRepository.IsTraveler(tripId, userId, ct))
                return false;

            await _tripRepository.RemoveTraveler(tripId, userId, ct);
            return true;
        }

        public async Task<TripItem?> GetTrip(Guid tripId, CancellationToken ct)
        {
            return await _tripRepository.Get(tripId, ct);
        }

        public async Task<IReadOnlyList<TripItem>> GetAllTrips(CancellationToken ct)
        {
            return await _tripRepository.GetAllTrips(ct);
        }

        public async Task<IReadOnlyList<TripItem>> GetUserTrips(Guid userId, CancellationToken ct)
        {
            return await _tripRepository.GetByUserId(userId, ct);
        }

        public async Task<IReadOnlyList<TripItem>> GetMyTrips(Guid userId, CancellationToken ct)
        {
            return await _tripRepository.GetUserTrips(userId, ct);
        }

        // Вспомогательные методы для проверки прав
        public async Task<bool> CanUserStartTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            return trip != null && trip.UserId == userId && trip.State == TripState.Planned;
        }

        public async Task<bool> CanUserFinishTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            return trip != null && trip.UserId == userId && trip.State == TripState.Active;
        }

        public async Task<bool> CanUserJoinTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            if (trip == null || trip.UserId == userId || trip.State != TripState.Planned)
                return false;

            var isTraveler = await _tripRepository.IsTraveler(tripId, userId, ct);
            var travelersCount = await _tripRepository.GetTravelersCount(tripId, ct);

            return !isTraveler && travelersCount < trip.MaxTravelersCount;
        }

        public async Task<bool> CanUserLeaveTrip(Guid tripId, Guid userId, CancellationToken ct)
        {
            var trip = await _tripRepository.Get(tripId, ct);
            if (trip == null || trip.UserId == userId)
                return false;

            return await _tripRepository.IsTraveler(tripId, userId, ct);
        }
    }
}