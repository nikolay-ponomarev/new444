using System;
using System.Data;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Npgsql; // Используем Npgsql для взаимодействия с PostgreSQL

namespace BotACOPtg
{
    public class DatabaseService : IDatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<QueryResult> ExecuteSqlQuery(int requestNumber)
        {
            var requests = CommandHandler.GetRequestsList();
            if (requestNumber < 1 || requestNumber > requests.Count)
            {
                return new QueryResult
                {
                    Success = false,
                    ErrorMessage = $"Неверный номер запроса. Доступно запросов: {requests.Count}"
                };
            }

            string fileName = requests[requestNumber - 1];
            string filePath = Path.Combine(CommandHandler.GetFolderPath(), fileName);

            try
            {
                // Читаем SQL-запрос из файла
                string sqlQuery = File.ReadAllText(filePath);
                Console.WriteLine($"Выполняется запрос из файла: {fileName}");

                // Выполняем запрос в PostgreSQL и сохраняем результат в файл
                string resultFilePath = await ExecuteQueryAndSaveToFile(sqlQuery, fileName);

                return new QueryResult
                {
                    Success = true,
                    FilePath = resultFilePath
                };
            }
            catch (Exception ex)
            {
                return new QueryResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        private async Task<string> ExecuteQueryAndSaveToFile(string sqlQuery, string originalFileName)
        {
            string resultsDirectory = Path.Combine(CommandHandler.GetFolderPath(), "Results");
            Directory.CreateDirectory(resultsDirectory);

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"{Path.GetFileNameWithoutExtension(originalFileName)}_{timestamp}.csv";
            string filePath = Path.Combine(resultsDirectory, fileName);

            using (var connection = new NpgsqlConnection(_connectionString)) // Используем NpgsqlConnection
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(sqlQuery, connection)) // Используем NpgsqlCommand
                {
                    // Для SELECT запросов
                    if (sqlQuery.Trim().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            await WriteDataToCsv(reader, filePath); // Передаем NpgsqlDataReader
                        }
                    }
                    else // Для DML запросов (INSERT, UPDATE, DELETE)
                    {
                        int affectedRows = await command.ExecuteNonQueryAsync();
                        File.WriteAllText(filePath, $"Запрос выполнен успешно. Затронуто строк: {affectedRows}");
                    }
                }
            }

            return filePath;
        }

        private async Task WriteDataToCsv(NpgsqlDataReader reader, string filePath) // Используем NpgsqlDataReader
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                // Записываем заголовки столбцов
                var headers = new StringBuilder();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    if (i > 0) headers.Append(",");
                    headers.Append($"\"{reader.GetName(i)}\"");
                }
                await writer.WriteLineAsync(headers.ToString());

                // Записываем данные
                while (await reader.ReadAsync())
                {
                    var row = new StringBuilder();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        if (i > 0) row.Append(",");
                        var value = reader.GetValue(i);
                        row.Append(value != DBNull.Value ?
                            $"\"{value.ToString().Replace("\"", "\"\"")}\"" :
                            "NULL");
                    }
                    await writer.WriteLineAsync(row.ToString());
                }
            }
        }
    }

    public class QueryResult
    {
        public bool Success { get; set; }
        public string FilePath { get; set; }
        public string ErrorMessage { get; set; }
    }
}