using System;
using System.Collections.Generic;
using System.IO;

namespace BotACOPtg
{
    internal static class CommandHandler
    {
        private static List<string> _requests = new List<string>();
        private static string _folderPath = @"C:\RequestsTGbot\requests";
        private static string _connectionString = "Your_Connection_String_Here";

        public static List<string> GetRequestsList() => _requests;
        public static string GetFolderPath() => _folderPath;

        public static void HandleAddRequest()
        {
            Console.WriteLine("Введите путь к папке (или нажмите Enter для папки по умолчанию):");
            string inputPath = Console.ReadLine()?.Trim();
            string targetPath = string.IsNullOrWhiteSpace(inputPath) ? _folderPath : inputPath;

            try
            {
                if (!Directory.Exists(targetPath))
                {
                    Console.WriteLine($"Папка '{targetPath}' не существует!");
                    return;
                }

                string[] files = Directory.GetFiles(targetPath, "*.sql");

                if (files.Length == 0)
                {
                    Console.WriteLine($"В папке '{targetPath}' нет файлов!");
                    return;
                }

                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    if (!_requests.Contains(fileName))
                    {
                        _requests.Add(fileName);
                        Console.WriteLine($"Добавлен: {fileName}");
                    }
                }

                Console.WriteLine($"\nВсего файлов в списке: {_requests.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        internal static void HandleShowRequests()
        {
            if (_requests is null or { Count: 0 })
            {
                Console.WriteLine($"Нет запросов для отображения");
                return;
            }

            for (int i = 0; i < _requests.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {_requests[i]}");
            }
        }

        internal static void HandleExecuteRequest()
        {
            if (_requests.Count == 0)
            {
                Console.WriteLine("Список запросов пуст. Сначала добавьте файлы.");
                return;
            }

            HandleShowRequests();

            Console.WriteLine("\nВведите номер файла для выполнения (или 0 для отмены):");
            if (int.TryParse(Console.ReadLine(), out int fileNumber) && fileNumber > 0 && fileNumber <= _requests.Count)
            {
                string fileName = _requests[fileNumber - 1];
                string filePath = Path.Combine(_folderPath, fileName);

                try
                {
                    // Создаем сервис для работы с БД
                    var databaseService = new DatabaseService(_connectionString);

                    // Выполняем запрос по номеру
                    var result = databaseService.ExecuteSqlQuery(fileNumber).Result;

                    if (result.Success)
                    {
                        Console.WriteLine($"Результат сохранен в файл: {result.FilePath}");
                    }
                    else
                    {
                        Console.WriteLine($"Ошибка: {result.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при выполнении запроса: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("Неверный номер файла");
            }
        }

        internal static void HandleDeleteRequest()
        {
            if (_requests.Count == 0)
            {
                Console.WriteLine("Список запросов пуст");
                return;
            }

            HandleShowRequests();

            Console.WriteLine("Введите номер файла для удаления из списка:");
            if (int.TryParse(Console.ReadLine(), out int fileNumber) && fileNumber > 0 && fileNumber <= _requests.Count)
            {
                string removedFile = _requests[fileNumber - 1];
                string sourcePath = Path.Combine(_folderPath, removedFile);
                string backupFolder = Path.Combine(_folderPath, "DeletedRequests");
                string targetPath = Path.Combine(backupFolder, removedFile);

                Console.WriteLine($"Вы уверены, что хотите удалить файл '{removedFile}'? (y/n)");
                if (Console.ReadLine().ToLower() != "y")
                {
                    Console.WriteLine("Удаление отменено");
                    return;
                }

                // Удаляем из списка в памяти
                _requests.RemoveAt(fileNumber - 1);
                Console.WriteLine($"Файл '{removedFile}' удален из списка");

                // Пытаемся перенести файл в папку-корзину (бэкап)
                try
                {
                    // Создаем папку для удаленных файлов, если ее нет
                    if (!Directory.Exists(backupFolder))
                    {
                        Directory.CreateDirectory(backupFolder);
                        Console.WriteLine($"Создана папка для удаленных запросов: {backupFolder}");
                    }

                    if (File.Exists(sourcePath))
                    {
                        // Если файл уже существует в папке назначения - добавляем timestamp
                        if (File.Exists(targetPath))
                        {
                            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                            string fileNameWithoutExt = Path.GetFileNameWithoutExtension(removedFile);
                            string fileExt = Path.GetExtension(removedFile);
                            string uniqueFileName = $"{fileNameWithoutExt}_{timestamp}{fileExt}";
                            targetPath = Path.Combine(backupFolder, uniqueFileName);
                        }

                        File.Move(sourcePath, targetPath);
                        Console.WriteLine($"Файл '{removedFile}' перемещен в папку DeletedRequests");
                        Console.WriteLine($"Путь: {targetPath}");
                    }
                    else
                    {
                        Console.WriteLine($"Файл '{removedFile}' не найден на диске");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при перемещении файла: {ex.Message}");
                }
            }
        }

        public static void SetConnectionString(string connectionString)
        {
            _connectionString = connectionString;
        }

        public static void SetFolderPath(string path)
        {
            if (!Directory.Exists(path))
            {
                Console.WriteLine($"Папка '{path}' не существует!");
                return;
            }
            _folderPath = path;
        }
    }
}