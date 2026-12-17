# Liquid Pipette + Gas Pipette

《缺氧》移液管与移气管模组，版本 1.0.1。选中右下角的滴管，在源格按住鼠标左键，拖到目标格松开。拖回原格松开可取消。抽取量可以在游戏内随时调整，两支滴管分别记住上次的数值和单位。

[在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3857569761&l=schinese) · [English instructions](https://steamcommunity.com/sharedfiles/filedetails/?id=3857569761&l=english)

| 工具 | 默认抽取量 | 每次可移动的量 |
| --- | ---: | ---: |
| 移液管 | 30 g | 1 g 至 10 kg |
| 移气管 | 10 μg | 1 μg 至 5 kg |

可以在气体、液体或普通建筑所在的格子里取放。滴管只移动格内的物质，不改变建筑及其库存。天然固体、地砖、网格砖、透气砖和关闭的门会挡住滴管。

同种物质直接叠加，温度按质量加权，病菌按比例转移。叠加时若双方都携带病菌且菌种不同，操作会取消。

如果落点已有不同物质，滴管会沿上下左右连通的已揭开格子寻找最近的去处，优先按距离选择真空或能接收原物质的同种物质格。刚被抽空的源格也可以接收原物质。搜索不会穿墙或斜穿墙角。

**整个连通区域都无处可放时，滴管会直接替换目标格。** 原物质及其病菌会消失。替换成功后，落点会飘出一次「触发强制替换」。松手前没有替换提示，也无需确认。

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

仓库收录五个 C# 文件、本说明和许可证。玩家可直接从创意工坊订阅模组。要单独编译源码，请准备 Windows、PowerShell 7、.NET SDK 和本机《缺氧》的程序集。工坊版使用 U60-766861 的程序集，以及 [PLib 4.26.0](https://www.nuget.org/packages/PLib/4.26.0)。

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

## 许可证

模组源码采用 [MIT 许可证](LICENSE)，版权署名为 Zack176CN。分发本软件或其重要部分时，请保留版权声明及许可声明。PLib 保留 Peter Han 的版权和许可声明。
