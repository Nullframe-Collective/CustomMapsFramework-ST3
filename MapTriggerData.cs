using System.Globalization;
using System.Text;
using System.Text.Json;

namespace CustomMapsFramework;

internal static class MapTriggerData
{
    internal const string MarkerName = "__NullframeTrigger_v1";
    internal const int MaxBytes = 16384;

    internal static TriggerSettings Read(string json)
    {
        if (string.IsNullOrEmpty(json) || json.Length > MaxBytes || Encoding.UTF8.GetByteCount(json) > MaxBytes)
        {
            throw new InvalidDataException("Missing or oversized embedded trigger data.");
        }

        TriggerSettings settings = JsonSerializer.Deserialize<TriggerSettings>(json);
        TriggerSettings.ValidateAll([settings]);
        return settings;
    }

    internal static TriggerSettings Legacy(string name, TriggerKind kind, string id)
    {
        string[] values = name.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        TriggerSettings settings = new()
        {
            Id = id,
            Type = kind.ToString()
        };
        if (kind == TriggerKind.Water)
        {
            settings.Gravity = Number(values, 0, 1f, 0f, 1000f);
            settings.Damage = Number(values, 1, 5f, 0f, 1000000f);
            settings.CoolDown = Number(values, 2, 1f, float.Epsilon, 3600f);
        }
        else if (kind == TriggerKind.Damage)
        {
            settings.Damage = Number(values, 0, 5f, 0f, 1000000f);
            settings.CoolDown = Number(values, 1, 1f, float.Epsilon, 3600f);
        }

        return settings;
    }

    private static float Number(string[] parts, int index, float fallback, float minimum, float maximum) =>
        index < parts.Length && float.TryParse(
            parts[index],
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out float value) &&
        float.IsFinite(value) && value >= minimum && value <= maximum ? value : fallback;
}
