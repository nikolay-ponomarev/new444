using System;
using System.Threading;
using System.Threading.Tasks;

namespace BotACOPtg
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Запуск Telegram бота...");

            // Настройка параметров
            Console.WriteLine("Введите токен бота:");
            string botToken = Console.ReadLine();

            Console.WriteLine("Введите строку подключения к PostgreeSQL:");
            Console.WriteLine("Формат: Host=;Port=;Database=;Username=;Password=;");
            string connectionString = Console.ReadLine();

            Console.WriteLine("Введите путь к папке с SQL-запросами:");
            string folderPath = Console.ReadLine();

            CommandHandler.SetConnectionString(connectionString);
            CommandHandler.SetFolderPath(folderPath);

            // Загрузка запросов
            CommandHandler.HandleAddRequest();

            // Создаем сервисы через интерфейсы
            IDatabaseService databaseService = new DatabaseService(connectionString);
            IMessengerService messengerService = new TelegramBotService(botToken, databaseService);

            // Запуск бота
            var cts = new CancellationTokenSource();
            await messengerService.StartAsync(cts.Token);

            Console.WriteLine("Нажмите Enter для остановки бота...");
            Console.ReadLine();

            messengerService.Stop();
            cts.Cancel();
        }
    }
}