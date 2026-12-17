# Liquid Pipette + Gas Pipette

**简体中文** · [English](README_EN.md) · [在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3857569761&l=schinese)

在《缺氧》里做液封时，可以用红色的移液管补 1 g 水。想移走一小撮氧气，就用蓝色的移气管。

## 安装和语言

订阅后，在游戏的模组列表里启用 **Liquid Pipette + Gas Pipette**，按提示重启。请停用旧版移液管、移气管和本模组的本地副本，以免工具重复。1.0.2 支持原版启动，也能和 Moono、SimDLL_Rust 一起使用。两者都可以不装。

游戏选择中文时，工具栏、按键设置、抽取量面板和操作提示显示简体中文。选择英文或其他语言时，这些文字都显示英文。切换游戏语言后，按游戏提示重启即可。元素名称沿用游戏的翻译。

## 使用方法

| 工具 | 图标 | 初始抽取量 | 每次可移动的量 |
| --- | --- | ---: | ---: |
| 移液管 | 红色胶头和水滴 | 30 g | 1 g 至 10 kg |
| 移气管 | 氧气蓝胶头和气团 | 10 μg | 1 μg 至 5 kg |

1. 在右下角工具栏选择一支滴管。两支滴管默认都没有快捷键，可以在游戏的按键设置里分别绑定。
2. 输入数字、点击加减号、拖动滑块或选用预设，改完立即生效。切换 μg、mg、g、kg 时，面板会自动换算。两支滴管的抽取量和单位分别保存在殖民地存档里。
3. 在源格按住鼠标左键，拖到目标格后松开。松开前不会扣量。拖回源格松开可以取消。按 Esc 或点右键退出工具。

输入的最小步长为 1 μg，移液管的下限仍是 1 g。源格里剩得不够，就只取剩下的量。输入无效时，面板会恢复上次的数值。

## 放置规则

在当前小行星已揭开的格子里，可以从梯子等普通建筑所在的格子取出物质，也可以往里面放。建筑和库存保持原样。天然固体、地砖、网格砖、透气砖和关闭的门会挡住滴管。

- **真空**　移入的物质保留原来的温度，病菌按转移比例分配。
- **同种物质**　质量相加，温度按质量加权，病菌按比例转移。如果两格都有病菌且菌种不同，操作会取消。
- **不同物质**　滴管从落点沿上下左右查找最近能容纳全部原物质的格子。真空格、能接收原物质的同种物质格，以及这次刚抽空的源格都可以。搜索只经过已揭开的连通格，不穿墙，也不斜穿墙角。
- **无处可放**　滴管会强制替换目标格，**原物质及其病菌会消失**。替换成功后，落点会飘出一次「触发强制替换」。松手前没有替换提示，也无需确认。

游戏会短暂暂停，等滴管核对并完成移动后再恢复运行。若提交前有方块挡住落点，移动会取消。

## 微克精度和存档

游戏网格用单精度浮点数记录千克。移动几微克后，悬浮提示里的数值可能看不出变化。模组把网格精度无法表示的余量按格子和元素分别存档，后续操作时再计入。这部分质量留在原格，不参与扩散和换热。停用模组前请备份存档，避免再次保存时丢失余量和设置。

## 源码导读

| 文件 | 作用 |
| --- | --- |
| [Entry.cs](src/Entry.cs) | 读取游戏语言，通过 PLib 注册两支滴管的快捷键 |
| [PipetteText.cs](src/PipetteText.cs) | 按游戏语言选择简体中文或英文，提供界面文字和操作提示 |
| [PipetteTool.cs](src/PipetteTool.cs) | 注册工具栏按钮，加载图标，处理拖放操作 |
| [DosePanel.cs](src/DosePanel.cs) | 处理数值输入、滑块、预设和单位换算 |
| [Transfer.cs](src/Transfer.cs) | 计算质量、温度、病菌和舍入余量 |
| [ColonyState.cs](src/ColonyState.cs) | 检查格子占用，为原物质寻找去处，核对模拟结果，保存设置 |

## 编译源码

仓库收录六个 C# 文件、中英文说明和许可证。玩家可直接从创意工坊订阅模组。要单独编译源码，请准备 Windows、PowerShell 7、.NET SDK 和本机《缺氧》的程序集。工坊版使用 U60-766861 的程序集，以及 [PLib 4.26.0](https://www.nuget.org/packages/PLib/4.26.0)。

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
