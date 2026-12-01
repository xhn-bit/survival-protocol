# Windows 候选版与资源署名

## 试玩与构建

Windows x64 试玩构建使用 Unity `6000.0.58f2`、Built-in Render Pipeline 和 Mono。建议解压到较短的路径，例如 `D:/Games`。完整解压后从顶层双击 `SurvivalProtocol.exe`。主菜单点击 **开始游戏**，选择 **维修员** 并确认。从地图列表选择 **封锁区**。用 WASD 移动和躲避预警圈，角色自动攻击。第一波击败巡逻哨机，商店补给后继续挑战反应堆守卫。

地图列表也可选择 **无尽封锁**。每两波各 30 秒的生存战后，反应堆守卫和熔断哨兵轮流出场。普通波在时间到后进入补给，首领波在击败首领后进入补给。战斗以每 15 秒一级的威胁成长，商店、波前准备和升级暂停期间停止计时。阵亡或选择 **结束本局** 后，结算显示有效战斗时间、完成波数和击败首领数。

候选版使用独立的 `%USERPROFILE%/AppData/LocalLow/SurvivalProtocol/Survival Protocol` 存档目录，与现有编辑器试玩分别保存进度。包保留 exe、对应的 Data 目录、本地 Addressables、Unity Runtime、Mono 和随附通知。中文版本的全新存档默认主音量 8、音乐音量 6，已保存过的音量按原值读取。

RC2 补齐原版 DOTween 随附材料和试玩说明，游戏文件沿用 RC1。两版分别从新解压目录、空游戏存档启动，用鼠标和键盘通关并分别入账 82、80 金币。各自退出重启后，金币、主音量第 1 档和伤害飘字开关均恢复。测试机器为 Ryzen 9 7945HX、RTX 4060 Laptop、约 15.7 GiB 内存，Windows 11 26200，D3D11，640×480 窗口。RC1 确认地图后约 32 秒见到胜利画面，约 37 秒返回菜单。RC2 运行中出现正常升级暂停，选择升级后完成。本轮使用同一台电脑及现有 Windows 用户，冷启动隔离的是游戏存档。退出保留已知 ComputeBuffer 清理警告。

从此仓库构建前，先按 README 恢复 DOTween。随后在 Unity 的 `Window → Asset Management → Addressables → Groups` 执行 `Build → New Build → Default Build Script`，再从 `File → Build Profiles` 选择 Windows x86-64。场景列表启用 `Assets/RGame/RoguelikeKit/Scenes/Initialization.unity`。关闭 Development Build 后构建到独立目录。发布版源码已移除 TMP 示例资源并解除默认 EmojiOne 引用。

## 授权盘点

| 内容 | 本轮核对结果 |
| --- | --- |
| Survivors Roguelike Kit | 保留 Roo-Roo-Roo 的 MIT 文本与版权声明。`Art/` 中 86 个 PNG、JPG、PSD 和 PSB 均匹配固定上游提交的 Git blob。上游说明像素画和 UI 使用 AI 工具，手绘素材来自原作者。当前素材来源可追溯到该仓库，仍缺逐资产的生成工具、来源和许可资料。[上游提交与资产](https://github.com/Roo-Roo-Roo/survivors-roguelike-kit/tree/3f905381d73a34b516030528b8ef6743868b9e52/Assets/RGame/RoguelikeKit/Art) · [上游声明](https://github.com/Roo-Roo-Roo/survivors-roguelike-kit#third-party-notice) |
| DOTween 标准版 `1.2.765` | 游戏使用厂商原版 1.2.765。源码仓库保留 Unity 元数据，安装脚本校验官方 ZIP 的 SHA-256 并恢复库文件。原版 README 和声明随厂商文件恢复。[官方条款](https://dotween.demigiant.com/license.php) · [作者说明](https://github.com/Demigiant/dotween/issues/449#issuecomment-733412838) · [源码提交](https://github.com/Demigiant/dotween/tree/5f20f92ca783c45d381e275bdcf680a6d6a245c0/_DOTween.Assembly) |
| Unity Runtime、包与 TMP Essentials | Unity Runtime 随 Player 嵌入。引擎及包按其自身条款处理，候选包带所用包的本机许可证与上游通知。Liberation Sans 有随仓库保留的 SIL OFL 1.1 文本，候选包一并附上。[Unity 条款](https://unity.com/legal/editor-terms-of-service/software) · [SIL OFL 1.1](https://openfontlicense.org/open-font-license-official-text/) |
| TMP 示例字体与 EmojiOne | 公开版已排除未使用的 Examples & Extras、Electronic Highway Sign 和 EmojiOne 示例。 |
| Survival Protocol 新增美术 | 工业地砖由项目代码绘制。敌人图集、维修员和反应堆机库使用内置 ImageGen 生成，使用记录与提示词见开发日志。OpenAI 输出条款与上游各自适用。[OpenAI 条款](https://openai.com/policies/terms-of-use/) · [开发日志](DEVELOPMENT_LOG.md) |
| 新配乐与简体中文字体 | 三首配乐及生成源码采用 CC0 1.0。中文字体由 Noto Sans CJK SC Regular 裁成游戏字库，改名为 Survival UI，按 SIL OFL 1.1 随附原许可证。[配乐和字库说明](AUDIO_AND_FONTS.md) |

源码仓库保留游戏运行所用的上游资源及署名。当前仓库发布 Unity 工程、项目文档、实机展示和复现脚本。

## 试玩与测试复现

1. 从主菜单选择 Field Technician。在封锁区展示连锁电弧、波间商店和反应堆守卫双圈预警，最后展示胜利结算。
2. 技术讲解可按对象池退场契约、Physics2D、集中追击、接触唤醒近战武器的顺序展开。把独立压力场景和实际关卡演示分别标注。
3. 按性能报告里的 Windows Development Player 参数复现混合场景的 3000 敌人 A/B。在同一机器上保持 `1280×720`、D3D11、120 Hz、种子 `2718` 及预热和采样时长。历史三轮中位数由 53.97 到 65.63 FPS，实际关卡帧率需另测。本阶段沿用已有数据。[压力测试记录](PERFORMANCE_REPORT.md)
4. 项目主页提供实机演示、构建说明和资源署名。性能测试的配置和运行命令见[技术说明](TECHNICAL_BRIEF.md)。
