# Liquid Pipette + Gas Pipette

《缺氧》移液管与移气管模组，版本 1.0.0。选中右下角的滴管，在源格按住鼠标左键，拖到目标格松开。拖回原格松开可取消。抽取量可以在游戏内随时调整，两支滴管分别记住上次的数值和单位。

[在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3857569761&l=schinese) · [English instructions](https://steamcommunity.com/sharedfiles/filedetails/?id=3857569761&l=english)

| 工具 | 默认抽取量 | 每次可移动的量 |
| --- | ---: | ---: |
| 移液管 | 30 g | 1 g 至 10 kg |
| 移气管 | 10 μg | 1 μg 至 5 kg |

目标格须为真空或含有完全相同的物质。地砖、网格砖、透气砖和门占用的格子不能取放。叠加时按质量加权计算温度，按比例转移病菌。两格的菌种不同且都有病菌时，操作会取消。

## 源码导读

| 文件 | 作用 |
| --- | --- |
| [Entry.cs](src/Entry.cs) | 加载模组，通过 PLib 注册两个工具的按键操作 |
| [PipetteTool.cs](src/PipetteTool.cs) | 注册工具栏按钮，处理拖放、落点提示和图标加载 |
| [DosePanel.cs](src/DosePanel.cs) | 显示简体中文面板，处理数值输入、滑块、预设与单位切换 |
| [Transfer.cs](src/Transfer.cs) | 换算单位，计算两格的质量、温度和病菌变化 |
| [ColonyState.cs](src/ColonyState.cs) | 检查格子占用，提交并核对模拟结果，保存抽取设置和质量余量 |

游戏网格用单精度浮点数表示千克，移动 1 μg 时，悬浮提示可能看不出变化。模组把网格精度无法表示的余量按格子和元素分别存档，后续操作时再计入。这部分质量不参与扩散或换热。停用模组前请备份存档，避免再次保存时丢失余量和设置。

## 编译源码

仓库只收录上述五个 C# 文件和本说明。玩家可直接从创意工坊订阅模组。要单独编译源码，请准备 Windows、PowerShell 7、.NET SDK 和本机《缺氧》的程序集。工坊版使用 U60-766861 的程序集，以及 [PLib 4.26.0](https://www.nuget.org/packages/PLib/4.26.0)。

将环境变量 `ONI_MANAGED` 指向游戏目录下的 `OxygenNotIncluded_Data\Managed`，将 `PLIB_DLL` 指向解压 PLib 包后得到的 `lib\netstandard2.1\PLib.dll`。在仓库根目录运行以下命令即可检查编译。

```powershell
$sdk = dotnet --list-sdks | Select-Object -Last 1
if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw '找不到 .NET SDK' }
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
if ($LASTEXITCODE) { throw '编译失败' }
```

该命令只编译代码。工坊安装包还合并了 PLib，嵌入两张工具图标，并附带游戏所需的模组元数据。仓库中没有这些文件。缺少图标资源时，`Icon.Fallback` 会绘制备用图标。

## 原作与致谢

左键拖放的操作方式参考了两位作者的作品。

- [Pipette（移液管）](https://steamcommunity.com/sharedfiles/filedetails/?id=2630036712) · [Z. 的创意工坊](https://steamcommunity.com/id/zhangzhonglai/myworkshopfiles/?appid=457140)
- [移气管](https://steamcommunity.com/sharedfiles/filedetails/?id=2873888171) · [tyrian 的创意工坊](https://steamcommunity.com/profiles/76561198037403104/myworkshopfiles/?appid=457140)

按键注册使用 Peter Han 的 [PLib](https://github.com/peterhaneve/ONIMods/tree/master/PLib)。
