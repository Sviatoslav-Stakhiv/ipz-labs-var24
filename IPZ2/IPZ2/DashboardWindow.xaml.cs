using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace IPZ2
{
    public partial class DashboardWindow : Window
    {
        private readonly string _studentLogin;
        public ObservableCollection<Course> CoursesList { get; set; } = new ObservableCollection<Course>();

        public DashboardWindow(string studentName)
        {
            InitializeComponent();
            _studentLogin = string.IsNullOrWhiteSpace(studentName) ? "stakhiv" : studentName.Trim();
            lblWelcome.Text = $"Вітаємо в системі, {_studentLogin}!";
            this.DataContext = this;
            _ = LoadCoursesAsync();
        }

        private async Task LoadCoursesAsync()
        {
            CoursesList.Clear();
            var dtos = await TcpClientService.GetCoursesAsync();

            if (dtos != null)
            {
                foreach (var c in dtos)
                {
                    CoursesList.Add(new Course
                    {
                        CourseName = c.Title,
                        TeacherName = c.Teacher,
                        Credits = c.Credits
                    });
                }
            }
            else
            {
                MessageBox.Show(
                    "Не вдалося підключитися до сервера IPZ3_Server (порт 5000). Завантажено локальний резервний список курсів.",
                    "Помилка з'єднання", MessageBoxButton.OK, MessageBoxImage.Warning);

                CoursesList.Add(new Course { CourseName = "Програмування C#", TeacherName = "Іванов І.І.", Credits = 4 });
                CoursesList.Add(new Course { CourseName = "Бази даних", TeacherName = "Петров П.П.", Credits = 5 });
                CoursesList.Add(new Course { CourseName = "Комп'ютерні мережі", TeacherName = "Сидоров С.С.", Credits = 3 });
            }
        }

        private void BtnTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (lvCourses.SelectedItem is Course selectedCourse)
                {
                    TestWindow testWindow = new TestWindow(selectedCourse.CourseName ?? "Курс", _studentLogin);
                    testWindow.ShowDialog();
                }
                else
                {
                    throw new Exception("Будь ласка, оберіть курс для тестування.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}