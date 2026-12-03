using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using System.IO;

namespace IPZ3_Server;

public record CourseDto(int Id, string Title, string Teacher, int Credits);
public record QuestionDto(int Id, string CourseTitle, string Text, string Type, string OptionsCsv, string CorrectAnswer);

internal class Program
{
    private const int Port = 5000;
    private const string DbConnectionString = "Data Source=lms_var24.db";

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== ІПЗ | ЛР №3: TCP-сервер системи дистанційного навчання (Варіант 24) ===");

        InitializeDatabase();

        var listener = new TcpListener(IPAddress.Any, Port);
        listener.Start();
        Console.WriteLine($"[TCP] Сервер запущено на порту {Port}. Очікування підключень...");

        while (true)
        {
            TcpClient client = await listener.AcceptTcpClientAsync();
            _ = Task.Run(() => HandleClientAsync(client));
        }
    }

    private static void InitializeDatabase()
    {
        using var connection = new SqliteConnection(DbConnectionString);
        connection.Open();

        string createSql = """
            CREATE TABLE IF NOT EXISTS Courses (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL UNIQUE,
                Teacher TEXT NOT NULL,
                Credits INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Questions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CourseTitle TEXT NOT NULL,
                Text TEXT NOT NULL,
                Type TEXT NOT NULL,
                OptionsCsv TEXT NOT NULL,
                CorrectAnswer TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS TestResults (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                StudentLogin TEXT NOT NULL,
                CourseTitle TEXT NOT NULL,
                Score INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            """;

        using (var cmd = new SqliteCommand(createSql, connection))
        {
            cmd.ExecuteNonQuery();
        }

        using var countCmd = new SqliteCommand("SELECT COUNT(*) FROM Courses;", connection);
        long courseCount = (long)(countCmd.ExecuteScalar() ?? 0L);

        if (courseCount == 0)
        {
            string seedSql = """
                INSERT INTO Courses (Title, Teacher, Credits) VALUES
                    ('Програмування C#', 'Іванов І.І.', 4),
                    ('Бази даних', 'Петров П.П.', 5),
                    ('Комп''ютерні мережі', 'Сидоров С.С.', 3);

                INSERT INTO Questions (CourseTitle, Text, Type, OptionsCsv, CorrectAnswer) VALUES
                    ('Програмування C#', 'Який модифікатор доступу приховує поля класу для інкапсуляції?', 'SingleChoice', 'private|public|static', '1'),
                    ('Програмування C#', 'Оберіть елементи списку у WPF:', 'MultipleChoice', 'ListView|Button|ListBox', '1,3'),
                    ('Програмування C#', 'Ключове слово для перехоплення винятку у C#:', 'TextAnswer', '', 'catch'),
                    ('Бази даних', 'Яка команда SQL використовується для вибірки даних?', 'SingleChoice', 'SELECT|INSERT|DROP', '1'),
                    ('Комп''ютерні мережі', 'Який протокол гарантує надійну доставку пакетів?', 'SingleChoice', 'TCP|IP|UDP', '1');
                """;

            using var seedCmd = new SqliteCommand(seedSql, connection);
            seedCmd.ExecuteNonQuery();
        }

        Console.WriteLine("[DB] Базу даних 'lms_var24.db' ініціалізовано.");
    }

    private static async Task HandleClientAsync(TcpClient client)
    {
        using var tcpClient = client;
        var remoteEndPoint = tcpClient.Client.RemoteEndPoint?.ToString() ?? "unknown";
        Console.WriteLine($"[TCP] Підключився клієнт: {remoteEndPoint}");

        try
        {
            using NetworkStream stream = tcpClient.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            string? requestLine = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(requestLine))
            {
                await writer.WriteLineAsync("ERROR|Порожній запит");
                return;
            }

            Console.WriteLine($"[REQ] Отримано: {requestLine}");
            string response = ProcessCommand(requestLine);
            await writer.WriteLineAsync(response);
            Console.WriteLine($"[RES] Відправлено відповідь ({response.Length} симв.)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERR] Помилка обробки клієнта {remoteEndPoint}: {ex.Message}");
        }
    }

    private static string ProcessCommand(string rawCommand)
    {
        string[] parts = rawCommand.Split('|');
        string command = parts[0].Trim().ToUpperInvariant();

        switch (command)
        {
            case "GET_COURSES":
                {
                    var courses = GetCoursesFromDb();
                    return "OK|" + JsonSerializer.Serialize(courses);
                }
            case "GET_QUESTIONS":
                {
                    string courseTitle = parts.Length > 1 ? parts[1].Trim() : string.Empty;
                    if (string.IsNullOrWhiteSpace(courseTitle))
                    {
                        return "ERROR|Не вказано назву курсу для отримання питань";
                    }

                    var questions = GetQuestionsFromDb(courseTitle);
                    return "OK|" + JsonSerializer.Serialize(questions);
                }

            case "ADD_QUESTION":
                {
                    if (parts.Length < 6)
                        return "ERROR|Недостатньо параметрів для ADD_QUESTION";

                    string courseTitle = parts[1].Trim();
                    string text = parts[2].Trim();
                    string type = parts[3].Trim();
                    string optionsCsv = parts[4].Trim();
                    string correctAnswer = parts[5].Trim();

                    InsertQuestionToDb(courseTitle, text, type, optionsCsv, correctAnswer);
                    return $"OK|Питання додано до БД для курсу '{courseTitle}'";
                }

            case "SAVE_RESULT":
                {
                    if (parts.Length < 4 || !int.TryParse(parts[3], out int score))
                        return "ERROR|Некоректні параметри для SAVE_RESULT";

                    string studentLogin = parts[1].Trim();
                    string courseTitle = parts[2].Trim();
                    SaveResultToDb(studentLogin, courseTitle, score);
                    return $"OK|Результат ({score} балів) збережено у БД";
                }

            default:
                return $"ERROR|Невідома команда: {command}";
        }
    }

    private static List<CourseDto> GetCoursesFromDb()
    {
        var list = new List<CourseDto>();
        using var connection = new SqliteConnection(DbConnectionString);
        connection.Open();

        using var cmd = new SqliteCommand("SELECT Id, Title, Teacher, Credits FROM Courses ORDER BY Id;", connection);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new CourseDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3)
            ));
        }
        return list;
    }

    private static List<QuestionDto> GetQuestionsFromDb(string courseTitle)
    {
        var list = new List<QuestionDto>();
        using var connection = new SqliteConnection(DbConnectionString);
        connection.Open();

        using var cmd = new SqliteCommand(
            "SELECT Id, CourseTitle, Text, Type, OptionsCsv, CorrectAnswer FROM Questions WHERE CourseTitle = @course ORDER BY Id;",
            connection);
        cmd.Parameters.AddWithValue("@course", courseTitle);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new QuestionDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5)
            ));
        }
        return list;
    }

    private static void InsertQuestionToDb(string courseTitle, string text, string type, string optionsCsv, string correctAnswer)
    {
        using var connection = new SqliteConnection(DbConnectionString);
        connection.Open();

        using var cmd = new SqliteCommand("""
            INSERT INTO Questions (CourseTitle, Text, Type, OptionsCsv, CorrectAnswer)
            VALUES (@course, @text, @type, @opts, @ans);
            """, connection);

        cmd.Parameters.AddWithValue("@course", courseTitle);
        cmd.Parameters.AddWithValue("@text", text);
        cmd.Parameters.AddWithValue("@type", type);
        cmd.Parameters.AddWithValue("@opts", optionsCsv);
        cmd.Parameters.AddWithValue("@ans", correctAnswer);
        cmd.ExecuteNonQuery();
    }

    private static void SaveResultToDb(string studentLogin, string courseTitle, int score)
    {
        using var connection = new SqliteConnection(DbConnectionString);
        connection.Open();

        using var cmd = new SqliteCommand("""
            INSERT INTO TestResults (StudentLogin, CourseTitle, Score, CreatedAt)
            VALUES (@login, @course, @score, @dt);
            """, connection);

        cmd.Parameters.AddWithValue("@login", studentLogin);
        cmd.Parameters.AddWithValue("@course", courseTitle);
        cmd.Parameters.AddWithValue("@score", score);
        cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.ExecuteNonQuery();
    }
}