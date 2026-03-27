using GpsTracker.Data.ContextDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot.Types;
using Telegram.Bot;
using Telegram.Bot.Types.ReplyMarkups;

namespace GpsTracker.Data.TBot
{
    internal class TelegramBotService
    {
        private readonly ITelegramBotClient _botClient;
        private CancellationTokenSource _cts;

        public TelegramBotService(string token)
        {
            _botClient = new TelegramBotClient(token);
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _botClient.StartReceiving(HandleUpdate, HandleError, null, _cts.Token);
        }

        private async Task HandleUpdate(ITelegramBotClient bot, Update update, CancellationToken ct)
        {
            if (update.Message == null) return;
            var message = update.Message;


            using (var db = new GeoTrackerDBFullEntities())
            {
                var user = db.Users.FirstOrDefault(u => u.UserTelegramID == message.Chat.Id.ToString());

                if (user == null)
                {
                    await bot.SendMessage(message.Chat.Id, "Вы не зарегистрированы в системе. Обратитесь к администратору.");
                    return;
                }

                // Команда старта и кнопки
                if (message.Text == "/start")
                {
                    var buttons = new ReplyKeyboardMarkup(new[]
                    {
                        new KeyboardButton("📍 Трансляция геопозиции") { RequestLocation = true },
                        new KeyboardButton("✅ Завершить задачу")
                    })
                    { ResizeKeyboard = true };

                    await bot.SendMessage(message.Chat.Id, $"Привет, {user.UserFirstName}! Используйте кнопки ниже.", replyMarkup: buttons);
                }

                // Обработка кнопки "Завершить задачу"
                if (message.Text == "✅ Завершить задачу")
                {
                    var activeTaskLink = db.TaskUsers.FirstOrDefault(tu => tu.UserID == user.UserID && tu.Tasks.TaskStatusID != 3);
                    if (activeTaskLink != null)
                    {
                        activeTaskLink.Tasks.TaskStatusID = 3; // Статус "Закрыта"
                        db.SaveChanges();
                        await bot.SendMessage(message.Chat.Id, "Статус задачи изменен на: Закрыта");
                    }
                }

                // Обработка локации и авто-смена статуса
                if (message.Location != null)
                {
                    var point = new UserPoint
                    {
                        UserID = user.UserID,
                        UserPointLatitude = message.Location.Latitude,
                        UserPointLongitude = message.Location.Longitude,
                        UserPointDate = DateTime.Now
                    };
                    db.UserPoint.Add(point);

                    // Проверка прибытия на задачу
                    var taskLink = db.TaskUsers.FirstOrDefault(tu => tu.UserID == user.UserID && tu.Tasks.TaskStatusID == 1);
                    if (taskLink != null)
                    {
                        double dist = GetDistance(message.Location.Latitude, message.Location.Longitude,
                                                taskLink.Tasks.Towers.TowerLatitude.Value, taskLink.Tasks.Towers.TowerLongitude.Value);

                        if (dist <= taskLink.Tasks.TaskRadius)
                        {
                            taskLink.Tasks.TaskStatusID = 2; // "В процессе"
                            await bot.SendMessage(message.Chat.Id, "Вы прибыли на место! Статус задачи изменен на 'В процессе'.");
                        }
                    }
                    db.SaveChanges();
                }
            }
        }

        private double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            var d1 = lat1 * (Math.PI / 180.0);
            var num1 = lon1 * (Math.PI / 180.0);
            var d2 = lat2 * (Math.PI / 180.0);
            var num2 = lon2 * (Math.PI / 180.0) - num1;
            var d3 = Math.Pow(Math.Sin((d2 - d1) / 2.0), 2.0) + Math.Cos(d1) * Math.Cos(d2) * Math.Pow(Math.Sin(num2 / 2.0), 2.0);
            return 6371000.0 * (2.0 * Math.Atan2(Math.Sqrt(d3), Math.Sqrt(1.0 - d3))); // в метрах
        }

        private Task HandleError(ITelegramBotClient b, Exception e, CancellationToken c) => Task.CompletedTask;
    }
}
