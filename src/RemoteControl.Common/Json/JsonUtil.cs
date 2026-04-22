using System;
using System.Web.Script.Serialization;

namespace RemoteControl.Common.Json
{
    public static class JsonUtil
    {
        private const int MaxJsonBytes = 8 * 1024 * 1024;

        public static string Serialize(object value)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = MaxJsonBytes;
            return serializer.Serialize(value);
        }

        public static T Deserialize<T>(string json)
        {
            if (string.IsNullOrEmpty(json)) return default(T);

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = MaxJsonBytes;
            try
            {
                return serializer.Deserialize<T>(json);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                throw new FormatException("Invalid JSON payload.", ex);
            }
        }
    }
}
