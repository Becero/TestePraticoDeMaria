using System.Configuration;

namespace DeMaria.OsManager.Infra
{
    public static class AppSettings
    {
        public static string GetConnectionString()
        {
            return ConfigurationManager.ConnectionStrings["OsManagerDb"].ConnectionString;
        }

        public static string GetLogDirectory()
        {
            return ConfigurationManager.AppSettings["LogDirectory"] ?? "logs";
        }
    }
}
