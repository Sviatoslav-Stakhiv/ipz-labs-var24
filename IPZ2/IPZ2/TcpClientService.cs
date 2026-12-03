using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace IPZ2
{
    public class CourseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Teacher { get; set; } = string.Empty;
        public int Credits { get; set; }
    }

    public class QuestionDto
    {
        public int Id { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string OptionsCsv { get; set; } = string.Empty;
        public string CorrectAnswer { get; set; } = string.Empty;
    }

    public static class TcpClientService
    {
        private const string Host = "127.0.0.1";
        private const int Port = 5000;

        public static async Task<string?> SendCommandAsync(string command)
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(Host, Port);

                using NetworkStream stream = client.GetStream();
                using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
                using var reader = new StreamReader(stream, Encoding.UTF8);

                await writer.WriteLineAsync(command);
                return await reader.ReadLineAsync();
            }
            catch
            {
                return null;
            }
        }

        public static async Task<List<CourseDto>?> GetCoursesAsync()
        {
            string? response = await SendCommandAsync("GET_COURSES");
            if (string.IsNullOrWhiteSpace(response) || !response.StartsWith("OK|"))
                return null;

            string json = response.Substring(3);
            return JsonSerializer.Deserialize<List<CourseDto>>(json);
        }

        public static async Task<List<QuestionDto>?> GetQuestionsAsync(string courseTitle)
        {
            string? response = await SendCommandAsync($"GET_QUESTIONS|{courseTitle}");
            if (string.IsNullOrWhiteSpace(response) || !response.StartsWith("OK|"))
                return null;

            string json = response.Substring(3);
            return JsonSerializer.Deserialize<List<QuestionDto>>(json);
        }

        public static async Task<bool> AddQuestionAsync(string courseTitle, string text, string type, string optionsCsv, string correctAnswer)
        {
            string cmd = $"ADD_QUESTION|{courseTitle}|{text}|{type}|{optionsCsv}|{correctAnswer}";
            string? response = await SendCommandAsync(cmd);
            return !string.IsNullOrWhiteSpace(response) && response.StartsWith("OK|");
        }

        public static async Task<bool> SaveResultAsync(string studentLogin, string courseTitle, int score)
        {
            string cmd = $"SAVE_RESULT|{studentLogin}|{courseTitle}|{score}";
            string? response = await SendCommandAsync(cmd);
            return !string.IsNullOrWhiteSpace(response) && response.StartsWith("OK|");
        }
    }
}