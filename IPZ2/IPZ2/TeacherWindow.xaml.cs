using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace IPZ2
{
    public partial class TeacherWindow : Window
    {
        public ObservableCollection<QuestionItem> CreatedQuestions { get; set; } = new ObservableCollection<QuestionItem>();
        private readonly List<QuestionItem> _newSessionQuestions = new List<QuestionItem>();

        public TeacherWindow()
        {
            InitializeComponent();
            DataContext = this;
            _ = LoadQuestionsForSelectedCourseAsync();
        }

        private string GetSelectedCourse()
        {
            return (cmbCourse?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Програмування C#";
        }

        private async Task LoadQuestionsForSelectedCourseAsync()
        {
            if (lvQuestions == null) return;

            CreatedQuestions.Clear();
            string course = GetSelectedCourse();
            var dtos = await TcpClientService.GetQuestionsAsync(course);

            if (dtos != null)
            {
                foreach (var dto in dtos)
                {
                    Enum.TryParse<QuestionType>(dto.Type, out var qType);
                    var options = string.IsNullOrWhiteSpace(dto.OptionsCsv)
                        ? new List<string>()
                        : dto.OptionsCsv.Split(new[] { '|', ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();

                    CreatedQuestions.Add(new QuestionItem
                    {
                        Text = dto.Text,
                        Type = qType,
                        Options = options,
                        CorrectAnswer = dto.CorrectAnswer
                    });
                }
            }
            else
            {
                foreach (var q in TestStorage.GetQuestionsForCourse(course))
                {
                    CreatedQuestions.Add(q);
                }
            }
        }

        private async void CmbCourse_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _newSessionQuestions.Clear();
            await LoadQuestionsForSelectedCourseAsync();
        }
        private void CmbQuestionType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (panelOptions == null || lblCorrectHint == null) return;

            if (cmbQuestionType.SelectedIndex == 0)
            {
                panelOptions.Visibility = Visibility.Visible;
                lblCorrectHint.Text = "Номер правильної відповіді (1, 2 або 3):";
            }
            else if (cmbQuestionType.SelectedIndex == 1)
            {
                panelOptions.Visibility = Visibility.Visible;
                lblCorrectHint.Text = "Номери правильних відповідей через кому (наприклад, 1,3):";
            }
            else
            {
                panelOptions.Visibility = Visibility.Collapsed;
                lblCorrectHint.Text = "Правильна текстова відповідь:";
            }
        }

        private void BtnAddQuestion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtQuestion.Text) || string.IsNullOrWhiteSpace(txtCorrectAnswer.Text))
                {
                    throw new Exception("Заповніть текст питання та правильну відповідь!");
                }

                QuestionType type = (QuestionType)cmbQuestionType.SelectedIndex;
                int nextNumber = CreatedQuestions.Count + 1;

                var item = new QuestionItem
                {
                    Text = $"{nextNumber}. {txtQuestion.Text.Trim()}",
                    Type = type,
                    CorrectAnswer = txtCorrectAnswer.Text.Trim()
                };

                if (type != QuestionType.TextAnswer)
                {
                    if (string.IsNullOrWhiteSpace(txtOpt1.Text) || string.IsNullOrWhiteSpace(txtOpt2.Text) || string.IsNullOrWhiteSpace(txtOpt3.Text))
                    {
                        throw new Exception("Заповніть усі три варіанти відповіді!");
                    }
                    item.Options = new List<string> { txtOpt1.Text.Trim(), txtOpt2.Text.Trim(), txtOpt3.Text.Trim() };
                }

                _newSessionQuestions.Add(item);
                CreatedQuestions.Add(item);

                txtQuestion.Clear();
                txtOpt1.Clear();
                txtOpt2.Clear();
                txtOpt3.Clear();
                txtCorrectAnswer.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnFinish_Click(object sender, RoutedEventArgs e)
        {
            if (_newSessionQuestions.Count == 0)
            {
                MessageBox.Show("Додайте хоча б одне нове питання перед збереженням!", "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string selectedCourse = GetSelectedCourse();
            TestStorage.CourseQuestions[selectedCourse] = new List<QuestionItem>(CreatedQuestions);

            foreach (var item in _newSessionQuestions)
            {
                string opts = item.Options != null ? string.Join(";", item.Options) : "";
                await TcpClientService.AddQuestionAsync(selectedCourse, item.Text, item.Type.ToString(), opts, item.CorrectAnswer);
            }

            MessageBox.Show($"Збережено питань у курсі «{selectedCourse}»: {CreatedQuestions.Count} (нових: {_newSessionQuestions.Count}).",
                "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);

            MainWindow login = new MainWindow();
            login.Show();
            Close();
        }
    }
}