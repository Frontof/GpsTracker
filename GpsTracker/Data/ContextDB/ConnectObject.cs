using GpsTracker.Data.ContextDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GpsTracker.Data
{
    public static class ConnectObject
    {
        private static GeoTrackerDBFullEntities s_connect;

        public static GeoTrackerDBFullEntities GetConnect()
        {
            if (s_connect == null)
                s_connect = new GeoTrackerDBFullEntities();

            return s_connect;
        }
    }
}
