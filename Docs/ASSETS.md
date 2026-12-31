# 素材与预算

起始支出 0 元。优先自制或采用可确认授权的免费资源。必要的付费候选总预算为 200 元，每次购买前列出价格、授权范围、节省的工作和免费替代方案，等玩家明确同意。

| 项目 | 当前处理 | 后续检查 |
|---|---|---|
| 测试场、球网、轨迹与球形图标 | 由本项目 C# 绘制 | 字体见下方 Arc 说明 |
| 游戏人物与球拍 | Athlete.cs 生成身体、球衣纹理和球拍 | 后续优化关节、球衣及前场步法 |
| 专项动作 | 根据关节、重心与触球点进行程序动画 | 检查远端伸拍、触球与回位连贯性 |
| 球馆与声音 | 场馆与配乐由项目生成，脚步及观众声使用 CC0 录音 | 见下方 Arc 录音清单 |
| 试玩版字体 | Arc 使用随包字体 | 许可随安装包提供 |
| [思源黑体](https://github.com/adobe-fonts/source-han-sans)、[Inter](https://rsms.me/inter/) | 候选，尚未随测试场分发 | 归档具体版本、授权原文和字形覆盖报告 |
| 联机与云服务 | Cloudflare Workers Free，房间中继使用 SQLite Durable Objects | 不开通付费。免费额度按账号共享，耗尽时保留局域网直连 |

新增素材必须记录作者、原始链接、版本、许可证明、本地路径和可否上传源码库。编辑器安装文件与工作缓存不纳入游戏发行包。

## v0.9.1 比分牌国旗

[flag-icons v7.3.2](https://github.com/lipis/flag-icons/tree/v7.3.2/flags/4x3) 由 Panayiotis Lipiridis 及贡献者维护。项目将 cn、jp、dk、my、fr、in、kr、id 八个 SVG 栅格化为 `Game/Assets/FeatherLine/Resources/TourFlags.png`。MIT 许可证允许随源码和游戏发行，版权声明与许可原文保存在 `Game/Assets/StreamingAssets/flag-icons-LICENSE.txt`。

## v0.7 球衣姓名

NameAtlas.png 取自项目已有的 Barlow Semi Condensed Bold 大写字形，使用 8 列 4 行纹理格供球衣着色器采样。原字体许可随游戏保留。

## 中央球场演示初版（历史记录）

本次新增资产均为 FeatherLine 项目自制，版本 CentreCourt 1，源文件位于 `Game/Assets/FeatherLine/Resources/`，可随项目入库。球衣 Home、Away 与围挡 Final、Club、Rail、Vector 为程序绘图，印字使用本机 Arial Bold 栅格化，未打包字体。Rubber 为合成地胶纹理。Taraflex、Weave、Gallery 分别用于地面、球网和看台。FinalPoint.wav 为 44.1 kHz 立体声程序合成音轨，包含击球、鞋底摩擦、场馆反射和观众反应。场内人物、赛事和广告按本次演示设计，未引入第三方赛事录像、录音或游戏资产。

## Pulse 修订

新增的 Competition.shader、Footwork.bytes 和修订后的 FinalPoint.wav 是项目自制资源，均可入库。步态数据与音轨由 Tools/bake_point.py 同步生成。Broadcast.cs 在运行时绘制发球图标和切角。Pulse 版使用系统字体，Arc 版改为随包加载。

## Arc 字体

字体文件位于 Game/Assets/FeatherLine/Resources/Type，均按 SIL OFL 1.1 授权，可随项目入库。原始许可和著作权声明随构建放在 StreamingAssets/FontLicenses。

| 原字体和来源 | 作者 | 随包文件与用途 |
|---|---|---|
| [Montserrat](https://github.com/google/fonts/tree/main/ofl/montserrat) | The Montserrat.Git Project Authors | CourtLatin.ttf，字重 550，用于英文栏目和项目缩写 |
| [Roboto Mono](https://github.com/google/fonts/tree/main/ofl/robotomono) | The Roboto Mono Project Authors | CourtMono.ttf，字重 500，用于帧率、延迟和网络地址 |
| [Noto Sans SC 2.004](https://github.com/google/fonts/tree/main/ofl/notosanssc) | Adobe | CourtSC.ttf、CourtMenu.ttf、CourtDisplay.ttf，分别为 450、550、780 字重，用于正文、菜单、标题 |
| [Barlow Condensed 1.408](https://github.com/google/fonts/tree/main/ofl/barlowcondensed) | The Barlow Project Authors | BarlowCondensed-ExtraBoldItalic.ttf 用于品牌 |
| [Barlow Semi Condensed 1.408](https://github.com/google/fonts/tree/main/ofl/barlowsemicondensed) | The Barlow Project Authors | Bold 用于姓名，SemiBold 用于紧凑姓名和排名 |

三套中文字体在本机裁剪并改名，西文字形、数字和方向箭头取自 Montserrat 550，同时保留两套字体的版权声明。增加中文文案后，将 Noto Sans SC 和 Montserrat 可变字体分别放到 Scratch/Type/Noto.full.ttf 和 Scratch/Type/Montserrat.ttf，在项目根目录运行 `python Tools/subset_fonts.py`，依赖 fontTools 和 Pillow，同时生成发球倒计时图集。脚本只读取本地文件。

## Arc v0.5.5 音频

主线包含可直接构建的音频成品。HalfCourt.wav 是本项目用 Tools/arc_sound.py 生成的 64 秒原创配乐。FinalPoint.wav 是 F3 的 20.5 秒独立混音，内含配乐、击球、脚步和赛末观众声。

| 录音与作者 | 许可 | 使用方式 |
|---|---|---|
| [wood_10a_startassneakers_walk.wav · sturmankin](https://freesound.org/people/sturmankin/sounds/273374/) | CC0 | 截取八个运动鞋落地片段，滤除低频，制作 Foot0 至 Foot7 |
| [Crowd cheer.wav · BeeProductive](https://freesound.org/people/BeeProductive/sounds/430046/) | CC0 | 普通掌声 ClapsA、ClapsB 和欢呼 CheerA |
| [Crowd Cheer · FoolBoyMedia](https://freesound.org/people/FoolBoyMedia/sounds/397434/) | CC0 | 带口哨的 CheerB 和局末 Final |

素材页的 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 标记已在取样时核对。重新生成时，将上述三个页面的高质量 MP3 试听文件按编号放在 Audio/ArcSource，文件名分别为 273374.mp3、430046.mp3、397434.mp3。安装 NumPy、SciPy、FFmpeg 后，在项目根目录先运行 `python Tools/arc_sound.py`，再运行 `python Tools/bake_point.py --sound-only`。只调整声音时保留 Footwork.bytes。原始下载不入库。

## Studio 球员

近侧 WU 使用 MakeHuman 的 CC0 网格、形态数据和贴图。来源、版本、许可及导出步骤见 [球员资源记录](WU.md)（Docs/WU.md）。

## v1.2.1 原声

Sound 生成 12 首原创器乐曲，每首 155 秒。另保留项目原曲 HalfCourt。完整曲目共 32 分 04 秒，7 个场景剪辑不重复计入。游戏使用本地 Ogg Vorbis 文件，长曲流式播放，短版保留压缩数据。原始录音和工程续作素材位于本地 Scratch/OST，不进入构建。

Tools/master_ost.py 读取同名 WAV，用 FFmpeg 双遍响度处理，以 −17 LUFS 为目标，限制真峰值，导出 48 kHz 立体声。Cut0 至 Cut6 依次用于开场、入场、间歇、回放、常规胜利、失利和生涯胜利。国际巡回赛决赛夺冠播放 Above the Net 全曲。生成服务的输出条款见 [OpenAI 使用条款](https://openai.com/policies/terms-of-use/)。

## v1.2.2 围挡

Aster、Kivo、Orbis、Tempo 为项目虚构品牌。Tools/sponsor_panels.py 使用项目内的 Montserrat 和 Barlow 字体及程序绘制的几何图形生成背面广告。

## v1.3 场馆广告

Strata、Cove、Sora、Nami 为本项目设计的虚构品牌。运行 `python Tools/sponsor_panels.py` 生成场边图及 1140 × 230 的悬挂屏版本。横屏按原比例缩放标识，仅延展左右背景。巡回赛图集使用独立 UV 区域，屏幕高度按有效像素比例设置。

四边屏幕共用同一组边界和接缝尺寸，前后各五块，左右各九块。发球准备时由原广告位淡入 READY TO SERVE 倒计时。英文 READY TO SERVE 占左侧约 54%，使用 Barlow Semi Condensed Bold。右侧数字使用 68 像素 Montserrat 550，由 Tools/subset_fonts.py 生成图集。

比赛主比分牌、关键分动态标签和统计页各局比分使用 [D-DIN Bold](https://github.com/amcchord/datto-d-din)，随包附带作者说明及 OFL 许可。
