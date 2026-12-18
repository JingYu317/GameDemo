失控车间 | 开发迁移 | 2026-12-14
先把完整 ZIP 解压到短路径（例如 D:\SC），不要直接在压缩包中打开。
Windows 是主工程。用 Unity Hub 添加 Windows 文件夹，编辑器版本 2022.3.62f3c1。
微信和抖音分别用团结 Hub 添加 WeChat 和 Douyin，团结编辑器 1.11.1（2022.3.62t18），安装对应小游戏构建模块。三个文件夹分别是工程根目录。
首次打开请联网恢复注册表依赖并等待 Library 重建。Input System 和 TMP 的本地压缩包已随 Packages/Dependencies 携带。
打开 Assets/Demo/Scenes/NightShiftDemo.unity，点击 Play。桌面打包可用 File > Build Settings，选择 Windows x86_64，确认该场景已勾选再 Build。
三端 Assets/Demo/Runtime 已按本次 Windows 试玩代码同步。以后修改主工程时请一并同步 Runtime 和对应 .meta，保留各平台其余资源、SDK 和设置。三端为独立副本，不会自动同步。
Windows/ArtSource 包含美术源文件和制作脚本。Windows/Packaging 为原安装包脚本。旧工具若写死本机路径，请在运行前替换为新机路径。项目说明与本轮验收记录可在 Docs 查阅。
未包含 Library、历史构建、存档、开发者工具登录态或编辑器。新机需自行登录授权。移动端需重新导出并验证。SHA256SUMS.txt 记录包内文件内容校验值。
