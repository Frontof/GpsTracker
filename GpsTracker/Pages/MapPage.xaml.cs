using GMap.NET.MapProviders;
using GMap.NET;
using GMap.NET.WindowsPresentation;
using GpsTracker.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Telegram.Bot;
using Telegram.Bot.Types;
using GpsTracker.Data.ContextDB;
using GpsTracker.Data.TBot;

namespace GpsTracker.Pages
{
    /// <summary>
    /// Логика взаимодействия для MapPage.xaml
    /// </summary>
    public partial class MapPage : Page
    {
        private TelegramBotService _botManager;
        private GMapMarker _currentMarker;
        private bool _isBotRunning = false;

        public MapPage()
        {
            SQLitePCL.Batteries.Init();
            InitializeComponent();
            InitMap();

            // Инициализируем менеджера бота, передавая ему методы для обновления UI
            _botManager = new TelegramBotService(
                (lat, lon, user) => Dispatcher.Invoke(() => UpdateUI(lat, lon, user)),
                (error) => Dispatcher.Invoke(() => {
                    StatusText.Text = "Ошибка бота: " + error;
                    MessageBox.Show(error, "Критическая ошибка");
                })
            );
        }

        private void InitMap()
        {
            GMapProvider.UserAgent = "GpsTrackerApp";
            GMaps.Instance.Mode = AccessMode.ServerAndCache;
            MainMap.MapProvider = GMapProviders.OpenStreetMap;
            MainMap.Position = new PointLatLng(56.32, 44.00);
            MainMap.Zoom = 10;
            MainMap.ShowCenter = false;
            MainMap.CanDragMap = true;
            MainMap.DragButton = System.Windows.Input.MouseButton.Left;
        }

        private async void BtnStartBot_Click(object sender, RoutedEventArgs e)
        {
            await Task.Yield();
            if (!_isBotRunning)
            {
                _botManager.Start("");

                _isBotRunning = true;
                BtnStartBot.Content = "Остановить бота";
                BtnStartBot.Background = Brushes.Tomato;
                BotStatusText.Text = "Бот работает";
                BotStatusText.Foreground = Brushes.Green;
            }
            else
            {
                _botManager.Stop();

                _isBotRunning = false;
                BtnStartBot.Content = "Запустить бота";
                BtnStartBot.Background = Brushes.Green;
                BotStatusText.Text = "Бот остановлен";
                BotStatusText.Foreground = Brushes.Red;
            }
        }

        private void UpdateUI(double lat, double lon, string user)
        {
            var point = new PointLatLng(lat, lon);

            if (_currentMarker == null)
            {
                _currentMarker = new GMapMarker(point);
                _currentMarker.Shape = new Ellipse
                {
                    Width = 24,
                    Height = 24,
                    Fill = Brushes.RoyalBlue,
                    Stroke = Brushes.White,
                    StrokeThickness = 3,
                    ToolTip = user
                };
                MainMap.Markers.Add(_currentMarker);
            }
            else
            {
                _currentMarker.Position = point;
            }

            MainMap.Position = point;
            StatusText.Text = $"Обновлено: {DateTime.Now:HH:mm:ss}\nПользователь: {user}\nКоорд: {lat:F4}, {lon:F4}";
        }
    }
}
