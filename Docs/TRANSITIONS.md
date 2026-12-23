# v0.6 得分和间歇转场验证

运行 Builds/Smooth/FeatherLine.exe，或加 `--transition-check` 自动测试。使用 Unity 6000.3.30f1，构建方法 FeatherLine.Editor.BuildCourt.Windows 增加参数 `-transitionBuild` 输出到 Smooth。原来的 Studio 程序仍在旧目录。

五个短音频使用 Decompress On Load，原有导入设置关闭了预加载。保留原始音频、混音和播放逻辑，仅将这五个文件的 preloadAudioData 改为 1。每次启动预先占用少量音频内存，避免首次播放时同步加载。

同机后台 3200×2000 精细档，保留音效与比分 UI。每帧按 1/120 秒推进比赛，用单调时钟测量得分当帧及转场帧。各场景通过发球落地得分触发。两类休息在 1.18 秒后使用原有提前继续逻辑，覆盖入场和退场，未等待全部倒计时。未测联网实战。

| 首次得分当帧 | 修复前 ms | 修复后 ms |
| --- | ---: | ---: |
| 普通得分 ClapsA | 12.67 | 8.35 |
| 普通得分 ClapsB | 11.23 | 8.32 |
| 局中间歇 CheerA | 13.96 | 8.44 |
| 长回合 CheerB | 14.06 | 8.35 |
| 局间休息 Final | 22.97 | 8.33 |

长回合通过设置拍数触发。另重复两次休息场景，七次转场的最慢单帧为 9.13 ms。日志见 Builds/smooth-baseline.log 和 Builds/smooth-after.log。测量只覆盖本次可复现的尖峰。
