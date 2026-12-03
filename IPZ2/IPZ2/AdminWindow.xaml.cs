using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace IPZ2
{
    public class UserAccount
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Status { get; set; } = "Активний";
        public string TempPassword { get; set; } = "••••";
    }

    public partial class AdminWindow : Window
    {
        private readonly ObservableCollection<UserAccount> _allUsers;
        public ObservableCollection<UserAccount> FilteredUsers { get; set; } = new ObservableCollection<UserAccount>();
        private bool _isLoaded = false;

        public AdminWindow()
        {
            InitializeComponent();

            _allUsers = new ObservableCollection<UserAccount>
            {
                new UserAccount { FullName = "Стахів С.С.", Email = "stakhiv@lpnu.ua", Role = "Студент", Status = "Активний", TempPassword = "••••" },
                new UserAccount { FullName = "Іванов Ю.С.", Email = "ivanov@lpnu.ua", Role = "Викладач", Status = "Активний", TempPassword = "••••" },
                new UserAccount { FullName = "Литвинов О.М.", Email = "litvinov@lpnu.ua", Role = "Студент", Status = "Активний", TempPassword = "••••" },
                new UserAccount { FullName = "System Admin", Email = "admin@lpnu.ua", Role = "Адміністратор", Status = "Активний", TempPassword = "••••" }
            };

            DataContext = this;
            _isLoaded = true;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (FilteredUsers == null || txtSearch == null || cmbFilterRole == null) return;

            string query = txtSearch.Text.Trim().ToLowerInvariant();
            string roleFilter = (cmbFilterRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Усі ролі";

            var matches = _allUsers.Where(u =>
                (roleFilter == "Усі ролі" || u.Role == roleFilter) &&
                (string.IsNullOrEmpty(query) ||
                 u.FullName.ToLowerInvariant().Contains(query) ||
                 u.Email.ToLowerInvariant().Contains(query) ||
                 u.Role.ToLowerInvariant().Contains(query))).ToList();

            FilteredUsers.Clear();
            foreach (var user in matches)
            {
                FilteredUsers.Add(user);
            }

            UpdateStats();
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded) return;
            ApplyFilter();
        }

        private void UpdateStats()
        {
            if (txtStats == null) return;
            int total = _allUsers.Count;
            int blocked = _allUsers.Count(u => u.Status == "Заблокований");
            int admins = _allUsers.Count(u => u.Role == "Адміністратор");
            txtStats.Text = $"Всього: {total} | Заблоковано: {blocked} | Адмінів: {admins}";
        }

        private void WriteLog(string message)
        {
            txtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {message}";
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtFullName.Text) || string.IsNullOrWhiteSpace(txtEmail.Text))
                {
                    throw new Exception("Введіть ПІБ та Email нового користувача!");
                }

                if (!txtEmail.Text.Contains("@"))
                {
                    throw new Exception("Некоректний формат Email (має містити '@')!");
                }

                string role = (cmbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Студент";
                var newUser = new UserAccount
                {
                    FullName = txtFullName.Text.Trim(),
                    Email = txtEmail.Text.Trim(),
                    Role = role,
                    Status = "Активний",
                    TempPassword = "••••"
                };

                _allUsers.Add(newUser);
                ApplyFilter();
                WriteLog($"Додано користувача: {newUser.FullName} ({newUser.Role}).");

                txtFullName.Clear();
                txtEmail.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка додавання", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnToggleStatus_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (lvUsers.SelectedItem is not UserAccount selectedUser)
                {
                    throw new Exception("Оберіть користувача у списку для зміни статусу.");
                }

                string newStatus = selectedUser.Status == "Активний" ? "Заблокований" : "Активний";
                int index = _allUsers.IndexOf(selectedUser);
                if (index >= 0)
                {
                    _allUsers[index] = new UserAccount
                    {
                        FullName = selectedUser.FullName,
                        Email = selectedUser.Email,
                        Role = selectedUser.Role,
                        Status = newStatus,
                        TempPassword = selectedUser.TempPassword
                    };
                }

                ApplyFilter();
                WriteLog($"Змінено статус для {selectedUser.FullName} -> {newStatus}.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (lvUsers.SelectedItem is not UserAccount selectedUser)
                {
                    throw new Exception("Оберіть користувача для скидання пароля.");
                }

                string newPass = $"Lpnu#{Random.Shared.Next(1000, 9999)}";
                int index = _allUsers.IndexOf(selectedUser);
                if (index >= 0)
                {
                    _allUsers[index] = new UserAccount
                    {
                        FullName = selectedUser.FullName,
                        Email = selectedUser.Email,
                        Role = selectedUser.Role,
                        Status = selectedUser.Status,
                        TempPassword = newPass
                    };
                }

                ApplyFilter();
                WriteLog($"Скинуто пароль для {selectedUser.FullName}. Новий тимчасовий пароль: {newPass}");
                MessageBox.Show($"Для користувача {selectedUser.FullName} згенеровано тимчасовий пароль: {newPass}",
                    "Скидання пароля", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "users_export_var24.csv");
                var sb = new StringBuilder();
                sb.AppendLine("FullName;Email;Role;Status;TempPassword");

                foreach (var u in _allUsers)
                {
                    sb.AppendLine($"{u.FullName};{u.Email};{u.Role};{u.Status};{u.TempPassword}");
                }

                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
                WriteLog($"Експортовано список користувачів у файл: {filePath}");
                MessageBox.Show($"Список користувачів збережено у файл:\n{filePath}",
                    "Експорт завершено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка експорту: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (lvUsers.SelectedItem is not UserAccount selectedUser)
                {
                    throw new Exception("Оберіть користувача у списку для видалення.");
                }

                string removedName = selectedUser.FullName;
                _allUsers.Remove(selectedUser);
                ApplyFilter();
                WriteLog($"Видалено користувача: {removedName}.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            MainWindow login = new MainWindow();
            login.Show();
            Close();
        }
    }
}