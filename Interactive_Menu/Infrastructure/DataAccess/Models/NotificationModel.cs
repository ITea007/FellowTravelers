using LinqToDB.Mapping;

namespace FellowTravelers.Core.DataAccess.Models
{
    [Table("Notification")]
    public class NotificationModel
    {
        [PrimaryKey]
        [Column("Id")]
        public Guid Id { get; set; }

        [Column("UserId")]
        public Guid UserId { get; set; }

        [Column("Type")]
        public required string Type { get; set; }

        [Column("Text")]
        public required string Text { get; set; }

        [Column("ScheduledAt")]
        public DateTime ScheduledAt { get; set; }

        [Column("IsNotified")]
        public bool IsNotified { get; set; }

        [Column("NotifiedAt")]
        public DateTime? NotifiedAt { get; set; }

        [Association(ThisKey = nameof(UserId), OtherKey = nameof(TripUserModel.UserId))]
        public TripUserModel User { get; set; } = null!;
    }
}
