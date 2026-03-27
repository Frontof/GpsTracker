using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GpsTracker.Data.Services
{
    public static class ConfigReader
    {
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

        public static string GetBotToken()
        {
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    // Если файла нет, создаем шаблон, чтобы приложение не упало при первом запуске
                    File.WriteAllText(ConfigPath, "{ \"TelegramBot\": { \"Token\": \"\" } }");
                    return string.Empty;
                }

                string json = File.ReadAllText(ConfigPath);
                JObject config = JObject.Parse(json);
                return config["TelegramBot"]?["Token"]?.ToString() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
