using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace GpsTracker.Data.Services
{
    public class MapObjectViewModel
    {
        public string Name { get; set; }
        public double Lat { get; set; }
        public double Lon { get; set; }
        public Brush StatusColor { get; set; }

        public MapObjectViewModel(string name, double lat, double lon, Brush statusColor)
        {
            Name = name;
            Lat = lat;
            Lon = lon;
            StatusColor = statusColor;
        }
    }
}
