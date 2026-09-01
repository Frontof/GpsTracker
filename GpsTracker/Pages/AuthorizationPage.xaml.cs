using GpsTracker.Data;
using GpsTracker.Data.ContextDB;
using GpsTracker.Data.Services;
using System;
using System.Windows;
using System.Windows.Controls;

namespace GpsTracker.Pages
{
    public partial class AuthorizationPage : Page
    {
        public AuthorizationPage()
        {
            InitializeComponent();
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            string login = TbLogin.Text.Trim();
            string password = PbPassword.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Заполните логин и пароль!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Авторизация через сервисный слой с проверкой хеша
            Users user = UserService.Authenticate(login, password);

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            FrameObject._frameObject.Navigate(new MapPage(user));
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            string error;
            bool isFirstRun = DatabaseInitializerService.EnsureDatabaseAndCheckFirstRun(out error);

            if (!string.IsNullOrEmpty(error))
            {
                MessageBox.Show($"Ошибка инициализации БД: {error}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isFirstRun)
            {
                MessageBox.Show("Первый запуск системы! Создайте учетную запись администратора.",
                                "Первичная настройка", MessageBoxButton.OK, MessageBoxImage.Information);

                var setupWindow = new InitialAdminSetupWindow();

                // Находим окно-владелец через текущую страницу
                setupWindow.Owner = Window.GetWindow(this);

                if (setupWindow.ShowDialog() != true)
                {
                    Application.Current.Shutdown();
                }
            }
        }
    }
}