using GpsTracker.Data.ContextDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot.Types;
using Telegram.Bot;

namespace GpsTracker.Data.TBot
{
    internal class TelegramBotService
    {
        private ITelegramBotClient _botClient;
        private CancellationTokenSource _botCts;
        private readonly Action<double, double, string> _onLocationReceived;
        private readonly Action<string> _onError;

        // Конструктор принимает действия, которые нужно выполнить в UI при получении данных
        public TelegramBotService(Action<double, double, string> onLocationReceived, Action<string> onError)
        {
            _onLocationReceived = onLocationReceived;
            _onError = onError;
        }

        public void Start(string token)
        {
            _botCts = new CancellationTokenSource();
            _botClient = new TelegramBotClient(token);

            _botClient.StartReceiving(HandleUpdateAsync, HandleErrorAsync, null, _botCts.Token);
        }

        public void Stop()
        {
            _botCts?.Cancel();
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            try
            {
                var message = update.Message ?? update.EditedMessage;
                if (message?.Location == null) return;

                double lat = message.Location.Latitude;
                double lon = message.Location.Longitude;
                string user = message.Chat.Username ?? message.Chat.FirstName ?? "User";

                // Работа с БД
                await Task.Run(() =>
                {
                    lock (ConnectObject.GetConnect())
                    {
                        var db = ConnectObject.GetConnect();
                        var entry = new UserLocations
                        {
                            UserId = message.Chat.Id,
                            UserName = user,
                            Latitude = lat,
                            Longitude = lon,
                            Timestamp = DateTime.Now
                        };

                        db.UserLocations.Add(entry);
                        db.SaveChanges();
                    }
                });

                // Вызываем действие для обновления интерфейса
                _onLocationReceived?.Invoke(lat, lon, user);
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                _onError?.Invoke(realError);
            }
        }

        private async Task HandleErrorAsync(ITelegramBotClient bot, Exception ex, CancellationToken ct)
        {
            System.Diagnostics.Debug.WriteLine("Ошибка бота: " + ex.Message);
            await Task.CompletedTask;
        }
    }
}
