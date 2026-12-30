# 游戏内更新

从 v1.2.1 起，发现适合当前平台的新版安装包时自动弹出更新窗口。正在比赛或浏览其他页面时等返回首页再提示，首次启动介绍优先显示。同一版本每次启动只自动提醒一次。按 Esc 可稍后更新，首页右上角或 U 可再次打开更新窗口。检查在首次进入首页时异步运行，玩家确认后才下载安装，比赛中不自动退出。进入下载阶段后可以取消。连续 60 秒没有收到新数据才会判为下载中断。下载包一次性完整替换，不做增量更新。

## 首次启动提示

Windows 和 macOS 游戏首次进入首页时会显示「本次更新」。按 Enter、Esc 或点击继续关闭。首页按 F3 或点击右上角版本入口可再次查看。提示内容随游戏安装，离线可读。每个应用版本单独记录是否已查看，回滚启动不主动弹出。

## 发布准备

每个版本打包前同步更新 WhatsNew.cs 中的四条功能介绍和快捷键，并更新内置字体子集。

- 公开标签使用 `v1.1`、`v1.1.1` 等。内部构建号保留三段数字。相同数字的正式版高于带开发后缀的本地版本。仅跟随仓库标为 latest 的正式发布。
- 用 `FeatherLine.Editor.BuildCourt.Windows` 构建 Windows x64。构建机需有 .NET Framework 4.x 的 64 位 C# 编译器。将生成的 `FeatherLineUpdate.exe` 与 `FeatherLine.exe`、运行库及数据目录放在 ZIP 根目录。不要把旧备份、截图、调试输出和中间目录一起打包。
- macOS Universal 的 ZIP 根目录只放 `FeatherLine.app`，需保留可执行权限。更新时使用系统 ditto 解压，应用仍须通过系统启动检查。不要从只读磁盘映像或系统隔离的临时位置运行。
- 在 Builds 放入 `FeatherLine-v1.1-Windows-x64.zip` 和 `FeatherLine-v1.1-macOS-Universal.zip` 后，运行 `node Tools/update-manifest.mjs v1.1`。版本号按实际发布调整。将生成的 `FeatherLine-update.json` 和两份 ZIP 一起作为正式版附件。生成脚本只读取并计算文件摘要，不会上传或发布。
- 客户端先读取官方仓库的 latest 重定向并比对版本。有新版时读取该标签的清单，清单不可用时尝试 GitHub Releases API。所选平台的文件名、大小、下载来源和 SHA-256 都要通过检查。清单与包来自同一发布渠道，摘要用于验证文件完整性，不代替开发者签名。

## 安装与恢复

更新在游戏所在目录的 `.featherline-update-<随机编号>` 中解压和校验。Windows 下只替换包中的游戏程序、依赖和数据目录。macOS 下替换整个应用包。用户设置、校队和巡回赛存档沿用原有位置。不要将个人文件放入游戏自带的运行库及数据子目录。

安装助手就绪后，游戏才退出。旧版文件保存在该次更新目录的 previous 子目录。新版到达首页后写入 started。替换失败或新版在启动确认前异常退出时，助手会尝试恢复并重启旧版。如果新版仍在运行但超过两分钟未确认，助手保留备份，不强制终止进程。断电或外部程序锁定文件时，可能需要从 previous 手动恢复。检查新版正常后可清理对应的旧备份。

## 定向验证

Windows 下使用 `csc /r:System.IO.Compression.dll Game\Assets\FeatherLine\ReleaseUpdate.cs Tests\Focused\UpdateChecks.cs` 编译独立检查程序，在工程根目录运行。它以 Builds/Release110 中的助手和隔离的模拟游戏检查版本排序、错误来源、摘要、非法路径、安装、回滚和用户文件保留。

开发版参数 `--update-check` 使用测试版本 0.0.0 查询更新，只做验证，不会安装。可用 `node Tools/update-manifest.mjs v1.0 Builds Builds/UpdateFixture` 生成与当前线上版本对应的本地清单，目标目录应已存在。下载至少 256 KiB 后测试取消，再以 Builds 内同名 ZIP 验证完整文件的校验和解压。普通启动不读取本地测试清单。
