using Newtonsoft.Json;

namespace DeMaria.OsManager.Infra
{
    public static class JsonHelper
    {
        public static string Serialize(object value)
        {
            return JsonConvert.SerializeObject(value, Formatting.Indented);
        }
    }
}
