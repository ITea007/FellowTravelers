using FellowTravelers.Application.Scenarios;
using FellowTravelers.Application.Scenarios.Interfaces;
using FellowTravelers.Application.Scenarios.TripScenarios;
using FellowTravelers.Infrastructure.BackgroundTasks;
using FellowTravelers.Infrastructure.DataAccess.DataContext;
using FellowTravelers.Infrastructure.DataAccess.Repositories;
using FellowTravelers.Infrastructure.Services;
using FellowTravelers.Presentation.TelegramBot;
using FellowTravelers.Presentation.TelegramBot.Helpers;
using System.Text;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace FellowTravelers
{
    internal class Program
    {
        /// <summary>
        /// Точка запуска программы. Создаём клиента, сервисы, начинаем получать и обрабатывать сообщения.
        /// </summary>
        public static async Task Main()
        {
            Console.InputEncoding = Encoding.GetEncoding("UTF-8");

            // Get token from environment variable
            string? token = Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN", EnvironmentVariableTarget.User);
            if (string.IsNullOrEmpty(token))
            {
                await Console.Out.WriteLineAsync("Bot token not found. Please set the TELEGRAM_BOT_TOKEN environment variable.");
                return;
            }

            // Get connection string from environment variable
            string? connectionString = Environment.GetEnvironmentVariable("TODO_DB_CONNECTION_STRING", EnvironmentVariableTarget.User);
            if (string.IsNullOrEmpty(connectionString))
            {
                await Console.Out.WriteLineAsync("Database connection string not found. Please set the TODO_DB_CONNECTION_STRING environment variable.");
                return;
            }

            var receiverOptions = new ReceiverOptions { AllowedUpdates = Array.Empty<UpdateType>() };
            var cts = new CancellationTokenSource();
            var ct = cts.Token;
            var botClient = new TelegramBotClient(token);

            // Create data context factory
            var dataContextFactory = new DataContextFactory(connectionString);

            // Create repositories with SQL implementation
            var userRepository = new SqlUserRepository(dataContextFactory);
            var tripRepository = new SqlTripRepository(dataContextFactory);

            // Create services
            var userService = new UserService(userRepository);
            var tripService = new TripService(tripRepository);
            var notificationService = new NotificationService(dataContextFactory);

            var scenarioContextRepository = new InMemoryScenarioContextRepository();
            var helper = new Helper();

            // Create scenarios
            var scenarios = new List<IScenario>
            {
                new CreateTripScenario(userService, tripService, helper),
                new StartTripScenario(userService, tripService, helper),
                new FinishTripScenario(userService, tripService, helper),
                new JoinTripScenario(userService, tripService, helper),
                new LeaveTripScenario(userService, tripService, helper)
            };

            // Создание и настройка фоновых задач
            var backgroundTaskRunner = new BackgroundTaskRunner();

            // Добавляем задачу сброса сценариев по таймауту (1 час)
            var resetScenarioTask = new ResetScenarioBackgroundTask(
                TimeSpan.FromHours(1),
                scenarioContextRepository,
                botClient,
                helper);

            var todayBackgroundTask = new TodayBackgroundTask(notificationService, userRepository, tripRepository);
            var notificationBackgroundTask = new NotificationBackgroundTask(notificationService, botClient);

            backgroundTaskRunner.AddTask(resetScenarioTask);
            backgroundTaskRunner.AddTask(todayBackgroundTask);
            backgroundTaskRunner.AddTask(notificationBackgroundTask);

            // Запускаем фоновые задачи
            backgroundTaskRunner.StartTasks(ct);

            var handler = new UpdateHandler(botClient, userService, tripService, scenarios, scenarioContextRepository, helper);

            try
            {
                handler.OnHandleEventStarted += (message, telegramId) => {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Началась обработка сообщения '{message}' от '{telegramId}'");
                };
                handler.OnHandleEventCompleted += (message, telegramId) => {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Закончилась обработка сообщения '{message}' от '{telegramId}'");
                };

                botClient.StartReceiving(handler, receiverOptions, cancellationToken: ct);
                var me = await botClient.GetMe();

                await Console.Out.WriteLineAsync($"Бот запущен: @{me.Username}");
                await Console.Out.WriteLineAsync("Бот готов к работе!");

                // Продолжаем ждать нажатие клавиши A для завершения программы
                var waitForAKeyTask = WaitForAKeyAsync(ct, me);
                await Task.WhenAll(waitForAKeyTask);

                if (waitForAKeyTask.IsCompletedSuccessfully)
                {
                    // Останавливаем фоновые задачи перед выходом
                    await backgroundTaskRunner.StopTasks(CancellationToken.None);
                    cts.Cancel();
                    Environment.Exit(0);
                }
            }
            catch (Exception Ex)
            {
                await Console.Out.WriteLineAsync("Произошла непредвиденная ошибка:");
                await Console.Out.WriteLineAsync($"Тип исключения: {Ex.GetType()}");
                await Console.Out.WriteLineAsync($"Исключение: {Ex.Message}");
                await Console.Out.WriteLineAsync($"Трассировка стека: {Ex.StackTrace}");
                await Console.Out.WriteLineAsync($"Внутреннее исключение: {Ex.InnerException}");
            }
            finally
            {
                handler.OnHandleEventStarted -= (message, telegramId) => {
                    Console.WriteLine($"Началась обработка сообщения '{message}' от '{telegramId}'");
                };
                handler.OnHandleEventCompleted -= (message, telegramId) => {
                    Console.WriteLine($"Закончилась обработка сообщения '{message}' от '{telegramId}'");
                };

                // Останавливаем фоновые задачи в finally блоке
                await backgroundTaskRunner.StopTasks(CancellationToken.None);
                backgroundTaskRunner.Dispose();
            }
        }

        // Метод для асинхронного ожидания нажатия клавиши A
        static async Task WaitForAKeyAsync(CancellationToken ct, User? me)
        {
            await Console.Out.WriteLineAsync($"Нажмите клавишу A для выхода");
            while (!ct.IsCancellationRequested)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true);
                    if (key.Key == ConsoleKey.A)
                        return;
                    else
                    {
                        if (me != null)
                            await Console.Out.WriteLineAsync($"Telegram bot is alive - {me.Id} - {me.FirstName} - {me.Username}");
                        await Console.Out.WriteLineAsync($"Нажмите клавишу A для выхода");
                    }
                }
                await Task.Delay(500, ct);
            }
        }
    }
}