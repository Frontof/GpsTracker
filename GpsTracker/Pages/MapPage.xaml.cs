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
using GpsTracker.Data.Services;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;

namespace GpsTracker.Pages
{
    /// <summary>
    /// Логика взаимодействия для MapPage.xaml
    /// </summary>
    public partial class MapPage : Page
    {
        private Users _currentUser;
        private DispatcherTimer _refreshTimer;
        private TelegramBotService _bot;

        public MapPage(Users user)
        {
            InitializeComponent();
            _currentUser = user;

            if (user.RoleID == 1) // Админ
            {
                BtnAdmin.Visibility = Visibility.Visible;
                BtnReports.Visibility = Visibility.Visible;
            }

            TxtUserWelcome.Text = $"Привет, {user.UserFirstName}!";

            InitMap();
            StartAutoRefresh();
        }

        private void InitMap()
        {
            if (MainMap == null) return;
            GMapProvider.UserAgent = "GpsTrackerApp_v1.0_Contact_At_Admin";

            // 2. Настройка провайдера
            MainMap.MapProvider = GMapProviders.OpenStreetMap;

            // 3. Управление кэшем
            MainMap.Manager.Mode = AccessMode.ServerAndCache;

            // 4. Очистка старых ошибок из кэша (если они там застряли)
            MainMap.CacheLocation = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GMapCache");

            MainMap.Position = new PointLatLng(56.327, 44.007); // НН
            MainMap.Zoom = 12;
            MainMap.MinZoom = 2;
            MainMap.MaxZoom = 17;

            MainMap.ShowCenter = false;
            MainMap.DragButton = System.Windows.Input.MouseButton.Left;
        }

        private void StartAutoRefresh()
        {
            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromSeconds(5);
            _refreshTimer.Tick += (s, e) => UpdateMapMarkers();
            _refreshTimer.Start();
            UpdateMapMarkers(); // Первый запуск
        }

        private void UpdateMapMarkers()
        {
            if (MainMap == null) return;

            MainMap.Markers.Clear();
            var listItems = new List<MapObjectViewModel>();

            using (var db = new GeoTrackerDBFullEntities())
            {
                // Вышки
                if (CbTowers != null && CbTowers.IsChecked == true)
                {
                    foreach (var tower in db.Towers.ToList())
                    {
                        AddMapMarker(tower.TowerLatitude ?? 0, tower.TowerLongitude ?? 0, tower.TowerName, Brushes.Orange, tower.TowerRadius ?? 0);
                        listItems.Add(new MapObjectViewModel(tower.TowerName, tower.TowerLatitude ?? 0, tower.TowerLongitude ?? 0, Brushes.Orange));
                    }
                }

                // Задачи
                if (CbTasks != null && CbTasks.IsChecked == true)
                {
                    foreach (var task in db.Tasks.Include("Towers").ToList())
                    {
                        if (task.Towers != null)
                        {
                            AddMapMarker(task.Towers.TowerLatitude ?? 0, task.Towers.TowerLongitude ?? 0, task.TaskTitle, Brushes.Blue, task.TaskRadius ?? 0);
                        }
                    }
                }

                if (CbUsers != null && CbUsers.IsChecked == true)
                {
                    // Загружаем пользователей и все необходимые связи
                    var activeUsers = db.Users
                        .Include("UserPoint")
                        .Include("TaskUsers.Tasks.Towers")
                        .ToList();

                    foreach (var u in activeUsers)
                    {
                        // Берем последнюю запись
                        var lastPos = u.UserPoint.OrderByDescending(p => p.UserPointDate).FirstOrDefault();

                        // Если координат вообще нет — серый
                        if (lastPos == null) continue;

                        Brush color = Brushes.Gray;

                        // ПРОВЕРКА АКТУАЛЬНОСТИ ДАННЫХ (например, если нет обновлений дольше 10 минут)
                        bool isDataStale = (DateTime.Now - (lastPos.UserPointDate ?? DateTime.MinValue)).TotalMinutes > 10;

                        if (isDataStale)
                        {
                            color = Brushes.Gray; // Данные устарели, трансляция выключена или бот молчит
                        }
                        else
                        {
                            // Ищем ближайшую активную задачу
                            var activeAssignments = u.TaskUsers
                                .Where(tu => tu.Tasks != null && (tu.Tasks.TaskStatusID == 1 || tu.Tasks.TaskStatusID == 2))
                                .ToList();

                            if (activeAssignments.Any())
                            {
                                var nearestTask = activeAssignments
                                    .Where(tu => tu.Tasks.Towers != null && tu.Tasks.Towers.TowerLatitude.HasValue)
                                    .OrderBy(tu => GeoMath.CalculateDistance(
                                        lastPos.UserPointLatitude.Value,
                                        lastPos.UserPointLongitude.Value,
                                        tu.Tasks.Towers.TowerLatitude.Value,
                                        tu.Tasks.Towers.TowerLongitude.Value))
                                    .FirstOrDefault();

                                if (nearestTask != null)
                                {
                                    double dist = GeoMath.CalculateDistance(
                                        lastPos.UserPointLatitude.Value,
                                        lastPos.UserPointLongitude.Value,
                                        nearestTask.Tasks.Towers.TowerLatitude.Value,
                                        nearestTask.Tasks.Towers.TowerLongitude.Value);

                                    double radius = nearestTask.Tasks.TaskRadius ?? 0;

                                    color = (dist <= radius) ? Brushes.LimeGreen : Brushes.Red;
                                }
                            }
                        }

                        AddMapMarker(lastPos.UserPointLatitude.Value, lastPos.UserPointLongitude.Value,
                                     $"{u.UserLastName} {u.UserFirstName}", color, 0);

                        listItems.Add(new MapObjectViewModel($"{u.UserLastName} {u.UserFirstName}",
                                      lastPos.UserPointLatitude.Value, lastPos.UserPointLongitude.Value, color));
                    }
                }
            }

            if (ListMapObjects != null)
                ListMapObjects.ItemsSource = listItems;
        }

