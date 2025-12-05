using FellowTravelers.Application.Scenarios.Interfaces;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Services;
using FellowTravelers.Presentation.TelegramBot.Dto;
using FellowTravelers.Presentation.TelegramBot.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace FellowTravelers.Application.Scenarios.TripScenarios
{
    internal class JoinTripScenario : IScenario
    {
        private readonly IUserService _userService;
        private readonly ITripService _tripService;
        private readonly Helper _helper;

        public JoinTripScenario(IUserService userService, ITripService tripService, Helper helper)
        {
            _userService = userService;
            _tripService = tripService;
            _helper = helper;
        }

        public bool CanHandle(ScenarioType scenario)
        {
            return scenario == ScenarioType.JoinTrip;
        }

        public async Task<ScenarioResult> HandleMessageAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            switch (context.CurrentStep)
            {
                case null: return await OnStartStep(bot, context, update, ct);
                case "Confirmation": return await OnConfirmationStep(bot, context, update, ct);
                default: return ScenarioResult.Completed;
            }
        }

        private async Task<ScenarioResult> OnStartStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.CallbackQuery?.From == null || update.CallbackQuery.Message == null)
                return ScenarioResult.Completed;

            await bot.AnswerCallbackQuery(update.CallbackQuery.Id, cancellationToken: ct);

            var callbackData = TripCallbackDto.FromString(update.CallbackQuery.Data ?? "");
            if (callbackData.TripId == Guid.Empty)
                return ScenarioResult.Completed;

            var user = await _userService.GetUser(update.CallbackQuery.From.Id, ct);
            if (user == null) return ScenarioResult.Completed;

            // Проверка прав
            var canJoin = await _tripService.CanUserJoinTrip(callbackData.TripId, user.UserId, ct);
            if (!canJoin)
            {
                await bot.EditMessageText(
                    update.CallbackQuery.Message.Chat.Id,
                    update.CallbackQuery.Message.MessageId,
                    "Недостаточно прав для присоединения к поездке или поездка уже начата, либо нет свободных мест.",
                    cancellationToken: ct);
                return ScenarioResult.Completed;
            }

            context.Data["TripId"] = callbackData.TripId;
            context.Data["User"] = user;
            context.Data["ChatId"] = update.CallbackQuery.Message.Chat.Id;
            context.Data["MessageId"] = update.CallbackQuery.Message.MessageId;

            var inlineKeyboard = new InlineKeyboardMarkup(new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("✅ Да", $"join_trip_yes|{callbackData.TripId}"),
                    InlineKeyboardButton.WithCallbackData("❌ Нет", $"join_trip_no|{callbackData.TripId}")
                }
            });

            await bot.EditMessageText(
                update.CallbackQuery.Message.Chat.Id,
                update.CallbackQuery.Message.MessageId,
                "Вы действительно хотите присоединиться к поездке?",
                replyMarkup: inlineKeyboard,
                cancellationToken: ct);

            context.CurrentStep = "Confirmation";
            return ScenarioResult.Transition;
        }

        private async Task<ScenarioResult> OnConfirmationStep(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.CallbackQuery?.From == null)
                return ScenarioResult.Completed;

            await bot.AnswerCallbackQuery(update.CallbackQuery.Id, cancellationToken: ct);

            var callbackData = CallbackDto.FromString(update.CallbackQuery.Data ?? "");
            var tripId = (Guid)context.Data["TripId"];
            var chatId = (long)context.Data["ChatId"];
            var messageId = (int)context.Data["MessageId"];

            if (callbackData.Action == "join_trip_yes")
            {
                var user = (TripUser)context.Data["User"];
                var success = await _tripService.JoinTrip(tripId, user.UserId, ct);

                if (success)
                {
                    await bot.EditMessageText(
                        chatId,
                        messageId,
                        $"Вы присоединились к поездке `{tripId}`.",
                        ParseMode.Markdown,
                        cancellationToken: ct);
                }
                else
                {
                    await bot.EditMessageText(
                        chatId,
                        messageId,
                        "Не удалось присоединиться к поездке. Возможно, места закончились или поездка уже начата.",
                        cancellationToken: ct);
                }
            }
            else
            {
                await bot.EditMessageText(
                    chatId,
                    messageId,
                    "Присоединение к поездке отменено.",
                    cancellationToken: ct);
            }

            return ScenarioResult.Completed;
        }
    }

}
