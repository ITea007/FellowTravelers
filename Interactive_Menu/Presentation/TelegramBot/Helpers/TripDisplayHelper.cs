using FellowTravelers.Core.Entities;
using FellowTravelers.Presentation.TelegramBot.Dto;
using System.Text;
using Telegram.Bot.Types.ReplyMarkups;

namespace FellowTravelers.Presentation.TelegramBot.Helpers
{
    internal static class TripDisplayHelper
    {
        public static string FormatTripForDisplay(TripItem trip)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"🛣️ *Поездка: {trip.Name}*");
            sb.AppendLine($"🔢 *Номер:* `{trip.Id}`");
            sb.AppendLine($"📍 *Отправление от точки:*");
            sb.AppendLine($"   Координаты: `{trip.DepartureLatitude:F6}, {trip.DepartureLongitude:F6}`");
            sb.AppendLine($"🎯 *Прибытие в точку:*");
            sb.AppendLine($"   Координаты: `{trip.ArrivalLatitude:F6}, {trip.ArrivalLongitude:F6}`");
            sb.AppendLine($"🕒 *Время отправления:* {trip.PlannedDateTime:dd.MM.yyyy HH:mm}");
            sb.AppendLine($"👥 *Максимальное количество попутчиков, кроме Вас:* {trip.MaxTravelersCount}");
            sb.AppendLine($"💬 *Комментарий:* {trip.Comment}");
            sb.AppendLine($"👤 *Создатель поездки:* @{trip.User.TelegramUserName}");

            if (trip.Travelers.Any())
            {
                var travelers = string.Join(", ", trip.Travelers.Select(t => $"@{t.TelegramUserName}"));
                sb.AppendLine($"🤝 *Попутчики:* {travelers}");
            }
            else
            {
                sb.AppendLine($"🤝 *Попутчики:* пока нет");
            }

            var status = trip.State switch
            {
                TripState.Planned => "🟡 Запланирована",
                TripState.Active => "🟢 Активна",
                TripState.Completed => "🔴 Завершена",
                _ => "⚪ Неизвестно"
            };
            sb.AppendLine($"📊 *Статус:* {status}");

            return sb.ToString();
        }

        public static InlineKeyboardMarkup CreateTripActionButtons(Guid tripId, TripUser currentUser, TripItem trip)
        {
            var buttons = new List<InlineKeyboardButton[]>();

            // Кнопка "Начать поездку" - только для создателя и если поездка запланирована
            if (currentUser.UserId == trip.UserId && trip.State == TripState.Planned)
            {
                var startCallback = new TripCallbackDto { Action = "start_trip", TripId = tripId };
                buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("▶️ Начать поездку", startCallback.ToString()) });
            }

            // Кнопка "Закончить поездку" - только для создателя и если поездка активна
            if (currentUser.UserId == trip.UserId && trip.State == TripState.Active)
            {
                var finishCallback = new TripCallbackDto { Action = "finish_trip", TripId = tripId };
                buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("⏹️ Закончить поездку", finishCallback.ToString()) });
            }

            // Кнопка "Присоединиться к поездке" - только если пользователь не создатель и не участник
            if (currentUser.UserId != trip.UserId &&
                trip.State == TripState.Planned &&
                !trip.Travelers.Any(t => t.UserId == currentUser.UserId))
            {
                var joinCallback = new TripCallbackDto { Action = "join_trip", TripId = tripId };
                buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("🤝 Присоединиться к поездке", joinCallback.ToString()) });
            }

            // Кнопка "Покинуть поездку" - только если пользователь участник (но не создатель)
            if (currentUser.UserId != trip.UserId &&
                trip.Travelers.Any(t => t.UserId == currentUser.UserId))
            {
                var leaveCallback = new TripCallbackDto { Action = "leave_trip", TripId = tripId };
                buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("🚪 Покинуть поездку", leaveCallback.ToString()) });
            }

            return new InlineKeyboardMarkup(buttons);
        }
    }

}
