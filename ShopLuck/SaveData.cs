using System.Text.Json;
using UnityEngine;

namespace ShopLuck
{
    internal sealed class SaveData
    {
        static readonly string _path = Path.Combine(Application.persistentDataPath, "ShopLuck", "data.json");
        static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

        internal static SaveData Current { get; private set; }
        public Dictionary<string, int> Settings { get; init; } = new();
        public Dictionary<string, int> Purchases { get; init; } = new();

        static SaveData()
        {
            try
            {
                var data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(_path));
                if (data?.Settings == null || data.Purchases == null ||
                    data.Purchases.Values.Any(level => level < 0 || level > Options.MaxLevels))
                    throw new JsonException($"Invalid ShopLuck data in {_path}.");

                Current = data;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                Current = new SaveData();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                Debug.LogWarning($"ShopLuck could not load its data. Saving and purchases are disabled. {ex.Message}");
            }
        }

        internal static bool TrySave(Dictionary<string, int> purchases = null)
        {
            if (Current == null)
                return false;

            var data = new SaveData { Purchases = purchases ?? Current.Purchases };
            foreach (var option in Options.All)
                data.Settings[option.Key] = option.Value;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(data, _json));
                File.Move(_path + ".tmp", _path, true);
                Current = data;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"ShopLuck could not save its data. {ex.Message}");
                return false;
            }
        }
    }
}