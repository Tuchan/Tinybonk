#if MELONLOADER
using Il2Cpp;
using Il2CppAssets.Scripts.Saves___Serialization.SaveFiles;
#else
using Assets.Scripts.Saves___Serialization.SaveFiles;
#endif

namespace ShopLuck
{
    internal sealed class Purchases
    {
        static Purchases _current;
        readonly ProgressionSaveFile _owner;
        readonly string _profile;

        internal int Level { get; private set; }

        Purchases(ProgressionSaveFile owner, string profile)
        {
            _owner = owner;
            _profile = profile;
            Level = SaveData.Current.Purchases.GetValueOrDefault(profile);
        }

        internal static Purchases GetCurrent()
        {
            var saves = SaveManager.Instance;
            if (saves == null || !SaveManager.loaded || saves.usingNoSave)
                return null;

            var progression = saves.progression;
            if (progression == null || SaveData.Current == null)
                return null;

            if (_current == null || _current._owner.Pointer != progression.Pointer)
            {
                var profile = Path.GetFileName(Path.GetDirectoryName(saves.GetProgressionPath()));
                if (string.IsNullOrEmpty(profile))
                    return null;

                _current = new Purchases(progression, profile);
            }
            return _current;
        }

        internal bool TryBuy(ProgressionSaveFile buyer, int price)
        {
            if (buyer.Pointer != _owner.Pointer || Level >= Options.Levels.Value || price < 1 || buyer.silver < price)
                return false;

            if (!TrySaveLevel(Level + 1))
                return false;

            buyer.RemoveSilver(price);
            return true;
        }

        internal bool TryRefund(ProgressionSaveFile buyer, int price)
        {
            if (buyer.Pointer != _owner.Pointer || Level == 0 || price < 1 || buyer.silver > int.MaxValue - price)
                return false;

            if (!TrySaveLevel(Level - 1))
                return false;

            buyer.AddSilver(price);
            return true;
        }

        bool TrySaveLevel(int level)
        {
            var purchases = new Dictionary<string, int>(SaveData.Current.Purchases)
            {
                [_profile] = level
            };
            if (!SaveData.TrySave(purchases))
                return false;

            Level = level;
            return true;
        }
    }
}