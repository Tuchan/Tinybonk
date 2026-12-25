# ShopLuck

Spend silver to increase your starting Luck in Megabonk. Made for [keisre on the Megabonk Discord Server](https://discord.com/channels/1316701502584393738/1421144968050774136/1585561067591831553).

Complete 45 quests to unlock this upgrade alongside Weapon Slot 2. By default, each of the 20 upgrades adds 3 percentage points of Luck, up to +60%.

## Screenshots

![Unlocks Tab](screenshots/shopluck-1.png)

![Settings Tab](screenshots/shopluck-2.png)

## Install

> [!NOTE]
> You can install this mod easily through [Thunderstore](https://thunderstore.io/c/megabonk/p/Tuchan/ShopLuck/) using r2modman or similar. Just search for `ShopLuck`.

Put the `.dll` in the correct spot after installing a supported mod loader.

| Loader                                                 | DLL path                                                  |
| ------------------------------------------------------ | --------------------------------------------------------- |
| [MelonLoader](https://github.com/LavaGang/MelonLoader) | `Mods/ShopLuck-MelonLoader-<version>.dll`                 |
| [BepInEx IL2CPP](https://github.com/bepinex/bepinex)   | `BepInEx/plugins/ShopLuck/ShopLuck-BepInEx-<version>.dll` |

## Configure

Go to `Settings > Other > Shop Luck` to adjust the level count, maximum bonus, starting price, extra silver and price growth.

If you bought Luck upgrades before, you need to sell them before you can change these settings again. This is done mainly so that you don't lose silver in a stupid way.

The default prices start at 6 silver, with 6 extra silver per level and 15% growth. All 20 upgrades cost 1,753 silver in total.

## Build

Use a .NET SDK with the .NET 6 targeting pack. Run the game once with your loader, then run the matching command from this folder with your Megabonk path.

```sh
dotnet build -c Release -p:Loader=MelonLoader -p:GamePath="path/to/Megabonk"
dotnet build -c Release -p:Loader=BepInEx -p:GamePath="path/to/Megabonk"
```

Each build creates `bin/<Loader>/Release/ShopLuck-<Loader>-<version>.dll`.
