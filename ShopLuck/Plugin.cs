#if MELONLOADER
using MelonLoader;
#else
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
#endif

#if MELONLOADER
[assembly: MelonInfo(typeof(ShopLuck.Plugin), "ShopLuck", ShopLuck.ModVersion.Value, "Tuchan")]
[assembly: MelonGame("Ved", "Megabonk")]
[assembly: HarmonyDontPatchAll]
#endif

namespace ShopLuck
{
#if MELONLOADER
    public sealed class Plugin : MelonMod
    {
        public override void OnInitializeMelon()
        {
            HarmonyInstance.PatchAll(typeof(Plugin).Assembly);
        }
    }
#else
    [BepInPlugin("fun.tuchan.shopluck", "ShopLuck", ModVersion.Value)]
    public sealed class Plugin : BasePlugin
    {
        public override void Load()
        {
            new Harmony("fun.tuchan.shopluck").PatchAll(typeof(Plugin).Assembly);
        }
    }
#endif
}