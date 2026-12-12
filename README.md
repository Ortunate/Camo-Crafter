# Camo Crafter / 涂装匠

Camo Crafter is a community mod for *Probably Stolen*. It adds finishes to eligible inventory items and a coating workshop with customer orders, paint production and wholesale sales. It records workshop progress in the player's shop save.

## Build the two assemblies

Use a .NET SDK with .NET Standard 2.1 support and a licensed Windows installation of *Probably Stolen*. From this directory in PowerShell, set `GameDir` to the folder containing `Probably Stolen_Data`.

```powershell
dotnet build src/CsSkin.Mod/CsSkin.Mod.csproj -c Release -m:1 '-p:GameDir=C:\Games\Probably Stolen'
```

`CsSkin.Mod.dll` and `CsSkin.Core.dll` appear under `src/CsSkin.Mod/bin/Release/netstandard2.1/`. The matching mod distribution provides the manifest, workshop textures and language files. The source snapshot targets Windows game version 1.0.1.5 (Steam build 27316719).

## Localization

The [localization sources](package/Localization) contain the French, Japanese and Simplified Chinese tables corrected in `0.2.0-alpha.locale101` for the game's space station setting. The [Workshop distribution](https://steamcommunity.com/sharedfiles/filedetails/?id=3854741107) includes all eight languages.

## Copyright

Copyright © 2026 Camo Crafter contributors. The project name identifies this community mod. Probably Stolen, its game assets, and the third-party libraries used at build time belong to their respective owners.
