using GpsTracker.Data.ContextDB;
using GpsTracker.Data.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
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


            _botClient.StartReceiving(
                HandleUpdateAsync,
                HandlePollingErrorAsync,
                new ReceiverOptions { AllowedUpdates = Array.Empty<UpdateType>() },
                _cts.Token
            );
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            // 0. Обработка нажатий на Inline-кнопки (Да/Нет, выбор задачи)
            if (update.Type == UpdateType.CallbackQuery)
            {
                await HandleCallbackQueryAsync(botClient, update.CallbackQuery, cancellationToken);
                return;
            }

            // Обрабатываем как обычные сообщения, так и обновления трансляции геолокации (EditedMessage)
            var message = update.Message ?? update.EditedMessage;

            if (message == null)
                return;

            long chatId = message.Chat.Id;
            string rawUsername = message.Chat.Username;

            // 1. Проверка наличия Username в Telegram
            if (string.IsNullOrEmpty(rawUsername))
            {
                await botClient.SendMessage(chatId,
                    "⚠️ У вас не установлен Username в настройках Telegram.\nУстановите его, чтобы администратор мог добавить вас в систему.",
                    cancellationToken: cancellationToken);
                return;
            }

            // Формируем строку вида "@username" для поиска в БД
            string fullTelegramHandle = "@" + rawUsername.Trim();

            using (var db = new GeoTrackerDBFullEntities())
            {
                // 2. Идентификация по @username
                var user = db.Users.FirstOrDefault(u =>
                    u.UserTelegramID.ToLower() == fullTelegramHandle.ToLower());

                if (user == null)
                {
                    await botClient.SendMessage(
                        chatId: chatId,
                        text: $"⛔ Доступ запрещен.\nВаш идентификатор: {fullTelegramHandle}\n" +
                              $"Попросите администратора добавить этот ID в базу данных.",
                        cancellationToken: cancellationToken);
                    return;
                }

                // 3. Обработка текстовых команд
                if (!string.IsNullOrEmpty(message.Text))
                {
                    string command = message.Text.Trim();

                    if (command == "/start")
                    {
                        // Добавлена кнопка "Список задач"
                        var buttons = new ReplyKeyboardMarkup(new[]
                        {
                            new[] { new KeyboardButton("📋 Список задач") },
                            new[] { new KeyboardButton("📡 Как транслировать"), new KeyboardButton("✅ Завершить задачу") }
                        })
                        {
                            ResizeKeyboard = true
                        };

                        await botClient.SendMessage(chatId,
                            $"Привет, {user.UserFirstName}! Вы авторизованы под ID {fullTelegramHandle}.\nИспользуйте кнопки ниже для работы.",
                            replyMarkup: buttons,
                            cancellationToken: cancellationToken);
                    }
                    else if (command == "📋 Список задач")
                    {
                        // Ищем все активные задачи пользователя
                        var activeTasks = db.TaskUsers
                            .Where(tu => tu.UserID == user.UserID && tu.Tasks.TaskStatusID != 3)
                            .Select(tu => tu.Tasks)
                            .ToList();

                        if (!activeTasks.Any())
                        {
                            await botClient.SendMessage(chatId, "У вас нет активных задач.", cancellationToken: cancellationToken);
                        }
                        else
                        {
                            var sb = new StringBuilder();
                            sb.AppendLine("📋 <b>Ваш список задач:</b>\n");

                            int counter = 1;
                            foreach (var task in activeTasks)
                            {
                                // Безопасное получение данных о вышке
                                string towerName = task.Towers != null ? task.Towers.TowerName : "Не указан";

                                // Получаем адрес через обратное геокодирование
                                string location = "Не задано";
                                if (task.Towers != null && task.Towers.TowerLatitude.HasValue && task.Towers.TowerLongitude.HasValue)
                                {
                                    location = await GeoGeocoder.GetAddressFromCoordsAsync(task.Towers.TowerLatitude.Value, task.Towers.TowerLongitude.Value);
                                }

                                // Получаем текстовый тип задачи и её приоритет через связанные таблицы
                                string taskTypeTitle = task.TaskTypes != null ? task.TaskTypes.TaskTypeTitle : "Не указан";
                                string priorityTitle = (task.TaskTypes != null && task.TaskTypes.Priorities != null)
                                    ? task.TaskTypes.Priorities.PriorityTitle
                                    : "Не указан";

                                sb.AppendLine($"<b>Задача {counter}</b>: {task.TaskTitle}");
                                sb.AppendLine($"Тип задачи: {taskTypeTitle}");
                                sb.AppendLine($"Приоритет: {priorityTitle}");
                                sb.AppendLine($"Объект: {towerName}");
                                sb.AppendLine($"Местоположение: {location}\n");

                                counter++;
                            }

                            await botClient.SendMessage(chatId, sb.ToString(), parseMode: ParseMode.Html, cancellationToken: cancellationToken);
                        }
                    }
                    else if (command == "📡 Как транслировать")
                    {
                        string manual = "<b>Как включить трансляцию геопозиции:</b>\n\n" +
                                        "1. Нажмите на значок 📎 (скрепка) слева от поля ввода.\n" +
                                        "2. Выберите пункт <b>«Геопозиция»</b>.\n" +
                                        "3. Нажмите на <b>«Транслировать мою геопозицию»</b>.\n" +
                                        "4. Выберите период времени (например, 8 часов) и подтвердите.\n\n" +
                                        "<i>Пока трансляция активна, бот будет автоматически фиксировать ваши перемещения.</i>";

                        await botClient.SendMessage(chatId, manual, parseMode: ParseMode.Html, cancellationToken: cancellationToken);
                    }
                    else if (command == "✅ Завершить задачу")
                    {
                        // Ищем активные задачи (статус не "Закрыта", т.е. не ID 3)
                        var activeAssignments = db.TaskUsers
                            .Where(tu => tu.UserID == user.UserID && tu.Tasks.TaskStatusID != 3)
                            .ToList();

                        if (activeAssignments.Any())
                        {
                            // Формируем список inline-кнопок для каждой задачи
                            var inlineButtons = new List<InlineKeyboardButton[]>();
                            foreach (var assignment in activeAssignments)
                            {
                                string taskName = assignment.Tasks.TaskTitle ?? $"Задача №{assignment.Tasks.TaskID}";
                                // Передаем ID задачи в callback data 
                                inlineButtons.Add(new[] { InlineKeyboardButton.WithCallbackData(taskName, $"confirm_{assignment.Tasks.TaskID}") });
                            }

                            var inlineMarkup = new InlineKeyboardMarkup(inlineButtons);

                            await botClient.SendMessage(chatId, "Выберите задачу, которую хотите завершить:",
                                replyMarkup: inlineMarkup,
                                cancellationToken: cancellationToken);
                        }
                        else
                        {
                            await botClient.SendMessage(chatId, "У вас нет активных задач для завершения.",
                                cancellationToken: cancellationToken);
                        }
                    }
                }

                // 4. Обработка входящей локации
                if (message.Location != null)
                {
                    DateTime today = DateTime.Today; // Получаем 00:00:00 сегодняшнего дня

                    // Ищем запись локации пользователя именно за СЕГОДНЯШНИЙ день
                    var existingPoint = db.UserPoint.FirstOrDefault(up =>
                        up.UserID == user.UserID &&
                        up.UserPointDate >= today);

                    double minutesSinceLastUpdate = 0;

                    // Если запись за сегодня уже есть, считаем сколько минут прошло с прошлого пинга
                    if (existingPoint != null && existingPoint.UserPointDate.HasValue)
                    {
                        TimeSpan diff = DateTime.Now - existingPoint.UserPointDate.Value;
                        minutesSinceLastUpdate = diff.TotalMinutes;
                    }

                    // Ищем активные задачи (Статус 1 или 2)
                    var activeTasks = db.TaskUsers
                        .Where(tu =>
                            tu.UserID == user.UserID &&
                            (tu.Tasks.TaskStatusID == 1 || tu.Tasks.TaskStatusID == 2) &&
                            tu.Tasks.TowerID != null)
                        .ToList();

                    if (activeTasks.Any())
                    {
                        TaskUsers nearestTask = null;
                        double nearestDistance = double.MaxValue;

                        // Ищем ближайшую задачу
                        foreach (var taskUser in activeTasks)
                        {
                            var tower = taskUser.Tasks.Towers;

                            if (tower == null || !tower.TowerLatitude.HasValue || !tower.TowerLongitude.HasValue)
                                continue;

                            double distance = GeoMath.CalculateDistance(
                                message.Location.Latitude,
                                message.Location.Longitude,
                                tower.TowerLatitude.Value,
                                tower.TowerLongitude.Value);

                            if (distance < nearestDistance)
                            {
                                nearestDistance = distance;
                                nearestTask = taskUser;
                            }
                        }

                        // Проверяем радиус только у ближайшей задачи
                        if (nearestTask != null)
                        {
                            double allowedRadius = nearestTask.Tasks.TaskRadius ?? 500;

                            // Если пользователь находится в радиусе задачи
                            if (nearestDistance <= allowedRadius)
                            {
                                // Если это первое прибытие (Статус 1 -> 2)
                                if (nearestTask.Tasks.TaskStatusID == 1)
                                {
                                    nearestTask.Tasks.TaskStatusID = 2; // "В процессе"
                                    string towerName = nearestTask.Tasks.Towers?.TowerName ?? "Не указан";

                                    await botClient.SendMessage(
                                        chatId,
                                        $"📍 Вы прибыли.\n" +
                                        $"Объект: {towerName}\n" +
                                        $"Задача: {nearestTask.Tasks.TaskTitle}\n" +
                                        $"Расстояние до объекта: {Math.Round(nearestDistance)} м\n" +
                                        $"Статус изменен на 'В процессе'. Начат учет времени за сегодня ⏱.",
                                        cancellationToken: cancellationToken);
                                }

                                // НАЧИСЛЕНИЕ ВРЕМЕНИ (внутри сегодняшнего дня)
                                // Добавляем время, только если это не первая локация за день и интервал между пингами адекватный (меньше часа)
                                if (existingPoint != null && minutesSinceLastUpdate > 0 && minutesSinceLastUpdate < 60)
                                {
                                    // Безопасное прибавление с защитой от null в БД (?? 0)
                                    existingPoint.UserPointTime = (existingPoint.UserPointTime ?? 0) + (float)minutesSinceLastUpdate;
                                }
                            }
                        }
                    }

                    // СОХРАНЕНИЕ / ОБНОВЛЕНИЕ В БД
                    if (existingPoint != null)
                    {
                        // Если строка за сегодня уже существует — обновляем текущие координаты и время пинга
                        existingPoint.UserPointLatitude = message.Location.Latitude;
                        existingPoint.UserPointLongitude = message.Location.Longitude;
                        existingPoint.UserPointDate = DateTime.Now;
                    }
                    else
                    {
                        // Если записи за сегодня ЕЩЕ НЕТ (наступил новый день) — создаем НОВУЮ строку в таблице
                        var newPoint = new UserPoint
                        {
                            UserID = user.UserID,
                            UserPointLatitude = message.Location.Latitude,
                            UserPointLongitude = message.Location.Longitude,
                            UserPointDate = DateTime.Now,
                            UserPointTime = 0 // Начинаем отсчет минут для нового дня с нуля
                        };
                        db.UserPoint.Add(newPoint);
                    }

                    db.SaveChanges();
                }
            }
        }

        // 5. Обработчик нажатий на Inline-кнопки
        private async Task HandleCallbackQueryAsync(ITelegramBotClient botClient, CallbackQuery callbackQuery, CancellationToken cancellationToken)
        {
            long chatId = callbackQuery.Message.Chat.Id;
            string data = callbackQuery.Data;

            using (var db = new GeoTrackerDBFullEntities())
            {
                if (data.StartsWith("confirm_"))
                {
                    int taskId = int.Parse(data.Replace("confirm_", ""));
                    var task = db.Tasks.FirstOrDefault(t => t.TaskID == taskId);

                    if (task != null)
                    {
                        var inlineMarkup = new InlineKeyboardMarkup(new[]
                        {
                            new[]
                            {
                                InlineKeyboardButton.WithCallbackData("✅ Да", $"yes_{taskId}"),
                                InlineKeyboardButton.WithCallbackData("❌ Нет", $"no_{taskId}")
                            }
                        });

                        // Меняем текущее сообщение на вопрос о подтверждении
                        await botClient.EditMessageText(chatId, callbackQuery.Message.MessageId,
                            $"Вы действительно хотите закрыть задачу: <b>{task.TaskTitle}</b>?",
                            parseMode: ParseMode.Html,
                            replyMarkup: inlineMarkup,
                            cancellationToken: cancellationToken);
                    }
                }
                else if (data.StartsWith("yes_"))
                {
                    int taskId = int.Parse(data.Replace("yes_", ""));
                    var task = db.Tasks.FirstOrDefault(t => t.TaskID == taskId);

                    if (task != null)
                    {
                        task.TaskStatusID = 3; // Статус "Закрыта"
                        db.SaveChanges();

                        // Убираем кнопки и пишем об успешном закрытии
                        await botClient.EditMessageText(chatId, callbackQuery.Message.MessageId,
                            $"✅ Задача <b>{task.TaskTitle}</b> успешно закрыта.",
                            parseMode: ParseMode.Html,
                            cancellationToken: cancellationToken);
                    }
                }
                else if (data.StartsWith("no_"))
                {
                    int taskId = int.Parse(data.Replace("no_", ""));

                    // Возвращаем исходный текст об отмене
                    await botClient.EditMessageText(chatId, callbackQuery.Message.MessageId,
                        $"Действие отменено. Задача осталась активной.",
                        cancellationToken: cancellationToken);
                }
            }

            // Обязательно отвечаем Telegram, что мы обработали нажатие
            await botClient.AnswerCallbackQuery(callbackQuery.Id, cancellationToken: cancellationToken);
        }

        private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(
                    $"Ошибка Telegram Bot API:\n\n{exception}",
                    "Ошибка бота",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            });

            return Task.CompletedTask;
        }

        public void Stop()
        {
            _cts?.Cancel();
        }
    }
}