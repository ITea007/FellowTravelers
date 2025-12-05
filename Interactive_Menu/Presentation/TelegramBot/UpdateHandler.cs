using FellowTravelers.Application.Scenarios;
using FellowTravelers.Application.Scenarios.Interfaces;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Exceptions;
using FellowTravelers.Core.Services;
using FellowTravelers.Presentation.TelegramBot.Dto;
using FellowTravelers.Presentation.TelegramBot.Helpers;
using System.Text;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace FellowTravelers.Presentation.TelegramBot
{
    internal class UpdateHandler : IUpdateHandler
    {
        private IUserService _userService;
        private ITripService _tripService;
        private Helper _helper;
        private IEnumerable<IScenario> _scenarios;
        private IScenarioContextRepository _contextRepository;
        private ITelegramBotClient _bot;
        private static int _pageSize = 5;

        public delegate void MessageEventHandler(string message, long telegramId);
        public event MessageEventHandler? OnHandleEventStarted;
        public event MessageEventHandler? OnHandleEventCompleted;

        public List<BotCommand> CommandsAfterRegistration { get; } = new List<BotCommand> {
            new BotCommand("/create", "Создать новую поездку"),
            new BotCommand("/all", "Просмотреть все поездки"),
            new BotCommand("/mytrips", "Мои поездки"),
            new BotCommand("/help", "Показывает справку по командам"),
            new BotCommand("/info", "Показывает информацию по боту"),
            new BotCommand("/start", "Начинает работу с ботом")
        };

        public List<BotCommand> CommandsBeforeRegistration { get; } = new List<BotCommand> {
            new BotCommand("/start", "Начинает работу с ботом"),
            new BotCommand("/help", "Показывает справку по командам"),
            new BotCommand("/info", "Показывает информацию по боту")
        };

        public UpdateHandler(ITelegramBotClient botClient, IUserService userService,
            ITripService tripService, IEnumerable<IScenario> scenarios,
            IScenarioContextRepository contextRepository, Helper helper)
        {
            _bot = botClient;
            _userService = userService;
            _tripService = tripService;
            _scenarios = scenarios;
            _contextRepository = contextRepository;
            _helper = helper;
        }

        private async Task OnCallbackQuery(Update update, CallbackQuery callbackQuery, CancellationToken ct)
        {
            if (callbackQuery.Message is null || callbackQuery.From is null)
            {
                await _bot.AnswerCallbackQuery(callbackQuery.Id, "Ошибка обработки запроса", cancellationToken: ct);
                return;
            }

            // Проверка регистрации пользователя
            var user = await _userService.GetUser(callbackQuery.From.Id, ct);
            if (user is null)
            {
                await _bot.AnswerCallbackQuery(callbackQuery.Id, "Вы не зарегистрированы. Используйте /start", cancellationToken: ct);
                return;
            }

            // Проверка на активный сценарий
            var context = await _contextRepository.GetContext(callbackQuery.From.Id, ct);
            if (context is not null)
            {
                await ProcessScenario(context, update, ct);
                await _bot.AnswerCallbackQuery(callbackQuery.Id, cancellationToken: ct);
                return;
            }

            // Обработка callback данных
            var callbackData = CallbackDto.FromString(callbackQuery.Data ?? "");

            switch (callbackData.Action)
            {
                case "show_trip":
                    await HandleShowTripCallback(callbackQuery, ct);
                    break;
                case "show_trips":
                    await HandleShowTripsCallback(callbackQuery, ct);
                    break;
                case "start_trip":
                    await StartTripScenario(callbackQuery, ct);
                    break;
                case "finish_trip":
                    await FinishTripScenario(callbackQuery, ct);
                    break;
                case "join_trip":
                    await JoinTripScenario(callbackQuery, ct);
                    break;
                case "leave_trip":
                    await LeaveTripScenario(callbackQuery, ct);
                    break;
                default:
                    await _bot.AnswerCallbackQuery(callbackQuery.Id, "Неизвестное действие", cancellationToken: ct);
                    break;
            }

            await _bot.AnswerCallbackQuery(callbackQuery.Id, cancellationToken: ct);
        }

        private async Task HandleShowTripCallback(CallbackQuery callbackQuery, CancellationToken ct)
        {
            if (callbackQuery.Message is null || callbackQuery.From is null) return;

            var tripCallback = TripCallbackDto.FromString(callbackQuery.Data ?? "");
            var trip = await _tripService.GetTrip(tripCallback.TripId, ct);
            var user = await _userService.GetUser(callbackQuery.From.Id, ct);

            if (trip is null || user is null)
            {
                await _bot.EditMessageText(
                    callbackQuery.Message.Chat.Id,
                    callbackQuery.Message.MessageId,
                    "Поездка не найдена.",
                    cancellationToken: ct);
                return;
            }

            var tripText = TripDisplayHelper.FormatTripForDisplay(trip);
            var inlineKeyboard = TripDisplayHelper.CreateTripActionButtons(trip.Id, user, trip);

            await _bot.EditMessageText(
                callbackQuery.Message.Chat.Id,
                callbackQuery.Message.MessageId,
                tripText,
                ParseMode.Markdown,
                replyMarkup: inlineKeyboard,
                cancellationToken: ct);
        }

        private async Task HandleShowTripsCallback(CallbackQuery callbackQuery, CancellationToken ct)
        {
            if (callbackQuery.Message is null || callbackQuery.From is null) return;

            var tripCallback = TripCallbackDto.FromString(callbackQuery.Data ?? "");
            var user = await _userService.GetUser(callbackQuery.From.Id, ct);

            if (user is null) return;

            IReadOnlyList<TripItem> trips;
            string title;

            if (tripCallback.Action == "show_my_trips")
            {
                trips = await _tripService.GetMyTrips(user.UserId, ct);
                title = "Мои поездки:";
            }
            else
            {
                trips = await _tripService.GetAllTrips(ct);
                title = "Все поездки:";
            }

            if (trips.Count == 0)
            {
                await _bot.EditMessageText(
                    callbackQuery.Message.Chat.Id,
                    callbackQuery.Message.MessageId,
                    $"{title}\n\nСписок пуст.",
                    cancellationToken: ct);
                return;
            }

            var tripButtons = trips.Select(trip =>
            {
                var callback = new TripCallbackDto { Action = "show_trip", TripId = trip.Id };
                var statusIcon = trip.State switch
                {
                    TripState.Planned => "🟡",
                    TripState.Active => "🟢",
                    TripState.Completed => "🔴",
                    _ => "⚪"
                };
                return KeyValuePair.Create($"{statusIcon} {trip.Name} - {trip.PlannedDateTime:dd.MM.yyyy HH:mm}", callback.ToString());
            }).ToList();

            var inlineKeyboard = BuildPagedButtons(tripButtons, tripCallback);

            await _bot.EditMessageText(
                callbackQuery.Message.Chat.Id,
                callbackQuery.Message.MessageId,
                title,
                replyMarkup: inlineKeyboard,
                cancellationToken: ct);
        }

        private InlineKeyboardMarkup BuildPagedButtons(IReadOnlyList<KeyValuePair<string, string>> callbackData, TripCallbackDto tripDto)
        {
            var totalPages = (int)Math.Ceiling(callbackData.Count / (double)_pageSize);
            var currentPageButtons = callbackData.GetBatchByNumber(_pageSize, tripDto.Page).ToList();

            var keyboardButtons = new List<InlineKeyboardButton[]>();

            // Добавляем кнопки поездок
            foreach (var button in currentPageButtons)
            {
                keyboardButtons.Add(new[] { InlineKeyboardButton.WithCallbackData(button.Key, button.Value) });
            }

            // Добавляем кнопки навигации
            var navigationButtons = new List<InlineKeyboardButton>();

            if (tripDto.Page > 0)
            {
                var prevCallback = new TripCallbackDto
                {
                    Action = tripDto.Action,
                    TripId = tripDto.TripId,
                    Page = tripDto.Page - 1
                };
                navigationButtons.Add(InlineKeyboardButton.WithCallbackData("⬅️", prevCallback.ToString()));
            }

            if (tripDto.Page < totalPages - 1 && totalPages > 1)
            {
                var nextCallback = new TripCallbackDto
                {
                    Action = tripDto.Action,
                    TripId = tripDto.TripId,
                    Page = tripDto.Page + 1
                };
                navigationButtons.Add(InlineKeyboardButton.WithCallbackData("➡️", nextCallback.ToString()));
            }

            if (navigationButtons.Any())
            {
                keyboardButtons.Add(navigationButtons.ToArray());
            }

            return new InlineKeyboardMarkup(keyboardButtons);
        }

        private async Task ShowTripsList(long chatId, IReadOnlyList<TripItem> trips, string title, int page, CancellationToken ct)
        {
            if (trips.Count == 0)
            {
                await _bot.SendMessage(
                    chatId,
                    $"{title}\n\nСписок пуст.",
                    cancellationToken: ct);
                return;
            }

            var tripButtons = trips.Select(trip =>
            {
                var callback = new TripCallbackDto { Action = "show_trip", TripId = trip.Id };
                var statusIcon = trip.State switch
                {
                    TripState.Planned => "🟡",
                    TripState.Active => "🟢",
                    TripState.Completed => "🔴",
                    _ => "⚪"
                };
                return KeyValuePair.Create($"{statusIcon} {trip.Name} - {trip.PlannedDateTime:dd.MM.yyyy HH:mm}", callback.ToString());
            }).ToList();

            var listCallback = new TripCallbackDto { Action = "show_trips", Page = page };
            var inlineKeyboard = BuildPagedButtons(tripButtons, listCallback);

            await _bot.SendMessage(
                chatId,
                title,
                replyMarkup: inlineKeyboard,
                cancellationToken: ct);
        }

        private async Task StartTripScenario(CallbackQuery callbackQuery, CancellationToken ct)
        {
            var scenarioContext = new ScenarioContext(ScenarioType.StartTrip, callbackQuery.From.Id);
            var tripCallback = TripCallbackDto.FromString(callbackQuery.Data ?? "");
            scenarioContext.Data["TripId"] = tripCallback.TripId;
            await ProcessScenario(scenarioContext, new Update { CallbackQuery = callbackQuery }, ct);
        }

        private async Task FinishTripScenario(CallbackQuery callbackQuery, CancellationToken ct)
        {
            var scenarioContext = new ScenarioContext(ScenarioType.FinishTrip, callbackQuery.From.Id);
            var tripCallback = TripCallbackDto.FromString(callbackQuery.Data ?? "");
            scenarioContext.Data["TripId"] = tripCallback.TripId;
            await ProcessScenario(scenarioContext, new Update { CallbackQuery = callbackQuery }, ct);
        }

        private async Task JoinTripScenario(CallbackQuery callbackQuery, CancellationToken ct)
        {
            var scenarioContext = new ScenarioContext(ScenarioType.JoinTrip, callbackQuery.From.Id);
            var tripCallback = TripCallbackDto.FromString(callbackQuery.Data ?? "");
            scenarioContext.Data["TripId"] = tripCallback.TripId;
            await ProcessScenario(scenarioContext, new Update { CallbackQuery = callbackQuery }, ct);
        }

        private async Task LeaveTripScenario(CallbackQuery callbackQuery, CancellationToken ct)
        {
            var scenarioContext = new ScenarioContext(ScenarioType.LeaveTrip, callbackQuery.From.Id);
            var tripCallback = TripCallbackDto.FromString(callbackQuery.Data ?? "");
            scenarioContext.Data["TripId"] = tripCallback.TripId;
            await ProcessScenario(scenarioContext, new Update { CallbackQuery = callbackQuery }, ct);
        }

        public Task<IScenario> GetScenario(ScenarioType scenario)
        {
            var output = _scenarios.Where(s => s.CanHandle(scenario)).FirstOrDefault();
            if (output != null)
                return Task.FromResult(output);
            else
                throw new ScenarioNotFoundException(scenario.ToString());
        }

        public async Task ProcessScenario(ScenarioContext context, Update update, CancellationToken ct)
        {
            if (update.Message?.From is null && update.CallbackQuery?.From is null)
                return;

            var userId = update.Message?.From?.Id ?? update.CallbackQuery!.From!.Id;

            var scenario = await GetScenario(context.CurrentScenario);
            var result = await scenario.HandleMessageAsync(_bot, context, update, ct);

            if (result == ScenarioResult.Completed)
            {
                await _contextRepository.ResetContext(userId, ct);
            }
            else
            {
                await _contextRepository.SetContext(userId, context, ct);
            }
        }

        public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            try
            {
                await (update switch
                {
                    { Message: { } message } => HandleMessageUpdate(update, ct),
                    { CallbackQuery: { } callbackQuery } => OnCallbackQuery(update, callbackQuery, ct),
                    _ => Task.CompletedTask
                });
            }
            catch (Exception Ex)
            {
                await Console.Out.WriteLineAsync("Произошла непредвиденная ошибка:");
                await Console.Out.WriteLineAsync($"Тип исключения: {Ex.GetType()}");
                await Console.Out.WriteLineAsync($"Исключение: {Ex.Message}");
                await Console.Out.WriteLineAsync($"Трассировка стека: {Ex.StackTrace}");
                await Console.Out.WriteLineAsync($"Внутреннее исключение: {Ex.InnerException}");
            }
        }

        private async Task HandleMessageUpdate(Update update, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null) return;

            if (update.Message.Text != null)
            {
                OnHandleEventStarted?.Invoke(update.Message.Text, update.Message.From.Id);

                var command = update.Message.Text.Trim().ToLower();
                var trimmedCommand = command.Split(' ', 2)[0];
                var user = await _userService.GetUser(update.Message.From.Id, ct);

                // Проверка регистрации пользователя (кроме команды /start)
                if (trimmedCommand != "/start" && user == null)
                {
                    await _bot.SetMyCommands(CommandsBeforeRegistration, cancellationToken: ct);
                    await _bot.SendMessage(
                        update.Message.Chat,
                        "Вы не зарегистрированы. Нажмите /start для начала.",
                        replyMarkup: _helper._keyboardBeforeRegistration,
                        cancellationToken: ct);

                    OnHandleEventCompleted?.Invoke(update.Message.Text, update.Message.From.Id);
                    return;
                }

                // Проверка активного сценария
                var context = await _contextRepository.GetContext(update.Message.From.Id, ct);
                if (context is not null)
                {
                    if (trimmedCommand == "/cancel")
                    {
                        await OnCancelCommand(_bot, update, ct);
                        OnHandleEventCompleted?.Invoke(update.Message.Text, update.Message.From.Id);
                        return;
                    }

                    // Если сценарий активен - обрабатываем через ProcessScenario
                    await ProcessScenario(context, update, ct);
                    OnHandleEventCompleted?.Invoke(update.Message.Text, update.Message.From.Id);
                    return;
                }

                // Обработка команд для зарегистрированных пользователей
                if (user != null && CommandsAfterRegistration.Any(i => i.Command == trimmedCommand))
                {
                    await ExecuteCommand(_bot, update, trimmedCommand, ct);
                }
                // Обработка команд для незарегистрированных пользователей
                else if (user == null && CommandsBeforeRegistration.Any(i => i.Command == trimmedCommand))
                {
                    await ExecuteCommand(_bot, update, trimmedCommand, ct);
                }
                else
                {
                    await _bot.SendMessage(update.Message.Chat, "Неизвестная команда.", cancellationToken: ct);
                }

                OnHandleEventCompleted?.Invoke(update.Message.Text, update.Message.From.Id);
            }
            else if (update.Message.Location != null)
            {
                // Обработка отправки местоположения в рамках сценария
                var context = await _contextRepository.GetContext(update.Message.From.Id, ct);
                if (context is not null)
                {
                    await ProcessScenario(context, update, ct);
                }
                else
                {
                    await _bot.SendMessage(update.Message.Chat, "Получено местоположение, но нет активного сценария.", cancellationToken: ct);
                }
            }
            else
            {
                await _bot.SendMessage(update.Message.Chat, "Получено неподдерживаемое сообщение.", cancellationToken: ct);
                OnHandleEventCompleted?.Invoke("Unsupported message", update.Message.From.Id);
            }
        }

        private async Task OnCancelCommand(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null)
                return;

            var user = await _userService.GetUser(update.Message.From.Id, ct);
            if (user is null) throw new UserNotFoundException(update.Message.From.Id);
            await _contextRepository.ResetContext(user.TelegramUserId, ct);
            await botClient.SendMessage(update.Message.Chat, $"Текущий сценарий отменен", replyMarkup: _helper._keyboardAfterRegistration, cancellationToken: ct);
        }

        private async Task ExecuteCommand(ITelegramBotClient botClient, Update update, string command, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null)
                return;

            var user = await _userService.GetUser(update.Message.From.Id, ct);
            var isRegistered = user != null;

            // Установка соответствующих команд меню
            if (isRegistered)
            {
                await botClient.SetMyCommands(CommandsAfterRegistration, cancellationToken: ct);
            }
            else
            {
                await botClient.SetMyCommands(CommandsBeforeRegistration, cancellationToken: ct);
            }

            switch (command)
            {
                case "/start":
                    await OnStartCommand(botClient, update, ct);
                    break;
                case "/help":
                    await OnHelpCommand(botClient, update, ct);
                    break;
                case "/info":
                    await OnInfoCommand(botClient, update, ct);
                    break;
                case "/create":
                    if (isRegistered)
                        await OnCreateCommand(update, ct);
                    else
                        await botClient.SendMessage(update.Message.Chat, "Эта команда доступна только зарегистрированным пользователям.", cancellationToken: ct);
                    break;
                case "/all":
                    if (isRegistered)
                        await OnAllCommand(botClient, update, ct);
                    else
                        await botClient.SendMessage(update.Message.Chat, "Эта команда доступна только зарегистрированным пользователям.", cancellationToken: ct);
                    break;
                case "/mytrips":
                    if (isRegistered)
                        await OnMyTripsCommand(botClient, update, ct);
                    else
                        await botClient.SendMessage(update.Message.Chat, "Эта команда доступна только зарегистрированным пользователям.", cancellationToken: ct);
                    break;
                default:
                    await botClient.SendMessage(update.Message.Chat, "Ошибка обработки команды.", cancellationToken: ct);
                    break;
            }

            // Показ соответствующей клавиатуры
            if (isRegistered && command != "/create")
            {
                await botClient.SendMessage(
                    update.Message.Chat,
                    "Выберите команду:",
                    replyMarkup: _helper._keyboardAfterRegistration,
                    cancellationToken: ct);
            }
            else if (!isRegistered && command != "/start")
            {
                await botClient.SendMessage(
                    update.Message.Chat,
                    "Выберите команду:",
                    replyMarkup: _helper._keyboardBeforeRegistration,
                    cancellationToken: ct);
            }
        }

        private async Task OnCreateCommand(Update update, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null)
                return;

            var scenarioContext = new ScenarioContext(ScenarioType.CreateTrip, update.Message.From.Id);
            await ProcessScenario(scenarioContext, update, ct);
        }

        private async Task OnAllCommand(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null) return;

            var trips = await _tripService.GetAllTrips(ct);
            await ShowTripsList(update.Message.Chat.Id, trips, "Все поездки:", 0, ct);
        }

        private async Task OnMyTripsCommand(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null) return;

            var user = await _userService.GetUser(update.Message.From.Id, ct);
            if (user == null) return;

            var trips = await _tripService.GetMyTrips(user.UserId, ct);
            await ShowTripsList(update.Message.Chat.Id, trips, "Мои поездки:", 0, ct);
        }

        private async Task OnInfoCommand(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            string newlineSymbol = Environment.NewLine;
            if (update.Message is null)
                return;

            StringBuilder outputBuilder = new StringBuilder();
            outputBuilder.AppendLine($"{newlineSymbol}" +
                                $"*  Текущая версия программы 1.0.  Дата создания 01-12-2025{newlineSymbol}" +
                                $"   Реализован бот для поиска попутчиков {newlineSymbol}");

            await botClient.SendMessage(update.Message.Chat, outputBuilder.ToString(), cancellationToken: ct);
        }

        private async Task OnHelpCommand(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            string newlineSymbol = Environment.NewLine;
            if (update.Message is null || update.Message.From is null)
                return;

            StringBuilder outputBuilder = new StringBuilder();
            outputBuilder.Append(
                "Справка по программе 'Попутчики':" +
                $"{newlineSymbol}Команда /start: Регистрация нового пользователя в программе. После регистрации будут доступны основные команды." +
                $"{newlineSymbol}Команда /help: Отображает краткую справочную информацию о том, как пользоваться программой." +
                $"{newlineSymbol}Команда /info: Предоставляет информацию о версии программы и дате её создания."
            );

            var user = await _userService.GetUser(update.Message.From.Id, ct);
            if (user != null)
            {
                outputBuilder.AppendLine(
                    $"{newlineSymbol}Команда /cancel: Отменяет текущий сценарий." +
                    $"{newlineSymbol}Команда /create: Создать новую поездку. Бот проведет вас через процесс создания поездки." +
                    $"{newlineSymbol}Команда /all: Просмотреть все доступные поездки пользователей." +
                    $"{newlineSymbol}Команда /mytrips: Просмотреть все свои поездки (где вы создатель или попутчик)."
                );
            }

            await botClient.SendMessage(update.Message.Chat, outputBuilder.ToString(), cancellationToken: ct);
        }

        private async Task OnStartCommand(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            if (update.Message is null || update.Message.From is null)
                return;

            var existingUser = await _userService.GetUser(update.Message.From.Id, ct);

            if (existingUser != null)
            {
                await botClient.SetMyCommands(CommandsAfterRegistration, cancellationToken: ct);
                await botClient.SendMessage(
                    update.Message.Chat,
                    $"Привет, {update.Message.From.Username}. Вы уже зарегистрированы.",
                    replyMarkup: _helper._keyboardAfterRegistration,
                    cancellationToken: ct);
            }
            else if (update.Message.From.Username != null)
            {
                await _userService.RegisterUser(update.Message.From.Id, update.Message.From.Username, ct);
                await botClient.SetMyCommands(CommandsAfterRegistration, cancellationToken: ct);
                await botClient.SendMessage(
                    update.Message.Chat,
                    $"Привет, {update.Message.From.Username}. Регистрация завершена! Теперь вы можете создавать поездки и присоединяться к чужим.",
                    replyMarkup: _helper._keyboardAfterRegistration,
                    cancellationToken: ct);
            }
        }

        public async Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken cancellationToken)
        {
            await Console.Out.WriteLineAsync($"Ошибка произошла: {exception.Message}, источник: {source}");
        }
    }
}