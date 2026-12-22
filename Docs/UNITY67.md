# FEATHERLINE 6.7 · URP 超分验收

工程目录为 E:\GameDev\Projects\FEATHERLINE-6.7\Game。原工程仍在 FEATHERLINE\Game，268 个文件的 SHA-256 均与第一次复制时相同。6.7 副本包含复制时未提交的修改。两个工程的 PlayerPrefs 使用不同前缀。

## 启动与复测

打开 Builds/SuperResolution/3200x2000 精细画质.lnk，在设置的 DLSS / DLAA 行用左右键切换。原生基准选精细和 Native。竞技档的 85% 缩放沿用旧版。F3 播放比赛，Enter 开始单打。未启用补帧或 Reflex。

Unity 6000.7.1f1，URP 17.7.0，Unity NVIDIA 模块，Direct3D 12。构建入口 Featherline.Editor.BuildCourt.Windows。几何形变使用上一帧的局部顶点位置，结合当前和上一帧的物体、相机矩阵。脸部、眼睛和发丝的运动矢量通道按可见材质处理。开启时序模式时，界面单独在屏幕空间叠加。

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
