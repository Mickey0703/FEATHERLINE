# FeatherLine 6.7 · URP 超分验收

当前唯一工程为 E:\GameDev\Projects\FeatherLine\Game，使用 Unity 6000.7.1f1。原 6.7 测试副本已删除，历史构建和验收资料保存在 Builds/Archive-6.7。

## v0.9.2 超分辨率

打开「设置 → 画质」。NVIDIA DLSS、AMD FSR 和 Apple MetalFX 依次排列。三者共用一个激活状态，切换技术时自动关闭上一项。灰色选项仍可查看说明。关闭当前技术时恢复之前的渲染比例和 MSAA。原有 DLSS 档位的存档编号不变。

- Windows 正式版位于 `Builds/Release092/FeatherLine.exe`。在 Direct3D 12 上使用 Unity AMD 模块检测设备，优先使用 FSR 4，设备不支持时尝试 FSR 3.1。界面读取驱动和运行库报告的功能版本。
- Windows 发行包使用 [AMD FSR SDK 2.4.0](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/tree/v2.4.0/Kits/FidelityFX) 的签名库。将该版本 `signedbin/amd_fidelityfx_loader_dx12.dll`、`signedbin/amd_fidelityfx_upscaler_dx12.dll` 和 `docs/license.md` 按文件名放在项目的 `Scratch/FSR240` 目录。构建后处理器校验三份文件的 SHA-256，并将这两个库与许可一同复制到游戏目录。缓存不在 Git 中。缺少整个目录时 Unity 仍使用内置库，当前编辑器自带的上采样库为 4.1.1。编辑器安装目录不变。
- macOS 正式版为 `Builds/FeatherLine-v0.9.2-macOS-Universal.zip`。构建入口为 `FeatherLine.Editor.BuildCourt.Mac`，额外传入 `-upscalePreview` 时输出到 `Builds/MetalFX09`。使用 URP 17.7 的 [MetalFX 时域超分接口](https://developer.apple.com/documentation/metalfx/mtlfxtemporalscalerbase)，实际实现随操作系统更新。质量、均衡、性能分别请求约 67%、59%、50% 的渲染比例，由 URP 按设备支持范围限制。已验证构建产物含 arm64、x86_64 和时域超分模块，未在 Mac 真机运行。
- 通过 `--upscale-check` 和 `--upscale-restore` 复测独立版。测试使用隔离的偏好设置，读取 URP 相机目标的实际尺寸，不代表性能基准。在 RTX 5060 Laptop GPU 上输出 1440 × 900 时，FSR 3.1.6 的质量、均衡、性能、超高性能依次使用 960 × 600、847 × 529、720 × 450、480 × 300。此设备无法验证 FSR 4 模型。

## 历史 DLSS 版本的启动与复测

运行 Builds/Archive-6.7/SuperResolution/FeatherLine.exe 并选择精细画质，在设置的 DLSS / DLAA 行用左右键切换。原生基准选精细和 Native。竞技档的 85% 缩放沿用旧版。F3 播放比赛，Enter 开始单打。未启用补帧或 Reflex。

Unity 6000.7.1f1，URP 17.7.0，Unity NVIDIA 模块，Direct3D 12。构建入口 FeatherLine.Editor.BuildCourt.Windows。几何形变使用上一帧的局部顶点位置，结合当前和上一帧的物体、相机矩阵。脸部、眼睛和发丝的运动矢量通道按可见材质处理。开启时序模式时，界面单独在屏幕空间叠加。

## 对比

打开 Builds/Compare.html，保持 ModeChecks 与它同级。RTX 5060 Laptop GPU，驱动 621.14，精细档。后台自动运行同一段比赛，解除帧率限制，每档预热 120 帧，正序和倒序各测 1020 帧。截图独立采集，不计入帧率。P99 取两轮中较大值。

| 模式 | 内部像素 | 正序 FPS | 倒序 FPS | 平均 FPS | P99 ms |
|---|---|---:|---:|---:|---:|
| Native 4× MSAA | 3200×2000 |179.76|161.00|170.4|10.18|
| DLAA |3200×2000|134.65|132.67|133.7|8.85|
| DLSS 质量 |2133×1333|156.88|155.42|156.2|8.03|
| DLSS 平衡 |1856×1160|163.65|163.44|163.5|7.64|
| DLSS 性能 |1600×1000|147.82|146.78|147.3|8.41|
| DLSS 超性能 |1067×667|165.91|162.60|164.3|7.47|

使用 --sr-compare，倒序追加 --reverse，截图追加 --shots，运动矢量检查追加 --vectors。详见 Builds/forward.log、reverse.log、shots-final.log、vectors.log。固定相机与角色骨架，只横移球衣顶点，GPU 读回 48,966 个超过测试阈值的运动像素。这个用例验证形变进入了运动缓冲，不保证所有物体无拖影。画质判断依据五个场景的同帧截图，不代表长时间实战或联网帧率。

## 兼容性

设置 16 项提示、直指、锁定、训练、暂停和重开通过。局域网模拟双端均完成整场与重赛。WebRTC 成功建立连接，但直连出现过 stalled，之后回退到本机测试中继。额外的映射测试一次因时延选择中继，另一次在直连后回退。未验证公网和持续直连。没有修改联机协议。测试入口在 Builds/Evidence 下，从工程根目录用 Python 与 websockets 运行，配合 Tools/peer_wan.py。
