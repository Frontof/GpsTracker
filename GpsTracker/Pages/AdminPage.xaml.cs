using System;
using System.Collections.Generic;
using System.Data.Entity; // Обеспечивает работу метода .Load()
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GpsTracker.Data;
using GpsTracker.Data.ContextDB;

namespace GpsTracker.Pages
{
    public partial class AdminPage : Page
    {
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

                // 1. Загружаем данные в контекст памяти с помощью .Load()
                _db.Users.Load();
                _db.Towers.Load();
                _db.TaskTypes.Load();
                _db.Tasks.Include(t => t.TaskStatuses).Include(t => t.TaskTypes).Include(t => t.Towers).Load();

                // 2. Привязываем таблицы к Local.ToBindingList() для автоматического отслеживания изменений
                dgUsers.ItemsSource = _db.Users.Local.ToBindingList();
                dgTowers.ItemsSource = _db.Towers.Local.ToBindingList();
                dgTaskTypes.ItemsSource = _db.TaskTypes.Local.ToBindingList();
                dgTasks.ItemsSource = _db.Tasks.Local.ToBindingList();

                // Вкладка назначений (только чтение - можно оставить обычный список)
                dgAssignTasks.ItemsSource = _db.Tasks.Local.OrderByDescending(t => t.TaskDate).ToList();

                // 3. Заполнение справочников для выпадающих списков (ComboBoxColumn)
                colTaskType.ItemsSource = _db.TaskTypes.ToList();
                colTower.ItemsSource = _db.Towers.ToList();
                colPriority.ItemsSource = _db.Priorities.ToList();     // Для новой вкладки типов задач
                colUserRole.ItemsSource = _db.Roles.ToList();         // Для выбора роли пользователя

                if (dgTasks.Columns.FirstOrDefault(c => c.Header.ToString() == "Статус") is DataGridComboBoxColumn colStatus)
                {
                    colStatus.ItemsSource = _db.TaskStatuses.ToList();
                }

                // Выпадающий список сотрудников для назначений
                cbEmployees.ItemsSource = _db.Users.ToList().Select(u => new
                {
                    u.UserID,
                    UserFullName = $"{u.UserLastName} {u.UserFirstName}"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Кнопка общего сохранения изменений
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _db.SaveChanges();
                MessageBox.Show("Все изменения успешно сохранены в базе данных!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadAllData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.InnerException?.Message ?? ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dgTasks_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
        {
            if (e.NewItem is Tasks newTask)
            {
                newTask.TaskDate = DateTime.Today;
                newTask.TaskStatusID = 1; // По умолчанию "Новая"
                newTask.TaskRadius = 500;
            }
        }

        private void dgUsers_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
        {
            if (e.NewItem is Users newUser)
            {
                newUser.RoleID = 2;
            }
        }

        private void dgTowers_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
        {
            if (e.NewItem is Towers newTower)
            {
                newTower.TowerRadius = 1000; // Дефолтный радиус для вышки
            }
        }

        private void dgTaskTypes_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
        {
            if (e.NewItem is TaskTypes newTaskType)
            {
                newTaskType.PriorityID = 1; // По умолчанию низкий
            }
        }

        // --- УДАЛЕНИЕ ЗАПИСЕЙ ---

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

        private void BtnDeleteTaskType_Click(object sender, RoutedEventArgs e)
        {
            if (dgTaskTypes.SelectedItem is TaskTypes taskType)
            {
                _db.TaskTypes.Remove(taskType);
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

        // --- НАЗНАЧЕНИЯ НА ЗАДАЧУ ---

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
                _db.SaveChanges();
                LoadAssignedUsers(task.TaskID);
            }
        }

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