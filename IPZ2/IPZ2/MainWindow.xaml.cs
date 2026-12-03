using System;
using System.Windows;

namespace IPZ2
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrWhiteSpace(txtPassword.Password))
                {
                    throw new Exception("Поля логіну та паролю не можуть бути порожніми!");
                }

                string login = txtLogin.Text.ToLower();

                if (login.Contains("admin"))
                {
                    AdminWindow adminWin = new AdminWindow();
                    adminWin.Show();
                    this.Close();
                }
                else if (login.Contains("teacher") || login.Contains("викладач"))
                {
                    TeacherWindow teacherWin = new TeacherWindow();
                    teacherWin.Show();
                    this.Close();
                }
                else
                {
                    DashboardWindow dashboard = new DashboardWindow(txtLogin.Text);
                    dashboard.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            RegisterWindow reg = new RegisterWindow();
            reg.ShowDialog();
        }
    }
}