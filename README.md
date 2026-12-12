# FEATHERLINE

一款以预判、跑位、击球时机和落点为核心的 Windows 羽毛球单打游戏。玩家用三种基本击球打完整场比赛，再逐渐掌握假动作和节奏变化。

## 第一次试玩

打开 `Builds/Unity/FEATHERLINE.exe` 进入 Unity 三维球场，按 Tab 切换底线与侧面视角。也可以打开 `Builds/FlightLab/FEATHERLINE.exe` 使用中文 Windows 观察器比较同一套物理计算。当前只练一拍，击球起点固定。人物、正式场馆和完整比赛在后续版本加入。

1. 按 1 选高远球，把鼠标移到对面后场，单击左键发射。
2. 按 2 选吊球，瞄准对方前场。观察过网高度和实际落点。
3. 按 3 选杀球，分别尝试瞄准网前和中后场。目标太靠近球网时，陡峭的出球角度会导致下网。
4. 滚动滚轮调整力度，按空格重打同一拍，S 切换慢放。Windows 观察器还支持 ↑ ↓ 调整力度，R 回到默认设置。

## 重建三维球场

用 Unity 6000.3.30f1 打开 `Game`，打开 `Assets/Featherline/FlightCourt.unity` 后进入播放模式。选用菜单 FEATHERLINE → Build Windows flight court 构建 Windows 程序。运行时会在场景内创建球网、场地、相机和光源。分发程序时需保留整个 Builds/Unity 目录的配套文件。

v0.1 使用内置渲染管线验证几何、球路和移动盘上的构建流程。后续再将正式球馆迁入 URP。测试场的键位仅用于比较三种轨迹，正式对打的键位见击球设计。

## 设计与验收

| 想了解的内容 | 文档 |
|---|---|
| 游戏体验、品牌、制作范围 | [游戏设计](Docs/GDD.md) |
| 操作、辅助、发力、比赛规则 | [击球与比赛](Docs/GAMEPLAY.md) |
| 技术选择、依赖和存档 | [技术设计](Docs/TDD.md) |
| 飞行方程、碰网、边线判定 | [物理](Docs/PHYSICS.md) |
| 电脑的观察、战术和难度 | [AI](Docs/AI.md) |
| 校队选拔到国际赛场 | [生涯](Docs/CAREER.md) |
| 界面、角色、场馆和声音 | [美术与声音](Docs/ART_DIRECTION.md) |
| 工具和素材预算 | [素材台账](Docs/ASSETS.md) |
| 制作顺序与试玩节点 | [路线图](Docs/ROADMAP.md) |
| 怎样确认功能真的可用 | [验收清单](Docs/ACCEPTANCE.md) |

## 本地复现

在 Windows 上使用系统 .NET Framework 4.x 的 64 位 C# 编译器和 Node.js 22 或更高版本。提供 pnpm 入口以统一测试及构建命令，脚本不下载第三方包。在 PowerShell 7 中运行

```powershell
pnpm test -- Tests && pnpm build
```

也可以直接运行 `node Tools/build.mjs test Tests` 和 `node Tools/build.mjs build`。Windows 版测试场不需要安装 Unity。共享物理代码在 `Game/Assets/Featherline/Core`，Windows 界面在 `FlightLab`。正式 Unity 工程的首次导入与构建单独验收。
