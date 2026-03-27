using GMap.NET.WindowsPresentation;
using GMap.NET;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace GpsTracker.Data.Services
{
    public static class GeoMath
    {
        // Расчет расстояния по формуле Haversine (в метрах)
        public static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            var R = 6371e3; // Радиус Земли
            var phi1 = lat1 * Math.PI / 180;
            var phi2 = lat2 * Math.PI / 180;
            var deltaPhi = (lat2 - lat1) * Math.PI / 180;
            var deltaLambda = (lon2 - lon1) * Math.PI / 180;

            var a = Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2) +
                    Math.Cos(phi1) * Math.Cos(phi2) *
                    Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return R * c;
        }

        // Создание визуального радиуса на карте
        public static GMapPolygon CreateCircle(double lat, double lon, double radiusMeters, Color color)
        {
            List<PointLatLng> points = new List<PointLatLng>();
            int segments = 50;
            for (int i = 0; i < segments; i++)
            {
                double angle = i * Math.PI * 2 / segments;
                double dx = radiusMeters * Math.Cos(angle);
                double dy = radiusMeters * Math.Sin(angle);

                double newLat = lat + (dy / 111320.0);
                double newLon = lon + (dx / (111320.0 * Math.Cos(lat * Math.PI / 180.0)));
                points.Add(new PointLatLng(newLat, newLon));
            }

            return new GMapPolygon(points)
            {
                Shape = new System.Windows.Shapes.Path
                {
                    Fill = new SolidColorBrush(color),
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = 1
                }
            };
        }
    }
}
