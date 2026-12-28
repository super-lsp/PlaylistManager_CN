# 歌单管理器（PlaylistManager）简体中文汉化

Beat Saber 插件 [PlaylistManager](https://github.com/rithik-b/PlaylistManager) 的简体中文汉化。歌单管理器（创建/编辑/下载/同步歌单与谱面）。

- 游戏内显示名：**歌单管理器**
- 上游基线：rithik-b/PlaylistManager `master`（`7df198c`），版本 `1.7.3`
- manifest 声明适配游戏版本：`1.37.4`
- 汉化：**super-lsp**
- 发布仓库：<https://github.com/super-lsp/PlaylistManager_CN>（分支 `汉化-1.37.4`，Release `v1.7.3-zh`）

## 汉化内容

- 汉化 `PlaylistManager` 下 12 个 BSML 视图的标题、按钮、设置项与提示。
- 汉化弹窗按钮「是/否/确定」、设置同步选项映射、谱面详情/歌单视图/贡献者/刷新/下载队列等 C# 文案。
- manifest 显示名改为「歌单管理器」，作者追加「汉化：super-lsp」，简介中文化；配置作者名改「歌单管理员」。

- 新增 `Util/CjkFontFallback.cs` 并在插件入口初始化 CJK 字体兜底。
- 为兼容 SongCore 3.15.3 编译，将已过时的 `GetLoadedSaveData` 调用替换为等价的 `CustomLevelLoader._loadedBeatmapSaveData` 访问。

详细修改文件清单见 [`docs/汉化说明.md`](docs/汉化说明.md)，术语对照见 [`docs/术语表.md`](docs/术语表.md)。

## 安装

1. 退出 Beat Saber，备份 `Beat Saber\Plugins\PlaylistManager.dll`（若存在）。
2. 下载 Release 中的 `PlaylistManager.dll` 复制到 `Beat Saber\Plugins\`，或解压 `PlaylistManager-1.7.3-zh.zip` 到游戏根目录（内含 `Plugins/PlaylistManager.dll`）。
3. 启动游戏即可看到中文界面。

依赖：

- `BSIPA` ^4.3.0
- `SongCore` ^3.14.8
- `BeatSaberMarkupLanguage` ^1.12.0
- `SiraUtil` ^3.0.0
- `BeatSaberPlaylistsLib` ^1.7.0
- `BeatSaverSharp` ^3.4.5
- `System.IO.Compression` ^4.6.57
- `System.IO.Compression.FileSystem` ^4.7.3056

完整步骤与卸载说明见 [`docs/安装说明.md`](docs/安装说明.md)。

## 发布附件

- `PlaylistManager.dll`：可直接放入 `Plugins/` 的汉化 DLL
- `PlaylistManager-1.7.3-zh.zip`：安装包（`Plugins/PlaylistManager.dll`）
- `PlaylistManager-1.7.3-zh-src.zip`：汉化源码包
- `PlaylistManager-zh.diff`：相对上游 `master` 的补丁

## 构建说明

源码基于上游工程结构，仅本地化玩家可见文本、manifest 元数据并加入 CJK 字体兜底。如需本地重新构建，按上游 README 配置 Beat Saber 引用路径与 .NET SDK 后编译即可；本地化版本在 1.40.8 参考程序集环境构建通过。构建产物的本地校验见 [`docs/交付证明.md`](docs/交付证明.md)。

## 身份策略

与官方同名替换（`id=PlaylistManager`、`PlaylistManager.dll`、显示名「歌单管理器」），配置目录与其他模组依赖自然沿用；管理器更新官方版后重新覆盖汉化 DLL 即可。

## 上游与授权

上游代码与许可证见 <https://github.com/rithik-b/PlaylistManager> 与仓库内 `LICENSE`（如有）；本仓库仅提供简体中文汉化，遵循上游许可证。
