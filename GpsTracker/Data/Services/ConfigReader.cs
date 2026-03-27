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
        // Динамический поиск файла в папке запуска
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

        public static string GetBotToken()
        {
            try
            {
                // Проверяем физическое наличие файла в папке bin/Debug (или bin/Release)
                if (!File.Exists(ConfigPath))
                {
                    // Если файла нет, возвращаем пустую строку, чтобы вызвать предупреждение в UI
                    return string.Empty;
                }

                string json = File.ReadAllText(ConfigPath);
                JObject config = JObject.Parse(json);

                // Извлекаем токен
                return config["TelegramBot"]?["Token"]?.ToString() ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}
