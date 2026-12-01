# Survival Protocol（生存协议）

生存协议是我用 Unity 做的个人练手项目，是一款运行在 Windows PC 上的 2D Roguelite 生存竞技场游戏，基于 Roo-Roo-Roo 的 Survivors Roguelike Kit 开发。

反应堆失守后，维修员携带连锁电弧进入封锁区，先击败巡逻哨机，利用波间商店补给，再挑战三阶段反应堆守卫。双波试炼提供短局挑战，无尽封锁会随战斗时间提高威胁，每两波生存战后轮换首领。游戏界面采用简体中文，菜单、战斗和 Boss 各有一首循环配乐。工程使用 Unity `6000.0.58f2` 和 Built-in Render Pipeline。

| 主菜单 | 反应堆守卫双圈预警 |
| --- | --- |
| ![Survival Protocol 主菜单](Media/SurvivalProtocol-Menu.png) | ![维修员战斗实机画面](Media/SurvivalProtocol-Warden.png) |

[实机演示 MP4](Media/SurvivalProtocol-Demo.mp4)录制于中文界面与配乐加入之前，中文字幕展示选角、商店交易、Boss 双圈预警和胜利。片尾使用独立压力场景的结果说明接触唤醒近战武器的收益。3000 敌人混合战斗中，平均 FPS 的三轮中位数由 **53.97** 升至 **65.63**。[技术说明与复现命令](docs/TECHNICAL_BRIEF.md)

- [运行和验收说明](docs/BASELINE_REPORT.md)
- [项目概况](docs/PROJECT_OVERVIEW.md)
- [架构与原版能力](docs/ARCHITECTURE.md)
- [分阶段计划](docs/DEVELOPMENT_PLAN.md)
- [Windows 压力测试与原始采样条件](docs/PERFORMANCE_REPORT.md)
- [Windows 试玩、构建与资源署名](docs/RELEASE.md)

## 本地运行

在 Windows PowerShell 中从仓库根目录执行下列命令，再用 Unity Hub 打开工程。脚本从作者网站下载并校验 DOTween 1.2.765，恢复与现有资源 GUID 对应的文件。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\restore_dotween.ps1
```

打开 `Initialization.unity` 后 Play，点击 **开始游戏**，选择角色并确认。在地图列表选择 **封锁区**、**双波试炼** 或 **无尽封锁**。用 **WASD** 移动并拾取经验，武器会自动攻击。升级时从三个选项中选择一个。波间商店的货架和装备栏显示武器图标，可购买、刷新、出售或合成武器，也可以修复生命。准备好后点击 **下一波**。无尽封锁的普通波持续 30 秒，首领波以击败首领结束。阵亡或点击 **结束本局** 后，可查看战斗时间、完成波数和击败首领数。在 **设置** 中可调节主音量和音乐音量。


## 署名

本项目基于 Roo-Roo-Roo 的 Survivors Roguelike Kit，保留原作者版权与 MIT 许可。DOTween 由 Daniele Giardini（Demigiant）提供，配乐及字体详见对应资源的许可记录。[上游项目](https://github.com/Roo-Roo-Roo/survivors-roguelike-kit) · [MIT 许可证](LICENSE) · [第三方资源署名](docs/RELEASE.md)
