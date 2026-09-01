using GpsTracker.Data.ContextDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace GpsTracker.Data.Services
{
    public static class DatabaseInitializerService
    {
        public static bool EnsureDatabaseAndCheckFirstRun(out string errorMessage)
        {
            errorMessage = string.Empty;

            try
            {
                var db = ConnectObject.GetConnect();

                db.Database.CreateIfNotExists();

                SeedDefaultData(db);

                return !db.Users.Any();
            }
            catch (Exception ex)
            {
                errorMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return false;
            }
        }

        private static void SeedDefaultData(GeoTrackerDBFullEntities db)
        {
            bool needsSave = false;

            // --- ЗАПОЛНЕНИЕ РОЛЕЙ ---
            if (!db.Roles.Any())
            {
                db.Roles.Add(new Roles { RoleName = "Администратор" });
                db.Roles.Add(new Roles { RoleName = "Сотрудник" });
                needsSave = true;
            }

            if (!db.Priorities.Any())
            {
                db.Priorities.Add(new Priorities { PriorityTitle = "Низкий" });
                db.Priorities.Add(new Priorities { PriorityTitle = "Средний" });
                db.Priorities.Add(new Priorities { PriorityTitle = "Высокий" });
                needsSave = true;
            }
            
            if (!db.TaskStatuses.Any())
            {
                db.TaskStatuses.Add(new TaskStatuses { TaskStatusTitle = "Новая" });
                db.TaskStatuses.Add(new TaskStatuses { TaskStatusTitle = "В процессе" });
                db.TaskStatuses.Add(new TaskStatuses { TaskStatusTitle = "Закрыта" });
                needsSave = true;
            }

            // Сохраняем изменения в базу только если добавили что-то новое
            if (needsSave)
            {
                db.SaveChanges();
            }
        }
    }
}
