using LinqToDB.Mapping;

namespace FellowTravelers.Core.DataAccess.Models
{
    [Table("TripUser")]
    public class TripUserModel
    {
        [PrimaryKey]
        [Column("UserId")]
        public Guid UserId { get; set; }

        [Column("TelegramUserId")]
        public long TelegramUserId { get; set; }

        [Column("TelegramUserName")]
        public required string TelegramUserName { get; set; }

        [Column("RegisteredAt")]
        public DateTime RegisteredAt { get; set; }
    }
}