        private void AddMapMarker(double lat, double lon, string title, Brush color, double radius)
        {
            var marker = new GMapMarker(new PointLatLng(lat, lon))
            {
                Shape = new System.Windows.Shapes.Ellipse { Width = 12, Height = 12, Fill = color, ToolTip = title, Stroke = Brushes.White, StrokeThickness = 2 }
            };
            MainMap.Markers.Add(marker);

            if (radius > 0)
            {
                var circle = GeoMath.CreateCircle(lat, lon, radius, Color.FromArgb(30, 100, 100, 100));
                MainMap.Markers.Add(circle);
            }
        }

        private void ListMapObjects_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListMapObjects.SelectedItem is MapObjectViewModel item)
            {
                MainMap.Position = new PointLatLng(item.Lat, item.Lon);
                MainMap.Zoom = 15;
            }
        }

        // Обработчики фильтров
        private void MapFilterChanged(object sender, RoutedEventArgs e) => UpdateMapMarkers();

        // Навигация
        private void BtnAdmin_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AdminPage());
        }

        private void BtnReports_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ReportsPage());
        }

        private static readonly SolidColorBrush PrimaryGreen =
    (SolidColorBrush)new BrushConverter().ConvertFrom("#27AE60");

        private void BtnToggleBot_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_bot == null)
                {
                    string token = ConfigReader.GetBotToken();
                    if (string.IsNullOrEmpty(token))
                    {
                        MessageBox.Show("Токен бота не найден! Укажите его в настройках (⚙).",
                                        "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    _bot = new TelegramBotService(token);
                    _bot.Start();

                    BtnToggleBot.Content = "Остановить бота";
                    BtnToggleBot.Background = Brushes.IndianRed;
                    TxtBotStatus.Text = "Бот запущен и прослушивает сообщения...";
                    TxtBotStatus.Foreground = Brushes.Green;

                    // Блокируем кнопку настроек, пока бот активен
                    BtnSettings.IsEnabled = false;
                }
                else
                {
                    _bot.Stop(); // Безопасная остановка, если есть такой метод
                    _bot = null;

                    BtnToggleBot.Content = "Запустить бота";
                    BtnToggleBot.Background = PrimaryGreen; // Возвращаем исходный цвет #27AE60
                    TxtBotStatus.Text = "Бот выключен";
                    TxtBotStatus.Foreground = Brushes.Gray;

                    // Разблокируем настройки после остановки
                    BtnSettings.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при управлении ботом: " + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            var settingsDialog = new TokenSettingsWindow();
            settingsDialog.Owner = Window.GetWindow(this);

            if (settingsDialog.ShowDialog() == true)
            {
                // Считываем обновленный токен из конфига
                string token = ConfigReader.GetBotToken();

                if (!string.IsNullOrEmpty(token))
                {
                    // Обновляем UI страницы MapPage
                    TxtBotStatus.Text = "Токен сохранен. Бот готов к запуску.";
                    TxtBotStatus.Foreground = Brushes.Gray;
                    BtnToggleBot.IsEnabled = true;
                }
            }
        }
    }
}
