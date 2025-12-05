
namespace FellowTravelers.Core.Entities
{

    public class TripItem
    {
        public Guid Id { get; init; }
        public Guid UserId { get; init; } // Создатель поездки
        public TripUser User { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public TripState State { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public DateTime PlannedDateTime { get; set; } // Время отправления

        // Координаты отправления
        public double DepartureLatitude { get; set; }
        public double DepartureLongitude { get; set; }

        // Координаты прибытия
        public double ArrivalLatitude { get; set; }
        public double ArrivalLongitude { get; set; }

        public int MaxTravelersCount { get; set; }
        public DateTime CreatedAt { get; init; }

        // Навигационные свойства
        public ICollection<TripUser> Travelers { get; set; } = new List<TripUser>();
    }
}