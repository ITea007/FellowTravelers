using FellowTravelers.Application.Scenarios.Interfaces;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Services;
using FellowTravelers.Presentation.TelegramBot.Helpers;
using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace FellowTravelers.Application.Scenarios.TripScenarios
{
    internal class CreateTripScenario : IScenario
    {
        private readonly IUserService _userService;
        private readonly ITripService _tripService;
        private readonly Helper _helper;

        public CreateTripScenario(IUserService userService, ITripService tripService, Helper helper)
        {
            _userService = userService;
            _tripService = tripService;
            _helper = helper;
        }

        public bool CanHandle(ScenarioType scenario)
        {
            return scenario == ScenarioType.CreateTrip;
        }

        public async Task<ScenarioResult> HandleMessageAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            switch (context.CurrentStep)
            {
                case null: return await OnStartStep(bot, context, update, ct);
                case "Name": return await OnNameStep(bot, context, update, ct);
                case "Departure": return await OnDepartureStep(bot, context, update, ct);
                case "Arrival": return await OnArrivalStep(bot, context, update, ct);
                case "DateTime": return await OnDateTimeStep(bot, context, update, ct);
                case "MaxTravelers": return await OnMaxTravelersStep(bot, context, update, ct);
                case "Comment": return await OnCommentStep(bot, context, update, ct);
                default: return ScenarioResult.Completed;
            }
        }

        private async Task<ScenarioResult> OnStartStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.From == null)
                return ScenarioResult.Completed;

            var user = await _userService.GetUser(update.Message.From.Id, ct);
            if (user == null)
                return ScenarioResult.Completed;

            context.Data["User"] = user;
            await bot.SendMessage(update.Message.Chat.Id, "Добавьте название поездки:",
                replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);

            context.CurrentStep = "Name";
            return ScenarioResult.Transition;
        }

        private async Task<ScenarioResult> OnNameStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.Text == null)
                return ScenarioResult.Transition;

            context.Data["Name"] = update.Message.Text.Trim();
            await bot.SendMessage(update.Message.Chat.Id,
                "Укажите точку отправления (отправьте местоположение):",
                replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);

            context.CurrentStep = "Departure";
            return ScenarioResult.Transition;
        }

        private async Task<ScenarioResult> OnDepartureStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            
            if (update.Message?.Location == null)
            {
                if (update.Message == null) return ScenarioResult.Transition;
                await bot.SendMessage(update.Message.Chat.Id,
                    "Пожалуйста, отправьте местоположение. Нажмите на скрепку рядом с полем ввода и выберите 'Местоположение'.",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);
                return ScenarioResult.Transition;
            }

            context.Data["DepartureLat"] = update.Message.Location.Latitude;
            context.Data["DepartureLon"] = update.Message.Location.Longitude;

            await bot.SendMessage(update.Message.Chat.Id,
                "Укажите точку прибытия (отправьте местоположение):",
                replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);

            context.CurrentStep = "Arrival";
            return ScenarioResult.Transition;
        }

        private async Task<ScenarioResult> OnArrivalStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.Location == null)
            {
                if (update.Message == null) return ScenarioResult.Transition;
                await bot.SendMessage(update.Message.Chat.Id,
                    "Пожалуйста, отправьте местоположение. Нажмите на скрепку рядом с полем ввода и выберите 'Местоположение'.",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);
                return ScenarioResult.Transition;
            }

            context.Data["ArrivalLat"] = update.Message.Location.Latitude;
            context.Data["ArrivalLon"] = update.Message.Location.Longitude;

            await bot.SendMessage(update.Message.Chat.Id,
                "Добавьте время и дату отправления в формате dd.MM.yyyy HH:mm",
                replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);

            context.CurrentStep = "DateTime";
            return ScenarioResult.Transition;
        }

        private async Task<ScenarioResult> OnDateTimeStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.Text == null)
                return ScenarioResult.Transition;

            if (DateTime.TryParseExact(update.Message.Text.Trim(), "dd.MM.yyyy HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime))
            {
                if (dateTime <= DateTime.UtcNow)
                {
                    await bot.SendMessage(update.Message.Chat.Id,
                        "Время отправления должно быть в будущем. Попробуйте снова:",
                        replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);
                    return ScenarioResult.Transition;
                }

                context.Data["PlannedDateTime"] = dateTime;
                await bot.SendMessage(update.Message.Chat.Id,
                    "Добавьте максимальное количество попутчиков, кроме Вас:",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);

                context.CurrentStep = "MaxTravelers";
                return ScenarioResult.Transition;
            }
            else
            {
                await bot.SendMessage(update.Message.Chat.Id,
                    "Неверный формат. Используйте формат dd.MM.yyyy HH:mm. Попробуйте снова:",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);
                return ScenarioResult.Transition;
            }
        }

        private async Task<ScenarioResult> OnMaxTravelersStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.Text == null)
                return ScenarioResult.Transition;

            if (int.TryParse(update.Message.Text.Trim(), out int maxTravelers) && maxTravelers > 0)
            {
                context.Data["MaxTravelers"] = maxTravelers;
                await bot.SendMessage(update.Message.Chat.Id,
                    "Добавьте комментарий к поездке (не более 255 символов):",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);

                context.CurrentStep = "Comment";
                return ScenarioResult.Transition;
            }
            else
            {
                await bot.SendMessage(update.Message.Chat.Id,
                    "Неверный формат. Введите число больше 0. Попробуйте снова:",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);
                return ScenarioResult.Transition;
            }
        }

        private async Task<ScenarioResult> OnCommentStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.Text == null)
                return ScenarioResult.Transition;

            var comment = update.Message.Text.Trim();
            if (comment.Length > 255)
            {
                await bot.SendMessage(update.Message.Chat.Id,
                    "Комментарий слишком длинный (максимум 255 символов). Сократите и попробуйте снова:",
                    replyMarkup: _helper._cancelKeyboard, cancellationToken: ct);
                return ScenarioResult.Transition;
            }

            try
            {
                var user = (TripUser)context.Data["User"];
                var trip = await _tripService.CreateTrip(
                    user,
                    (string)context.Data["Name"],
                    comment,
                    (double)context.Data["DepartureLat"],
                    (double)context.Data["DepartureLon"],
                    (double)context.Data["ArrivalLat"],
                    (double)context.Data["ArrivalLon"],
                    (DateTime)context.Data["PlannedDateTime"],
                    (int)context.Data["MaxTravelers"],
                    ct
                );

                await bot.SendMessage(update.Message.Chat.Id,
                    $"Поездка номер `{trip.Id}` создана.",
                    ParseMode.Markdown,
                    replyMarkup: _helper._keyboardAfterRegistration,
                    cancellationToken: ct);

                return ScenarioResult.Completed;
            }
            catch (Exception ex)
            {
                await bot.SendMessage(update.Message.Chat.Id,
                    $"Ошибка при создании поездки: {ex.Message}",
                    replyMarkup: _helper._keyboardAfterRegistration,
                    cancellationToken: ct);
                return ScenarioResult.Completed;
            }
        }
    }

}