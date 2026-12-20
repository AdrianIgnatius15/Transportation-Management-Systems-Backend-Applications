using System.ComponentModel;
using System.Reflection;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Utilities
{
    public static class EnumExtension
    {
        public static T ParseFromDescription<T>(string value) where T : struct, Enum
        {
            foreach (FieldInfo field in typeof(T).GetFields())
            {
                if (string.Equals(field.Name, value, StringComparison.OrdinalIgnoreCase))
                {
                    return (T)field.GetValue(null)!;
                }
            }

            throw new ArgumentException($"No matching enum value found for '{value}' in {typeof(T).Name}.");
        }
    }
}