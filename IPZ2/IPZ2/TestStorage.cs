using System.Collections.Generic;

namespace IPZ2
{
    public enum QuestionType
    {
        SingleChoice,   // Одна правильна відповідь (RadioButton)
        MultipleChoice, // Кілька правильних відповідей (CheckBox)
        TextAnswer      // Текстова відповідь (TextBox)
    }

    public class QuestionItem
    {
        public string Text { get; set; } = string.Empty;
        public QuestionType Type { get; set; }
        public List<string> Options { get; set; } = new List<string>();
        public string CorrectAnswer { get; set; } = string.Empty;
    }

    public static class TestStorage
    {
        // Словник: Назва курсу -> Список питань для цього курсу
        public static Dictionary<string, List<QuestionItem>> CourseQuestions { get; set; }
            = new Dictionary<string, List<QuestionItem>>
            {
                ["Програмування C#"] = new List<QuestionItem>
                {
                    new QuestionItem
                    {
                        Text = "1. Який модифікатор доступу приховує поля класу для інкапсуляції?",
                        Type = QuestionType.SingleChoice,
                        Options = new List<string> { "private", "public", "static" },
                        CorrectAnswer = "1"
                    },
                    new QuestionItem
                    {
                        Text = "2. Оберіть усі елементи, які використовуються у WPF для списків:",
                        Type = QuestionType.MultipleChoice,
                        Options = new List<string> { "ListView", "Button", "ListBox" },
                        CorrectAnswer = "1,3"
                    },
                    new QuestionItem
                    {
                        Text = "3. Впишіть ключове слово для перехоплення винятків у C#:",
                        Type = QuestionType.TextAnswer,
                        CorrectAnswer = "catch"
                    }
                },
                ["Бази даних"] = new List<QuestionItem>
                {
                    new QuestionItem
                    {
                        Text = "1. Яка команда SQL використовується для вибірки даних із таблиці?",
                        Type = QuestionType.SingleChoice,
                        Options = new List<string> { "SELECT", "INSERT", "DROP" },
                        CorrectAnswer = "1"
                    },
                    new QuestionItem
                    {
                        Text = "2. Оберіть команди мови DML для зміни даних:",
                        Type = QuestionType.MultipleChoice,
                        Options = new List<string> { "UPDATE", "CREATE", "DELETE" },
                        CorrectAnswer = "1,3"
                    },
                    new QuestionItem
                    {
                        Text = "3. Впишіть ключове слово SQL для фільтрації рядків за умовою:",
                        Type = QuestionType.TextAnswer,
                        CorrectAnswer = "WHERE"
                    }
                },
                ["Комп'ютерні мережі"] = new List<QuestionItem>
                {
                    new QuestionItem
                    {
                        Text = "1. Який протокол працює на транспортному рівні та гарантує доставку пакетів?",
                        Type = QuestionType.SingleChoice,
                        Options = new List<string> { "TCP", "IP", "ARP" },
                        CorrectAnswer = "1"
                    },
                    new QuestionItem
                    {
                        Text = "2. Оберіть протоколи прикладного рівня:",
                        Type = QuestionType.MultipleChoice,
                        Options = new List<string> { "HTTP", "ETHERNET", "FTP" },
                        CorrectAnswer = "1,3"
                    },
                    new QuestionItem
                    {
                        Text = "3. Впишіть стандартний порт протоколу HTTP (числом):",
                        Type = QuestionType.TextAnswer,
                        CorrectAnswer = "80"
                    }
                }
            };

        public static List<QuestionItem> GetQuestionsForCourse(string courseName)
        {
            if (CourseQuestions.TryGetValue(courseName, out var list) && list.Count > 0)
            {
                return list;
            }

            // Якщо курс новий і для нього ще немає питань — повертаємо базове питання
            return new List<QuestionItem>
            {
                new QuestionItem
                {
                    Text = $"1. Базове контрольні запитання з курсу «{courseName}»:",
                    Type = QuestionType.SingleChoice,
                    Options = new List<string> { "Варіант A (правильний)", "Варіант B", "Варіант C" },
                    CorrectAnswer = "1"
                }
            };
        }
    }
}