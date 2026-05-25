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
        // Контекст БД
        private GeoTrackerDBFullEntities _db = new GeoTrackerDBFullEntities();

        public AdminPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadAllData();
        }

        private void LoadAllData()
        {
            try
            {
                _db = new GeoTrackerDBFullEntities();

                // Загружаем данные в DataGrid
                dgUsers.ItemsSource = _db.Users.ToList();
                dgTowers.ItemsSource = _db.Towers.ToList();

                var tasks = _db.Tasks.Include(t => t.TaskStatuses).Include(t => t.TaskTypes).Include(t => t.Towers).ToList();
                dgTasks.ItemsSource = tasks;
                dgAssignTasks.ItemsSource = tasks.OrderByDescending(t => t.TaskDate).ToList();

                // Справочники для комбобоксов
                colTaskType.ItemsSource = _db.TaskTypes.ToList();
                colTower.ItemsSource = _db.Towers.ToList();

                // Добавляем справочник статусов для таблицы задач
                if (dgTasks.Columns.FirstOrDefault(c => c.Header.ToString() == "Статус") is DataGridComboBoxColumn colStatus)
                {
                    colStatus.ItemsSource = _db.TaskStatuses.ToList();
                }

                cbEmployees.ItemsSource = _db.Users.ToList().Select(u => new
                {
                    u.UserID,
                    UserFullName = $"{u.UserLastName} {u.UserFirstName}"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message);
            }
        }

        // Сохранение
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _db.SaveChanges();
                MessageBox.Show("Все изменения успешно сохранены в базе данных!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadAllData(); // Перегружаем, чтобы обновить ID новых записей
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        // Настройка параметров для новой строки в задачах
        private void dgTasks_AddingNewItem(object sender, AddingNewItemEventArgs e)
        {
            var newTask = new Tasks
            {
                TaskDate = DateTime.Today,
                TaskStatusID = 1, // По умолчанию "Новая"
                TaskRadius = 500
            };
            _db.Tasks.Add(newTask); // Сразу добавляем в контекст
            e.NewItem = newTask;
        }

        // Удаление
        private void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is Users user)
            {
                _db.Users.Remove(user);
                _db.SaveChanges();
                LoadAllData();
            }
        }

        private void BtnDeleteTower_Click(object sender, RoutedEventArgs e)
        {
            if (dgTowers.SelectedItem is Towers tower)
            {
                _db.Towers.Remove(tower);
                _db.SaveChanges();
                LoadAllData();
            }
        }

        private void BtnDeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (dgTasks.SelectedItem is Tasks task)
            {
                _db.Tasks.Remove(task);
                _db.SaveChanges();
                LoadAllData();
            }
        }

        // Назначения
        private void DgAssignTasks_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgAssignTasks.SelectedItem is Tasks selectedTask)
            {
                panelAssign.IsEnabled = true;
                LoadAssignedUsers(selectedTask.TaskID);
            }
            else
            {
                panelAssign.IsEnabled = false;
                lbAssignedUsers.ItemsSource = null;
            }
        }

        private void LoadAssignedUsers(int taskId)
        {
            var assigned = _db.TaskUsers
                .Where(tu => tu.TaskID == taskId)
                .Select(tu => new
                {
                    u = tu.Users,
                    tu.UserID
                })
                .ToList()
                .Select(item => new
                {
                    DisplayName = $"{item.u.UserLastName} {item.u.UserFirstName}",
                    item.UserID
                })
                .ToList();
            lbAssignedUsers.ItemsSource = assigned;
            lbAssignedUsers.SelectedValuePath = "UserID";
        }

        private void BtnAssignUser_Click(object sender, RoutedEventArgs e)
        {
            if (!(dgAssignTasks.SelectedItem is Tasks task) || cbEmployees.SelectedValue == null) return;
            int uid = (int)cbEmployees.SelectedValue;

            if (!_db.TaskUsers.Any(tu => tu.TaskID == task.TaskID && tu.UserID == uid))
            {
                _db.TaskUsers.Add(new TaskUsers { TaskID = task.TaskID, UserID = uid });
                _db.SaveChanges(); // Сохраняем модальное действие
                LoadAssignedUsers(task.TaskID);
            }
        }

        // Кнопка "-" (Удалить назначение сотрудника)
        private void BtnUnassignUser_Click(object sender, RoutedEventArgs e)
        {
            if (!(dgAssignTasks.SelectedItem is Tasks task) || lbAssignedUsers.SelectedValue == null)
            {
                MessageBox.Show("Выберите сотрудника из списка назначенных для удаления.");
                return;
            }

            int uid = (int)lbAssignedUsers.SelectedValue;
            var assignment = _db.TaskUsers.FirstOrDefault(tu => tu.TaskID == task.TaskID && tu.UserID == uid);

            if (assignment != null)
            {
                _db.TaskUsers.Remove(assignment);
                _db.SaveChanges();
                LoadAssignedUsers(task.TaskID);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            FrameObject._frameObject.GoBack();
        }
    }
}
