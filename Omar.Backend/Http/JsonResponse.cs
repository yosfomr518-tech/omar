using System;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;

namespace Omar.Backend.Http
{
    internal static class JsonResponse
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        public static string Escape(string value)
        {
            if (value == null) return "";
            var builder = new StringBuilder(value.Length);
            foreach (var character in value)
            {
                switch (character)
                {
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\b':
                        builder.Append("\\b");
                        break;
                    case '\f':
                        builder.Append("\\f");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (character < ' ')
                        {
                            builder.Append("\\u");
                            builder.Append(((int)character).ToString("x4"));
                        }
                        else
                        {
                            builder.Append(character);
                        }
                        break;
                }
            }
            return builder.ToString();
        }

        public static string Health(string status, string database, string version, string framework)
        {
            return Serialize(new Dictionary<string, object>
            {
                { "status", status },
                { "database", database },
                { "version", version },
                { "framework", framework }
            });
        }

        public static string Error(string error, string message)
        {
            return Serialize(new Dictionary<string, object>
            {
                { "error", error },
                { "message", message }
            });
        }

        public static string Serialize(object value)
        {
            return Serializer.Serialize(value);
        }

        public static object Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            return Serializer.DeserializeObject(json);
        }
    }
}
