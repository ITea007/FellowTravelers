using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Services;
using System.Text;

namespace FellowTravelers.Infrastructure.BackgroundTasks
{
    public class TodayBackgroundTask : BackgroundTask
    {
        private readonly INotificationService _notificationService;
        private readonly IUserRepository _userRepository;
        private readonly ITripRepository _tripRepository;

        public TodayBackgroundTask(
            INotificationService notificationService,
            IUserRepository userRepository,
            ITripRepository tripRepository)
            : base(TimeSpan.FromDays(1), nameof(TodayBackgroundTask))
        {
            _notificationService = notificationService;
            _userRepository = userRepository;
            _tripRepository = tripRepository;
        }

        protected override async Task Execute(CancellationToken ct)
        {
            var users = await _userRepository.GetUsers(ct);
            var today = DateTime.UtcNow.Date;

            foreach (var user in users)
            {
                var todayTrips = await _tripRepository.GetTodayTrips(user.UserId, ct);

                if (todayTrips.Any())
                {
                    var tripList = new StringBuilder();
                    tripList.AppendLine($"Поездки на сегодня ({today:dd.MM.yyyy}):");

                    foreach (var trip in todayTrips)
                    {
                        var status = trip.State switch
                        {
                            TripState.Planned => "🟡 Запланирована",
                            TripState.Active => "🟢 Активна",
                            _ => "⚪"
                        };

                        tripList.AppendLine($"{status} {trip.Name} - {trip.PlannedDateTime:HH:mm}");
                        if (!string.IsNullOrEmpty(trip.Comment))
                            tripList.AppendLine($"   💬 {trip.Comment}");
                    }

                    await _notificationService.ScheduleNotification(
                        userId: user.UserId,
                        type: $"Today_{today:yyyyMMdd}",
                        text: tripList.ToString(),
                        scheduledAt: today.AddHours(9),
                        ct);
                }
                else
                {
                    await _notificationService.ScheduleNotification(
                        userId: user.UserId,
                        type: $"Today_{today:yyyyMMdd}",
                        text: "Сегодня поездок не запланировано.",
                        scheduledAt: today.AddHours(9),
                        ct);
                }
            }
        }
    }
}
