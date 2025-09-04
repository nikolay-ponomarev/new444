using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace BotACOPtg
{
    public class TelegramBotService : IMessengerService
    {
        private readonly ITelegramBotClient _botClient;
        private readonly CancellationTokenSource _cts;
        private readonly IDatabaseService _databaseService;

        public TelegramBotService(string token, IDatabaseService databaseService)
        {
            _botClient = new TelegramBotClient(token);
            _cts = new CancellationTokenSource();
            _databaseService = databaseService;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>()
            };

            _botClient.StartReceiving(
                updateHandler: HandleUpdateAsync,
                errorHandler: HandlePollingErrorAsync,
                receiverOptions: receiverOptions,
                cancellationToken: cancellationToken
            );

            var me = await _botClient.GetMe();
            Console.WriteLine($"Бот @{me.Username} запущен!");
        }

        public async Task SendMessage(long chatId, string message, CancellationToken cancellationToken)
        {
            await _botClient.SendMessage(chatId, message, cancellationToken: cancellationToken);
        }

        public async Task SendDocument(long chatId, string filePath, string caption, CancellationToken cancellationToken)
        {
            await using var stream = System.IO.File.OpenRead(filePath);
            await _botClient.SendDocument(
                chatId: chatId,
                document: InputFile.FromStream(stream, Path.GetFileName(filePath)),
                caption: caption,
                cancellationToken: cancellationToken);
        }

        public void Stop()
        {
            _cts.Cancel();
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            if (update.Message is not { } message)
                return;
            if (message.Text is not { } messageText)
                return;

            var chatId = message.Chat.Id;
            Console.WriteLine($"Получено сообщение: '{messageText}' в чате {chatId}.");

            // Обработка команд
            switch (messageText.Split(' ')[0])
            {
                case "/start":
                    await SendWelcomeMessage(chatId, cancellationToken);
                    break;
                case "/executerequest":
                    await HandleExecuteRequest(chatId, messageText, cancellationToken);
                    break;
                case "/showrequests":
                    await HandleShowRequests(chatId, cancellationToken);
                    break;
                default:
                    await SendMessage(
                        chatId: chatId,
                        message: "Неизвестная команда. Используйте /start для просмотра доступных команд.",
                        cancellationToken: cancellationToken);
                    break;
            }
        }

        private async Task SendWelcomeMessage(long chatId, CancellationToken cancellationToken)
        {
            var welcomeText = @"Добро пожаловать! Доступные команды:
/executerequest [номер] - выполнить SQL-запрос
/showrequests - показать список доступных запросов";

            await SendMessage(chatId, welcomeText, cancellationToken);
        }

        private async Task HandleExecuteRequest(long chatId, string messageText, CancellationToken cancellationToken)
        {
            try
            {
                var parts = messageText.Split(' ');
                if (parts.Length < 2 || !int.TryParse(parts[1], out int requestNumber))
                {
                    await SendMessage(
                        chatId: chatId,
                        message: "Укажите номер запроса. Например: /executerequest 1",
                        cancellationToken: cancellationToken);
                    return;
                }

                // Получаем результат выполнения запроса
                var result = await _databaseService.ExecuteSqlQuery(requestNumber);

                if (result.Success)
                {
                    // Отправляем файл с результатами
                    await SendDocument(
                        chatId: chatId,
                        filePath: result.FilePath,
                        caption: $"Результат выполнения запроса #{requestNumber}",
                        cancellationToken: cancellationToken);

                    // Удаляем временный файл после отправки
                    File.Delete(result.FilePath);
                }
                else
                {
                    await SendMessage(
                        chatId: chatId,
                        message: $"Ошибка: {result.ErrorMessage}",
                        cancellationToken: cancellationToken);
                }
            }
            catch (Exception ex)
            {
                await SendMessage(
                    chatId: chatId,
                    message: $"Произошла ошибка: {ex.Message}",
                    cancellationToken: cancellationToken);
            }
        }

        private async Task HandleShowRequests(long chatId, CancellationToken cancellationToken)
        {
            try
            {
                var requests = CommandHandler.GetRequestsList();
                if (requests.Count == 0)
                {
                    await SendMessage(
                        chatId: chatId,
                        message: "Нет доступных запросов. Сначала добавьте SQL-файлы.",
                        cancellationToken: cancellationToken);
                    return;
                }

                var message = "Доступные запросы:\n";
                for (int i = 0; i < requests.Count; i++)
                {
                    message += $"{i + 1}. {requests[i]}\n";
                }

                await SendMessage(chatId, message, cancellationToken);
            }
            catch (Exception ex)
            {
                await SendMessage(
                    chatId: chatId,
                    message: $"Ошибка при получении списка запросов: {ex.Message}",
                    cancellationToken: cancellationToken);
            }
        }

        private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            var errorMessage = exception switch
            {
                ApiRequestException apiRequestException => $"Ошибка Telegram API: {apiRequestException.ErrorCode} - {apiRequestException.Message}",
                _ => exception.ToString()
            };

            Console.WriteLine(errorMessage);
            return Task.CompletedTask;
        }
    }
}