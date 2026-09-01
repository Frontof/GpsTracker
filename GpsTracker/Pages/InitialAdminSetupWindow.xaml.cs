using GpsTracker.Data.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace GpsTracker.Pages
{
    /// <summary>
    /// Логика взаимодействия для InitialAdminSetupWindow.xaml
    /// </summary>
    public partial class InitialAdminSetupWindow : Window
    {
        public InitialAdminSetupWindow()
        {
            InitializeComponent();
        }

        private void BtnCreateAdmin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = PbPassword.Password;
            string confirm = PbConfirm.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Заполните все поля!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password != confirm)
            {
                MessageBox.Show("Пароли не совпадают!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Вызываем бизнес-логику одной строкой
            string errorMessage;
            if (UserService.CreateAdmin(login, password, out errorMessage))
            {
                MessageBox.Show("Администратор создан!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
            }
            else
            {
                MessageBox.Show($"Ошибка сохранения: {errorMessage}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
