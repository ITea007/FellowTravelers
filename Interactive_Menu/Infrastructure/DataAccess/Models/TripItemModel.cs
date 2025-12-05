using LinqToDB.Mapping;

namespace FellowTravelers.Core.DataAccess.Models
{
    [Table("TripItem")]
    public class TripItemModel
    {
        [PrimaryKey]
        [Column("Id")]
        public Guid Id { get; set; }

        [Column("UserId")]
        public Guid UserId { get; set; }

        [Column("Name")]
        public required string Name { get; set; }

        [Column("Comment")]
        public required string Comment { get; set; }

        [Column("State")]
        public int State { get; set; }

        [Column("StartedAt")]
        public DateTime StartedAt { get; set; }

        [Column("FinishedAt")]
        public DateTime? FinishedAt { get; set; }

        [Column("PlannedDateTime")]
        public DateTime PlannedDateTime { get; set; }

        [Column("DepartureLatitude")]
        public double DepartureLatitude { get; set; }

        [Column("DepartureLongitude")]
        public double DepartureLongitude { get; set; }

        [Column("ArrivalLatitude")]
        public double ArrivalLatitude { get; set; }

        [Column("ArrivalLongitude")]
        public double ArrivalLongitude { get; set; }

        [Column("MaxTravelersCount")]
        public int MaxTravelersCount { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; }

        [Association(ThisKey = nameof(UserId), OtherKey = nameof(TripUserModel.UserId))]
        public TripUserModel User { get; set; } = null!;

        [Association(ThisKey = nameof(Id), OtherKey = nameof(TripItemTravelerModel.TripItemId))]
        public ICollection<TripItemTravelerModel> TripItemTravelers { get; set; } = new List<TripItemTravelerModel>();
    }
}