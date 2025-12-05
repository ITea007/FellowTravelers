using FellowTravelers.Core.DataAccess.Models;
using FellowTravelers.Core.Entities;

namespace FellowTravelers.Infrastructure.DataAccess.Mappings
{
    internal static class ModelMapper
    {
        public static TripUser MapFromModel(TripUserModel model)
        {
            ArgumentNullException.ThrowIfNull(model);

            return new TripUser
            {
                UserId = model.UserId,
                TelegramUserId = model.TelegramUserId,
                TelegramUserName = model.TelegramUserName,
                RegisteredAt = model.RegisteredAt
            };
        }

        public static TripUserModel MapToModel(TripUser entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new TripUserModel
            {
                UserId = entity.UserId,
                TelegramUserId = entity.TelegramUserId,
                TelegramUserName = entity.TelegramUserName,
                RegisteredAt = entity.RegisteredAt
            };
        }

        public static TripItem MapFromModel(TripItemModel model)
        {
            ArgumentNullException.ThrowIfNull(model);

            var tripItem = new TripItem
            {
                Id = model.Id,
                UserId = model.UserId,
                User = MapFromModel(model.User),
                Name = model.Name,
                Comment = model.Comment,
                State = (TripState)model.State,
                StartedAt = model.StartedAt,
                FinishedAt = model.FinishedAt,
                PlannedDateTime = model.PlannedDateTime,
                DepartureLatitude = model.DepartureLatitude,
                DepartureLongitude = model.DepartureLongitude,
                ArrivalLatitude = model.ArrivalLatitude,
                ArrivalLongitude = model.ArrivalLongitude,
                MaxTravelersCount = model.MaxTravelersCount,
                CreatedAt = model.CreatedAt
            };

            // Добавляем попутчиков
            if (model.TripItemTravelers != null)
            {
                foreach (var traveler in model.TripItemTravelers)
                {
                    tripItem.Travelers.Add(MapFromModel(traveler.User));
                }
            }

            return tripItem;
        }

        public static TripItemModel MapToModel(TripItem entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new TripItemModel
            {
                Id = entity.Id,
                UserId = entity.UserId,
                Name = entity.Name,
                Comment = entity.Comment,
                State = (int)entity.State,
                StartedAt = entity.StartedAt,
                FinishedAt = entity.FinishedAt,
                PlannedDateTime = entity.PlannedDateTime,
                DepartureLatitude = entity.DepartureLatitude,
                DepartureLongitude = entity.DepartureLongitude,
                ArrivalLatitude = entity.ArrivalLatitude,
                ArrivalLongitude = entity.ArrivalLongitude,
                MaxTravelersCount = entity.MaxTravelersCount,
                CreatedAt = entity.CreatedAt
            };
        }

        public static NotificationModel MapToModel(Notification entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new NotificationModel
            {
                Id = entity.Id,
                UserId = entity.UserId,
                Type = entity.Type,
                Text = entity.Text,
                ScheduledAt = entity.ScheduledAt,
                IsNotified = entity.IsNotified,
                NotifiedAt = entity.NotifiedAt
            };
        }

        public static Notification MapFromModel(NotificationModel model)
        {
            ArgumentNullException.ThrowIfNull(model);

            return new Notification
            {
                Id = model.Id,
                User = model.User != null ? MapFromModel(model.User) : throw new InvalidDataException("Notification must have User"),
                UserId = model.UserId,
                Type = model.Type,
                Text = model.Text,
                ScheduledAt = model.ScheduledAt,
                IsNotified = model.IsNotified,
                NotifiedAt = model.NotifiedAt
            };
        }
    }
}