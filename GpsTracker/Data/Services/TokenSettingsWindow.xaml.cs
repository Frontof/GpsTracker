using Newtonsoft.Json.Linq;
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

namespace GpsTracker.Data.Services
{
    public partial class TokenSettingsWindow : Window
    {
        public TokenSettingsWindow()
        {
            InitializeComponent();

            // Подгружаем существующий токен из конфига при открытии
            TbToken.Text = ConfigReader.GetBotToken() ?? string.Empty;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string newToken = TbToken.Text.Trim();

            if (string.IsNullOrWhiteSpace(newToken))
            {
                MessageBox.Show("Токен не может быть пустым!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Вызов метода из вашего существующего класса
                GpsTracker.Data.Services.ConfigReader.SaveBotToken(newToken);

                MessageBox.Show("Токен успешно сохранен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
