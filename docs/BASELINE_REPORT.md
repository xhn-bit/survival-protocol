# 原版项目基线报告

检查日期为 2026-12-01。测试对象是本机已打开的 Survivors Roguelike Kit ZIP 工程及其隔离副本。Windows x64 Player 核心流程已实测，用户同日确认原工程的 Unity Editor Play Mode 验收通过。用户反馈为整体验收结论，Windows Player 的逐项测试范围仍以本报告的测试表为准。

## 工程与运行入口

| 项目 | 检查结果 |
| --- | --- |
| 目录 | 根目录含 `Assets/`、`Packages/`、`ProjectSettings/` 和上游展示素材 `Media/`。实际游戏位于 `Assets/RGame/RoguelikeKit/`，框架位于 `Assets/RGame/RSOFramework/`。 |
| Unity | 上游 [ProjectVersion.txt](https://raw.githubusercontent.com/Roo-Roo-Roo/survivors-roguelike-kit/main/ProjectSettings/ProjectVersion.txt) 记录 `6000.0.23f1`。本地 [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt)、安装的 Editor 和运行日志均为 `6000.0.58f2 (92dee566b325)`。 |
| 包 | [manifest.json](../Packages/manifest.json) 的 42 个直依赖均与 [packages-lock.json](../Packages/packages-lock.json) 一致，锁文件共 62 项。关键包为 Addressables 2.7.2、Input System 1.14.2、Localization 1.5.5、UGUI 2.0.0。Burst 1.8.24 与 Collections 2.5.1 已作为传递依赖存在。 |
| 包更新记录 | 本机 `Logs/Packages-Update.log` 记录了此次检查开始前的包调整，包括 Addressables 2.2.2 → 2.7.2、Input System 1.11.2 → 1.14.2，以及移除独立 TextMesh Pro 3.0.7。 |
| 渲染与平台 | Built-in Render Pipeline，Windows Standalone 支持已安装。实际 Player 以 Direct3D 11 运行。 |
| 场景列表 | [EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset) 的唯一启用场景为 [Initialization.unity](../Assets/RGame/RoguelikeKit/Scenes/Initialization.unity)，索引 0，GUID 与 `.meta` 一致。工程的 `Settings/Build Profiles/` 目录为空。 |
| 启动 | `InitializationLoader` 用 Addressables 加载 `PersistentManagers`，读取菜单加载事件通道并请求 `MainMenu`。`SceneLoader` 后续加载 `GamePlay` 和游玩场景。场景条目的地址可沿用旧路径字符串，实际资源由 GUID 关联。 |
| Addressables | 设置位于 `Assets/RGame/RoguelikeKit/AddressableAssetsData/`。独立副本的默认 Play Mode 为 `Use Asset Database (fastest)`，可直接 Play。若选 `Use Existing Build`，先构建对应平台内容。Player 构建关联选项为 `PreferencesValue`，本次显式使用 `Default Build Script` 构建，再打包 Windows x64。 |
| 输入与 UI | Player Settings 的 `activeInputHandler: 1` 对应新 Input System。运行验证用鼠标点击 UGUI 菜单、用 WASD 移动。移动绑定同样配置了方向键。 |
| 存档 | `SaveSystem` 从 `Application.persistentDataPath` 读取 `RoguelikeKit.RGame`。隔离 Player 首启生成空文件，多次结算后生成非空存档和 `.bak`。存档内各字段和异常存档恢复尚未逐项验证。 |
| DOTween | 标准插件的运行时与 Editor DLL、模块及 `Assets/Resources/DOTweenSettings.asset` 都存在。兼容检查报告 API Updater 对两份程序集的实际更新数为 0。已通过实际场景过渡、掉落及战斗流程复测，无需重新执行插件 Setup。 |

## 资源与问题

- 对照 GitHub `main` 的公开 ZIP，归档对应提交 `3f905381d73a34b516030528b8ef6743868b9e52`。上游 `Assets/` 的 1919 个文件本地均存在，其中 18 份纹理导入 `.meta` 有内容差异，GUID 一致。其余上游 Assets 文件的大小及 CRC 与本地一致，包括两份 DOTween DLL。本地额外四个文件为生成的 `Assets/Scripts/Input/GameInput.cs` 及目录和脚本的 `.meta`，已通过编译。
- 扫描 `Assets`、`Packages`、`ProjectSettings` 和 `Media`，未发现 Git LFS 指针。Assets 目录扫描没有发现缺少 `.meta`、孤立 `.meta` 或重复 GUID。
- 对 371 个 Unity YAML 文件和本机可见的 Assets、包与内置包 `.meta` 做引用比对，得到 43 个需进一步分类的 GUID。它们包括 TMP 示例、Audio Mixer 内部标识，以及确实指向本地找不到的资源或脚本的引用。例子包括未验证的音频 Cue、战斗场景的触屏摇杆事件覆盖、部分独立 UI Prefab 和旧的 Addressables Virtual Mode Builder。静态扫描不含子资源 fileID 的全量验证。
- 通过 Editor API 加载原版目录中的六个场景，各场景对象上的 Missing Mono Script 数均为 0。有效 Addressables 分组条目全部能用 GUID 定位。两项结果覆盖启动和相关场景，Prefab 与音频等可选路径仍有待核对。
- 当前项目的 Editor.log 与隔离构建均未发现编译错误或包解析阻塞。编译有 CS0108、CS0618、CS0414 等警告。上一份全局 Editor 日志含其他工程记录，诊断使用当前工程日志和本次构建日志。
- Player 多局日志中出现三次 `ToNearestSkill` 对象池已注册的警告。现有注册逻辑拒绝重复键并保留已有池。观察到的战斗与重开均能继续，复现时机和长期生命周期影响留待后续核对。
- 实测路径没有发现需要修改游戏源码、场景、依赖或插件的启动阻塞。文档和 Git 忽略规则是本次在原工程中的修改。

## 执行的测试

验收在隔离的 Unity 工程中进行。从原工程复制 Assets、Packages 和 ProjectSettings，使用新生成的缓存。副本的公司名设为 `RGame_BaselineValidation` 以隔离存档，另加一个一次性 Editor 检查与构建入口。Windows Player 使用实际模板代码和配置运行。

| 验收项 | 状态和证据 |
| --- | --- |
| Unity 工程能打开 | 原工程在本机编辑器中打开，隔离项目从无 Library 状态导入完成。 |
| C# 编译与依赖 | 干净导入、Addressables 构建均成功。Windows x64 BuildReport 为 `Succeeded`，Player 构建报告 0 错误、0 警告。编辑器脚本编译警告见上文。 |
| Initialization 和主菜单 | Player 从唯一的内置场景启动，经 Addressables 进入主菜单。截图 `01-main-menu.png`。 |
| 角色和关卡 | 鼠标点击 `START`，选择 `Fighter` 和第一张地图并进入战斗。新档的另外两个角色显示 500 金币解锁。截图 `02-character.png`、`03-level.png`。 |
| 移动、自动攻击、怪物生成 | WASD 操作前后角色与地形相对位置变化。怪物生成、追击、受到自动攻击及伤害，击杀计数上升。截图 `09-run2-start.png`、`10-run2-move.png`、`06-after-move.png`。 |
| 经验与升级 | 用原版自带的 `U` 调试键先升到 Level 2，验证升级面板和选择后恢复战斗。随后移动拾取实战掉落，经验条上涨并自然升到 Level 3，选择技能后继续战斗。另开一局尝试从 Level 1 全程自然升级，角色在升级前死亡。截图 `13-upgrade.png` 至 `16-natural-upgrade-applied.png`。 |
| 失败与重开 | 实测 `GAME OVER / YOU DIED`，点击 `EXIT` 回主菜单，再次进入战斗。截图 `07-move-scancode.png` 和 `09-run2-start.png`。 |
| 运行异常 | 本次 GUI 流程的 `player.log` 未出现运行异常或错误。记录到三次对象池重复注册警告，见上文。 |
| Windows Player 本轮未单独复核 | 第二张地图、解锁角色、音频、设置持久化和胜利流程。原版能力和二次开发范围见[架构分析](ARCHITECTURE.md)。 |

## Unity 编辑器人工验收

1. 保持当前的 `6000.0.58f2` 编辑器。在 **Window > General > Console** 打开 Console，点 **Clear**。在 **Project** 窗口打开 `Assets/RGame/RoguelikeKit/Scenes/Initialization.unity`，确认 **Hierarchy** 显示 `Initialization` 场景。
2. 如需核对入口列表，打开 **File > Build Profiles > Scene List**，确认 `Initialization` 已启用且为第一个场景。
3. 在 **Window > Asset Management > Addressables > Groups** 查看 **Play Mode Script**，原版快速验证使用 **Use Asset Database (fastest)**。如果选用 **Use Existing Build** 或准备手动打包 Player，在同一窗口用 **Build > New Build > Default Build Script** 先构建 Windows 内容。
4. 点击编辑器顶部 **Play**。在 **Game** 窗口应出现主菜单。点 **START**，点选 **Fighter** 后 **Confirm**，点第一张地图后再次 **Confirm**，等待地图和 HUD 出现。
5. 按 **WASD** 或方向键移动，确认怪物生成并追击、武器自动攻击、击杀数增长。靠近蓝色经验掉落，确认 HUD 经验条变化、升级时出现选项，点 **Select** 后继续战斗。搭配原版 **U** 可快速单独复核升级界面。
6. 让角色被击败，确认 **GAME OVER** 的 **EXIT** 能回主菜单并再开一局。查看 Console 的红色错误计数，能够完成流程且没有阻塞性异常即通过。若中途失败，记录停在哪个页面、所选角色和关卡、Console 第一条红色异常及堆栈。

## 本地版本管理和第三方资源

- 基线验收时工程来自 ZIP。进入实施阶段后已在本地初始化 Git，首个提交为 `bedffb4`，标签为 `baseline-original-6000.0.58f2`。当前没有配置远程。Git 和 Git LFS 可用。
- 现有忽略规则覆盖 Library、Temp、Logs、UserSettings、IDE 缓存和构建目录。Windows 探针证实旧的 `/Docs/` 会一并忽略 `docs/`。本次将本地笔记目录改为 `/LocalDocs/`，并忽略实际 Addressables 设置目录的生成型 `.bin` 及同名元数据。已复核 `docs/` 可以纳入追踪。
- 对源目录做了常见凭据文件名和明文密钥模式检查，仅输出匹配文件路径，未检出疑似项。最大的现有源文件为约 19.87 MiB 的 Monster2.psd，未见超过 100 MiB 的源文件。仍应在首个 commit 前查看 staged 文件名、内容和体积。
- 首次提交包含 `Assets/` 及其 `.meta`、`Packages/`、`ProjectSettings/`、上游许可证和项目文档，共 1971 个文件。核对暂存列表后确认常见生成目录未入库。后续若大体积二进制频繁变更，再为明确的扩展名配置 Git LFS。
- 根目录 [LICENSE](../LICENSE) 保留 `Copyright (c) 2026 Roo-Roo-Roo`。上游说明列出了 DOTween 和部分美术来源。本地含标准 DOTween 发行文件和原 readme。官方许可允许标准版商业使用，并为包再分发和修改版规定专门条款。TMP 附带字体中已找到 Liberation Sans OFL 与 Roboto 附带许可文本，其余示例字体与美术逐项授权在发布前核对。[上游说明](https://github.com/Roo-Roo-Roo/survivors-roguelike-kit#third-party-notice) · [DOTween 官方许可](https://dotween.demigiant.com/license.php)
