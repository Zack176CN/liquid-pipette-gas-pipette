# Liquid Pipette + Gas Pipette

**English** · [简体中文](README.md) · [Subscribe on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3857569761&l=english)

Move a measured amount of liquid or gas between cells in *Oxygen Not Included*. For example, use the red pipette to add 1 g of water to a liquid lock, or use the blue one to move a trace of oxygen.

## Install and choose a language

Subscribe on Steam, enable **Liquid Pipette + Gas Pipette** in the Mods menu and restart the game when prompted. Disable the two older pipette mods and any local copy of this mod to avoid duplicate buttons. Version 1.0.2 works with the standard launcher and with Moono and SimDLL_Rust together. Both are optional.

The mod follows the game's language setting. Chinese uses Simplified Chinese text. English and all other languages use English. Change the language in the game and follow its restart prompt. The toolbar, key bindings, amount panel and transfer messages all follow this setting. Element names come from the game.

## Use the pipettes

| Tool | Toolbar icon | Default | Range per drag |
| --- | --- | ---: | ---: |
| Liquid Pipette | Red bulb and water drop | 30 g | 1 g to 10 kg |
| Gas Pipette | Blue bulb and puff of gas | 10 μg | 1 μg to 5 kg |

1. Select a pipette in the bottom-right toolbar. You can also assign a shortcut to each tool in the game's key bindings. Both start unbound.
2. Enter an amount, use the + or − button, drag the slider or choose a preset. Changes take effect immediately. Switch between μg, mg, g and kg without changing the amount. Each pipette remembers its own amount and unit in the colony save.
3. Hold the left mouse button in the source cell, drag to the destination and release. Nothing leaves the source until you release. Drag back to the source and release to cancel. Press Esc or right-click to exit.

The smallest input step is 1 μg. The tool's minimum still applies, so the liquid pipette cannot be set below 1 g. If the source contains less than the requested amount, the pipette takes what's left. An invalid edit restores the previous amount.

## Where the material goes

Use revealed cells on the active asteroid. You can draw from or drop into a cell with an ordinary building, such as a ladder. The pipette moves the contents of the cell and leaves the building and its inventory alone. Natural solids, solid tiles, mesh tiles, airflow tiles and closed doors block transfers.

- **Vacuum.** The transferred material keeps its temperature and carries its share of the germs.
- **Same element.** Masses add up. The new temperature is a mass-weighted average. Germs move in proportion to the amount transferred. If both cells contain germs of different types, the transfer is cancelled.
- **Different element.** The tool looks for the nearest revealed, connected cell that can take the entire displaced amount. It checks up, left, right and down, without crossing walls or cutting diagonally through corners. A vacuum, a compatible cell of the same element, or the newly emptied source can receive the material.
- **No room.** The pipette replaces the destination's contents. **The displaced material and its germs are lost.** “Forced Replacement” appears once at the destination after the transfer succeeds. There is no advance warning or confirmation dialog.

The game briefly pauses to check and apply the transfer, then resumes if it was running. The pipette cancels the transfer if a tile blocks the destination before the change is applied.

## Small amounts and saved games

The simulation stores mass in kilograms using single-precision numbers. The tooltip may look unchanged after a transfer of a few micrograms. The mod saves rounding remainders by cell and element and includes them in later transfers. This fraction stays with the original cell and does not diffuse or exchange heat. Back up the colony before disabling the mod. Saving without it can discard these fractions and the pipette settings.

## Source files

| File | Purpose |
| --- | --- |
| [Entry.cs](src/Entry.cs) | Reads the game language and registers both key bindings through PLib. |
| [PipetteText.cs](src/PipetteText.cs) | Selects English or Simplified Chinese and supplies the interface text. |
| [PipetteTool.cs](src/PipetteTool.cs) | Adds toolbar buttons, loads icons and handles drag-and-drop input. |
| [DosePanel.cs](src/DosePanel.cs) | Handles the amount field, slider, presets and unit conversion. |
| [Transfer.cs](src/Transfer.cs) | Calculates mass, temperature, germs and rounding remainders. |
| [ColonyState.cs](src/ColonyState.cs) | Checks cells, finds room for displaced material, verifies writes and saves settings. |

## Compile the source

For a compile check on Windows, use PowerShell 7, the .NET SDK, your own copy of the game's managed assemblies and [PLib 4.26.0](https://www.nuget.org/packages/PLib/4.26.0). The Workshop build uses the assemblies from U60-766861.

Set `ONI_MANAGED` to the game's `OxygenNotIncluded_Data\Managed` directory and `PLIB_DLL` to `lib\netstandard2.1\PLib.dll` inside the extracted PLib package. Run the following in the repository root.

```powershell
$sdk = dotnet --list-sdks | Select-Object -Last 1
if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw 'No .NET SDK found' }
$csc = Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$names = 'mscorlib','System','System.Core','System.Runtime','netstandard',
    'Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony','UnityEngine',
    'UnityEngine.CoreModule','UnityEngine.UI','UnityEngine.UIModule',
    'UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule',
    'Unity.TextMeshPro','UnityEngine.ImageConversionModule',
    'UnityEngine.IMGUIModule','UnityEngine.AudioModule','UnityEngine.Physics2DModule'
$refs = $names | ForEach-Object { "/r:$env:ONI_MANAGED/$_.dll" }
$files = (Get-ChildItem -LiteralPath ./src -Filter '*.cs' -File).FullName
dotnet $csc /noconfig /nostdlib+ /target:library /langversion:9 /out:PrecisionPipette.dll @refs "/r:$env:PLIB_DLL" @files
if ($LASTEXITCODE) { throw 'Compilation failed' }
```

This produces `PrecisionPipette.dll` for a compile check. The Workshop package also merges PLib, embeds the two icons and includes the game's mod metadata. The repository contains only the source, documentation and license. If the embedded icons are missing, `Icon.Fallback` draws replacements.

## Credits

The drag controls were inspired by the original tools.

- [Pipette](https://steamcommunity.com/sharedfiles/filedetails/?id=2630036712) by [Z.](https://steamcommunity.com/id/zhangzhonglai/myworkshopfiles/?appid=457140)
- [Gas Pipette](https://steamcommunity.com/sharedfiles/filedetails/?id=2873888171) by [tyrian](https://steamcommunity.com/profiles/76561198037403104/myworkshopfiles/?appid=457140)

Key bindings use Peter Han's [PLib](https://github.com/peterhaneve/ONIMods/tree/master/PLib).

## License

Copyright © 2026 Zack176CN. The source is available under the [MIT License](LICENSE). Keep the copyright and permission notices with copies or substantial portions of the software. PLib retains its own copyright and license notices.
