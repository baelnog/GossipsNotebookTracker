using ChecklistTracker.CoreUtils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace ChecklistTracker.Config.Settings
{
    public partial class SeedSettings
    {
        public static async Task<SeedSettings> ReadFromJson(string jsonFilePath)
        {
            return await TrackerConfig.ParseJson<SeedSettings>(jsonFilePath).ConfigureAwait(false);
        }

        private static readonly Lazy<IDictionary<string, Func<SeedSettings, object?>>> SettingsByJsonName = new(() =>
        {
            var dict = new Dictionary<string, Func<SeedSettings, object?>>();

            foreach (var property in typeof(SeedSettings).GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (property.GetCustomAttribute<JsonPropertyNameAttribute>() is JsonPropertyNameAttribute propertyNameAttribute)
                {
                    if (property.PropertyType.IsEnum)
                    {
                        dict[propertyNameAttribute.Name] = settings =>
                        {
                            var value = property.GetValue(settings) as Enum;
                            return value?.GetEnumMemberName();
                        };
                    }
                    else
                    {
                        dict[propertyNameAttribute.Name] = settings => property.GetValue(settings);
                    }
                }
            }

            return dict;
        });

        public static bool ContainsKey(string key)
        {
            return SettingsByJsonName.Value.ContainsKey(key);
        }

        public bool IsEnabled(string key)
        {
            return SettingsByJsonName.Value[key].Invoke(this) is bool enabled && enabled;
        }

        public bool IsSettingEqual(string key, string value)
        {
            var setting = SettingsByJsonName.Value[key].Invoke(this);

            if (setting is Enum enumSetting)
            {
                return enumSetting.GetEnumMemberName() == value;
            }

            return setting?.ToString() == value;
        }

        public T? GetSetting<T>(string key)
        {
            return (T?)SettingsByJsonName.Value[key].Invoke(this);
        }

        public bool SettingHas(string key, string value)
        {
            var setting = SettingsByJsonName.Value[key].Invoke(this) as IEnumerable;
            var type = setting!.GetType().GetGenericArguments()[0];
            if (type.IsEnum)
            {
                return setting
                    .Cast<Enum>()
                    .Any(eValue => eValue.GetEnumMemberName() == value);
            }
            return ((ISet<string>)setting).Contains(value);
        }
    }
}
