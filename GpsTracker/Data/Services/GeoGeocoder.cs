using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace GpsTracker.Data.Services
{
    public static class GeoGeocoder
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        public static async Task<string> GetAddressFromCoordsAsync(double latitude, double longitude)
        {
            try
            {
                string url = $"https://nominatim.openstreetmap.org/reverse?format=json&lat={latitude.ToString().Replace(',', '.')}&lon={longitude.ToString().Replace(',', '.')}&addressdetails=1";

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("User-Agent", "GpsTrackerBot_AcademicProject");

                var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                    return "Не удалось определить адрес";

                string jsonResult = await response.Content.ReadAsStringAsync();
                JObject json = JObject.Parse(jsonResult);

                var addressObj = json["address"];
                if (addressObj != null)
                {
                    // 1. Регион и Город
                    string state = addressObj["state"]?.ToString();
                    string city = addressObj["city"]?.ToString()
                                  ?? addressObj["town"]?.ToString()
                                  ?? addressObj["village"]?.ToString()
                                  ?? addressObj["municipality"]?.ToString();

                    // 2. Ищем улицу или грунтовую дорогу
                    string road = addressObj["road"]?.ToString()
                                  ?? addressObj["path"]?.ToString();

                    // 3. Fallback: если улицы нет, ищем ближайший локальный ориентир (СНТ, Промзона, Микрорайон)
                    string localArea = addressObj["suburb"]?.ToString()
                                       ?? addressObj["industrial"]?.ToString()
                                       ?? addressObj["allotments"]?.ToString()
                                       ?? addressObj["neighbourhood"]?.ToString()
                                       ?? addressObj["hamlet"]?.ToString();

                    string houseNumber = addressObj["house_number"]?.ToString();

                    var addressParts = new List<string>();

                    if (!string.IsNullOrEmpty(state))
                        addressParts.Add(state);

                    // Чтобы не писало "Нижний Новгород, Нижний Новгород"
                    if (!string.IsNullOrEmpty(city) && city != state)
                        addressParts.Add(city);

                    if (!string.IsNullOrEmpty(road))
                    {
                        string streetWithHouse = road;
                        if (!string.IsNullOrEmpty(houseNumber))
                        {
                            streetWithHouse += $", {houseNumber}";
                        }
                        addressParts.Add(streetWithHouse);
                    }
                    else if (!string.IsNullOrEmpty(localArea))
                    {
                        // Если улицы нет, подставляем найденный ориентир
                        addressParts.Add(localArea);
                    }

                    if (addressParts.Count > 0)
                    {
                        return string.Join(", ", addressParts);
                    }
                }

                return json["display_name"] != null ? json["display_name"].ToString() : "Адрес не найден";
            }
            catch (Exception)
            {
                return "Ошибка при парсинге адреса";
            }
        }
    }
}
