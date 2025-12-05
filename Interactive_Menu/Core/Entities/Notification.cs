
namespace FellowTravelers.Core.Entities
{
    public class Notification
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Type { get; set; } = string.Empty; //Тип нотификации
        public string Text { get; set; } = string.Empty; //Текст, который будет отправлен
        public DateTime ScheduledAt { get; set; } //Запланированная дата отправки
        public bool IsNotified { get; set; } //Флаг отправки
        public DateTime? NotifiedAt { get; set; } //Фактическая дата отправки
        public TripUser User { get; set; } = null!;
    }
}
