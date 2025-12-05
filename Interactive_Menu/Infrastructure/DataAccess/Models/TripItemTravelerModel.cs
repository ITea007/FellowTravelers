using LinqToDB.Mapping;

namespace FellowTravelers.Core.DataAccess.Models
{
    [Table("TripItemTravelers")]
    public class TripItemTravelerModel
    {
        [Column("TripItemId")]
        public Guid TripItemId { get; set; }

        [Column("UserId")]
        public Guid UserId { get; set; }

        [Column("JoinedAt")]
        public DateTime JoinedAt { get; set; }

        [Association(ThisKey = nameof(TripItemId), OtherKey = nameof(TripItemModel.Id))]
        public TripItemModel TripItem { get; set; } = null!;

        [Association(ThisKey = nameof(UserId), OtherKey = nameof(TripUserModel.UserId))]
        public TripUserModel User { get; set; } = null!;
    }
}