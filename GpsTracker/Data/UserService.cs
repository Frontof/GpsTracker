using GpsTracker.Data.ContextDB;
using System;
using System.Linq;
using System.Data.Entity.Validation;

namespace GpsTracker.Data.Services
{
    public static class UserService
    {

        public static bool HasUsers()
        {
            var db = ConnectObject.GetConnect();
            return db.Users.Any();
        }

        public static bool CreateAdmin(string login, string password, out string errorMessage)
        {
            errorMessage = string.Empty;

            try
            {
                var db = ConnectObject.GetConnect();

                // Ищем ID роли администратора (теперь мы точно знаем, что она уже есть в БД)
                var adminRole = db.Roles.FirstOrDefault(r => r.RoleName == "Администратор");
                int roleId = adminRole != null ? adminRole.RoleID : 1;

                Users newAdmin = new Users
                {
                    UserLogin = login,
                    UserPassword = SecurityService.HashPassword(password),
                    RoleID = roleId,
                    UserFirstName = "Admin",
                    UserLastName = "Admin"
                };

                db.Users.Add(newAdmin);
                db.SaveChanges();
                return true;
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                var errorMessages = ex.EntityValidationErrors
                        .SelectMany(x => x.ValidationErrors)
                        .Select(x => $"Поле '{x.PropertyName}': {x.ErrorMessage}");

                errorMessage = "EF Валидация:\n" + string.Join("\n", errorMessages);
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return false;
            }
        }

        public static Users Authenticate(string login, string password)
        {
            var db = ConnectObject.GetConnect();
            var user = db.Users.FirstOrDefault(u => u.UserLogin == login);

            if (user == null) return null;

            // Сверяем введенный пароль с хешем из БД
            if (SecurityService.VerifyPassword(password, user.UserPassword))
            {
                return user;
            }

            return null;
        }
    }
}