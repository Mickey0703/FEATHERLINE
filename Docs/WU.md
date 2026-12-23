# WU 球员与场馆画面

本次修改以 v0.6 本地工作区的 Prism 渲染为基础，集中升级近侧蓝衣球员。角色为虚构成人，未导入 NBA 2K 的资产或真人扫描。红衣对手继续使用原版网格。

## 角色实现

- WuModel.cs 读取分离的头部、眼睛、眉毛、短发和四肢网格。颈根随躯干移动，头部保留观察来球的方向。发球准备时有轻微视线变化和眨眼。
- 肌肉表面使用肘、膝弯曲角和发力阶段驱动局部截面形变。Knit.cs 和 Raglan.cs 根据髋肩相对扭转、抬臂与步幅调整球衣、插肩袖和下摆。这些动作由姿态驱动，未做全身肌肉或布料动力学求解。
- Portrait.shader 分别处理皮肤、眼睛、眉毛与发丝。Competition.shader 生成织物纹理、拼缝、领口和袖口。Signage.shader 按屏幕纹理梯度采样，结合三线性、各向异性过滤与窄边缘过渡减轻广告牌闪烁。

## 素材和本地复现

[MakeHuman 源仓库固定版本](https://github.com/makehumancommunity/makehuman/tree/a8bc2d54ff0ac92e78ff71431b1023eda42bf482/makehuman/data) 与 [MakeHuman 系统素材包](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) 均使用所列 CC0 资源，可将派生网格和选用的纹理随项目入库。原始网格及形态文件的作者和贡献者包括 Manuel Bastioni、Data Collection AB、Joel Palmius、Jonas Hauquier。素材包的发布者为 makehuman_system。[素材包原始下载](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip)和 [CC0 许可](https://creativecommons.org/publicdomain/zero/1.0/) 可供复核。

在项目根目录准备 Scratch/Rig，按下列方式放置源文件。使用 NumPy 运行 `python Tools/bake_wu.py`，输出到 Game/Assets/FeatherLine/Resources/Wu。日常构建直接使用已制作的资源。

| 原始路径 | 输入名 |
| --- | --- |
| 3dobjs/base.obj | base.obj |
| rigs/default_weights.mhw | weights |
| targets/macrodetails/asian-male-young.target | macro.target |
| targets/macrodetails/universal-male-young-maxmuscle-averageweight.target | muscle.target |
| hair/short01、eyes/high-poly、eyebrows/eyebrow001 | 对应 .obj 和 .mhclo，保留文件名 |
| young_asian_male、short01、brown、eyebrow001 | young_lightskinned_male_diffuse3.png、short01_diffuse.png、brown_eye.png、eyebrow001.png |

## 验收入口

使用 Unity 的 FeatherLine.Editor.BuildCourt.Windows 和 `-playerStudy` 输出到 Builds/Studio。启动参数 `--native-quality --centre-court` 进入精细档演示，`--player-film` 和 `--native-film` 分别导出特写和完整回合。使用 `--native-match` 在自动单打中记录窗口帧时间。使用 `--native-check` 检查相同机位、面部角度和逐帧同步读回耗时。

## 本机验收

RTX 5060 Laptop GPU，Direct3D 12，精细档，原生 3200×2000，4× MSAA，无超分与补帧。后台启动的无边框自动单打测试预热 240 帧后记录 1,800 帧，平均 119.82 FPS，P99 帧时间 8.62 毫秒。1,438 个回合内采样均未出画。720 帧逐帧同步读回的离屏测试平均 90.50 FPS，P99 为 12.07 毫秒，含像素回读耗时。记录见 Builds/wu-match.log 与 Builds/wu-check.log。

同机位第 250 帧，左上灯组上方固定区域（x 1140–1299，y 110–164）的 8 位平均灰度从 69.2 降到 19.2，灯组内峰值从 210 变为 209。该取样用于比较辉光范围，不代表物理亮度。

使用 Tools/check_boards.py 对两段原生 60 FPS 视频的第 144 到 1007 帧做相机投影校正，重采样右侧三块广告牌，仅保留连续三帧完整入画的样本。逐帧统计灰度二阶差分绝对值的空间平均，再取时间中位数。三处从 2.608、3.165、1.944 降至 1.851、2.459、1.856。P95 分别从 3.490、5.708、2.971 降至 2.355、3.274、2.546。取样会受视频压缩和重采样影响，该结果只代表这段镜头。原始数据见 Builds/Boards-before.txt 和 Builds/Boards-after.txt。
