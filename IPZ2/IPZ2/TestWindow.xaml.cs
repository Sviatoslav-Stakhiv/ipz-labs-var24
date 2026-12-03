using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace IPZ2
{
    public partial class TestWindow : Window
    {
        private readonly string _courseName;
        private readonly string _studentLogin;
        private List<QuestionItem> _questions = new List<QuestionItem>();
        private int _currentIndex = 0;
        private int _correctCount = 0;

        public TestWindow(string courseName, string studentLogin = "stakhiv")
        {
            InitializeComponent();
            _courseName = courseName;
            _studentLogin = studentLogin;
            _ = LoadQuestionsAsync();
        }

        private async Task LoadQuestionsAsync()
        {
            var dtos = await TcpClientService.GetQuestionsAsync(_courseName);
            if (dtos != null && dtos.Count > 0)
            {
                _questions = dtos.Select(dto =>
                {
                    Enum.TryParse<QuestionType>(dto.Type, out var qType);
                    var options = string.IsNullOrWhiteSpace(dto.OptionsCsv)
                        ? new List<string>()
                        : dto.OptionsCsv.Split(new[] { '|', ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();

                    return new QuestionItem
                    {
                        Text = dto.Text,
                        Type = qType,
                        Options = options,
                        CorrectAnswer = dto.CorrectAnswer
                    };
                }).ToList();
            }
            else
            {
                _questions = TestStorage.GetQuestionsForCourse(_courseName);
            }

            if (_questions.Count == 0)
            {
                MessageBox.Show("Для обраного курсу ще немає питань.", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
                return;
            }

            ShowCurrentQuestion();
        }

        private void ShowCurrentQuestion()
        {
            QuestionItem q = _questions[_currentIndex];
            txtHeader.Text = $"Тест: {_courseName} (Питання {_currentIndex + 1} з {_questions.Count})";
            txtQuestion.Text = q.Text;

            panelSingle.Visibility = Visibility.Collapsed;
            panelMultiple.Visibility = Visibility.Collapsed;
            panelText.Visibility = Visibility.Collapsed;

            if (q.Type == QuestionType.SingleChoice)
            {
                panelSingle.Visibility = Visibility.Visible;
                rb1.IsChecked = rb2.IsChecked = rb3.IsChecked = false;
                rb1.Content = q.Options.Count > 0 ? q.Options[0] : "";
                rb2.Content = q.Options.Count > 1 ? q.Options[1] : "";
                rb3.Content = q.Options.Count > 2 ? q.Options[2] : "";
            }
            else if (q.Type == QuestionType.MultipleChoice)
            {
                panelMultiple.Visibility = Visibility.Visible;
                cb1.IsChecked = cb2.IsChecked = cb3.IsChecked = false;
                cb1.Content = q.Options.Count > 0 ? q.Options[0] : "";
                cb2.Content = q.Options.Count > 1 ? q.Options[1] : "";
                cb3.Content = q.Options.Count > 2 ? q.Options[2] : "";
            }
            else
            {
                panelText.Visibility = Visibility.Visible;
                txtUserAnswer.Clear();
            }

            btnNext.Content = (_currentIndex == _questions.Count - 1) ? "Завершити тест" : "Наступне питання";
        }

        private async void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                QuestionItem q = _questions[_currentIndex];
                bool isCorrect = false;

                if (q.Type == QuestionType.SingleChoice)
                {
                    if (rb1.IsChecked != true && rb2.IsChecked != true && rb3.IsChecked != true)
                        throw new Exception("Оберіть один варіант відповіді!");

                    string selected = rb1.IsChecked == true ? "1" : (rb2.IsChecked == true ? "2" : "3");
                    isCorrect = selected == q.CorrectAnswer.Trim();
                }
                else if (q.Type == QuestionType.MultipleChoice)
                {
                    var selected = new List<string>();
                    if (cb1.IsChecked == true) selected.Add("1");
                    if (cb2.IsChecked == true) selected.Add("2");
                    if (cb3.IsChecked == true) selected.Add("3");

                    if (selected.Count == 0)
                        throw new Exception("Оберіть хоча б один варіант відповіді!");

                    var expected = q.CorrectAnswer.Split(',').Select(s => s.Trim()).OrderBy(s => s);
                    isCorrect = selected.SequenceEqual(expected);
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(txtUserAnswer.Text))
                        throw new Exception("Введіть текстову відповідь!");

                    isCorrect = string.Equals(txtUserAnswer.Text.Trim(), q.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
                }

                if (isCorrect)
                {
                    _correctCount++;
                }

                _currentIndex++;
                if (_currentIndex < _questions.Count)
                {
                    ShowCurrentQuestion();
                }
                else
                {
                    int finalScore = (int)Math.Round((double)_correctCount / _questions.Count * 100);
                    bool saved = await TcpClientService.SaveResultAsync(_studentLogin, _courseName, finalScore);

                    string dbStatus = saved
                        ? "Результат успішно збережено в БД сервера."
                        : "Увага: не вдалося зберегти результат на сервер (перевірте підключення до IPZ3_Server).";

                    MessageBox.Show(
                        $"Тестування завершено!\nПравильних відповідей: {_correctCount} з {_questions.Count}\nВаш підсумковий бал: {finalScore} зі 100.\n\n{dbStatus}",
                        "Результат тесту", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}