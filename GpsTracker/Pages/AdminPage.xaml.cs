using System;
using System.Collections.Generic;
using System.Data.Entity;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using GpsTracker.Data;
using GpsTracker.Data.ContextDB;

namespace GpsTracker.Pages
{
    /// <summary>
    /// Логика взаимодействия для AdminPage.xaml
    /// </summary>
    public partial class AdminPage : Page
    {
        private GeoTrackerDBFullEntities _db;

        public AdminPage()
        {
            InitializeComponent();
            _db = new GeoTrackerDBFullEntities();
            LoadAllData();
        }

        private void LoadAllData()
        {
            try
            {
                // Загружаем вспомогательные справочники для ComboBox
                var roles = _db.Roles.ToList();
                var statuses = _db.TaskStatuses.ToList();
                var towers = _db.Towers.ToList();
                var users = _db.Users.ToList();
                var tasks = _db.Tasks.ToList();

                ColRoles.ItemsSource = roles;
                ColStatusLink.ItemsSource = statuses;
                ColTowerLink.ItemsSource = towers;
                ColAssignUser.ItemsSource = users;
                ColAssignTask.ItemsSource = tasks;

                // Загружаем основные данные
                _db.Users.Load();
                DgUsers.ItemsSource = _db.Users.Local;

                _db.Towers.Load();
                DgTowers.ItemsSource = _db.Towers.Local;

                _db.Tasks.Load();
                DgTasks.ItemsSource = _db.Tasks.Local;

                _db.TaskUsers.Load();
                DgAssignments.ItemsSource = _db.TaskUsers.Local;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _db.SaveChanges();
                MessageBox.Show("Данные успешно сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadAllData(); // Перезагружаем для обновления ID и связей
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + (ex.InnerException?.Message ?? ex.Message));
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            // Логика удаления зависит от активной вкладки (простейшая реализация)
            if (DgUsers.SelectedItem is Users u) _db.Users.Remove(u);
            else if (DgTowers.SelectedItem is Towers tow) _db.Towers.Remove(tow);
            else if (DgTasks.SelectedItem is Tasks t) _db.Tasks.Remove(t);
            else if (DgAssignments.SelectedItem is TaskUsers tu) _db.TaskUsers.Remove(tu);

            MessageBox.Show("Объект помечен на удаление. Нажмите 'Сохранить', чтобы подтвердить.");
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
