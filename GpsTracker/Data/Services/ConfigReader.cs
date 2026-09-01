using Newtonsoft.Json;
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
                    return string.Empty;
                }

                string json = File.ReadAllText(ConfigPath);
                JObject config = JObject.Parse(json);

                return config["TelegramBot"]?["Token"]?.ToString() ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public static void SaveBotToken(string token)
        {
            JObject config;

            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                config = string.IsNullOrWhiteSpace(json) ? new JObject() : JObject.Parse(json);
            }
            else
            {
                config = new JObject();
            }

            // Приведение через 'as' для полной совместимости с C# 7.3
            JObject botSection = config["TelegramBot"] as JObject;
            if (botSection == null)
            {
                botSection = new JObject();
                config["TelegramBot"] = botSection;
            }

            botSection["Token"] = token;

            File.WriteAllText(ConfigPath, config.ToString(Formatting.Indented));
        }
    }
}
