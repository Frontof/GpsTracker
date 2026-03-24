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
        private static GeoTrackerDBEntities s_connect;

        public static GeoTrackerDBEntities GetConnect()
        {
            if (s_connect == null)
                s_connect = new GeoTrackerDBEntities();

            return s_connect;
        }
    }
}
