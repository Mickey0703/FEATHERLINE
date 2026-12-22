# Prism 原生画质验证

本地工程以 b715b32 为基础，保留 v0.6 发布之后的 14 个已修改或未跟踪文件。所有测试都使用这份工作区，未替换 Arc 构建。

## 运行与对比

- 使用 Unity 6000.3.30f1 的 Featherline.Editor.BuildCourt.Windows 执行构建。传入 `-nativeCourt` 时输出到 `Builds/Prism`，原构建入口仍输出到 Arc。
- `FEATHERLINE.exe --native-quality --centre-court` 启用精细档和 3200×2000 无边框全屏，直接播放回合。按 Enter 转入单打。常规启动沿用保存的设置。
- `Builds/PrismCompare.html` 使用 PrismBaseline 与 PrismChecks 两组同机位截图。两组均使用 100% 渲染比例与 4× MSAA。新版在精细档启用全分辨率屏幕空间环境光遮蔽和第二组投影。三个档位共用线性光照、材质及肢体网格。
- `--native-film` 将 60 帧每秒的演示导出到 Builds/PrismFrames。合成视频使用 Resources/FinalPoint.wav，不以离线视频的帧率推断游戏速度。

## 本机结果

RTX 5060 Laptop GPU，Direct3D 12。下表为 3200×2000 精细档的一次短测。未启用超分、帧生成或 Reflex。

| 测试 | 帧数 | 平均 FPS | P95 帧时间 | P99 帧时间 |
| --- | ---: | ---: | ---: | ---: |
| 改动前离屏回合 | 720 | 278.89 | 4.05 ms | 4.31 ms |
| 新版离屏回合 | 720 | 161.93 | 6.68 ms | 6.85 ms |
| 新版自动单打窗口 | 1800 | 119.85 | 8.46 ms | 8.62 ms |

`--native-check` 使用固定演示动作与离屏目标，每帧读回 2×2 像素同步 GPU，含读回耗时。该结果仅供同口径比较。对应日志为 Builds/prism-sync-before.log 和 Builds/prism-final.log。

`--native-match` 使用完整相机和自动输入，预热 240 帧，保持 120 FPS 上限。测试程序由隐藏窗口方式启动，Unity 报告 FullScreenWindow，屏幕与相机均为 3200×2000。计时期间共记录 1800 次相机渲染，1438 帧在回合中，球出画 0 次。测试不包含真人操作、长时间热稳定性或联网对战。参见 Builds/prism-match.log。

菜单与瞄准检查使用隔离的测试偏好。直指、精瞄锁定、训练和菜单流程通过。退出 UI 测试进程时 D3D12 记录一条未释放资源提示。该提示在此前版本的 UI 测试中也出现过，未定位原因。
