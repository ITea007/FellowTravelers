
namespace FellowTravelers.Core.Entities
{
    public class TripUser
    {
        public Guid UserId { get; set; }
        public long TelegramUserId { get; set; }
        public string TelegramUserName { get; set; } = string.Empty;
        public DateTime RegisteredAt { get; set; }

        // Навигационные свойства
        public ICollection<TripItem> CreatedTrips { get; set; } = new List<TripItem>();
        public ICollection<TripItem> TraveledTrips { get; set; } = new List<TripItem>();
    }
}