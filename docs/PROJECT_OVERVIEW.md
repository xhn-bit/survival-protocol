# 项目概况

**Survival Protocol（生存协议）** 是我用 Unity 开发的个人练手项目，一款运行在 Windows PC 上的 Roguelite 生存竞技场游戏。项目基于开源模板增量开发。[Survivors Roguelike Kit](https://github.com/Roo-Roo-Roo/survivors-roguelike-kit)

开发过程中练习客户端架构、数据驱动战斗、大规模实体管理、空间查询和 Unity 并行优化，使用 Unity Profiler、Frame Debugger 和固定场景对比分析性能。

模板的 2D Built-in 基线已通过验收，架构盘点见[原版架构与二次开发边界](ARCHITECTURE.md)。首版建议继续使用 2D Built-in，独立主题、角色、界面及竞技场机制按[分阶段开发计划](DEVELOPMENT_PLAN.md)实施。候选技术包括对象池与 GC 优化、集中式更新、Spatial Hash、Job System 和 Burst。ECS/DOTS 及 C++ Native Plugin 的引入取决于实测瓶颈和维护成本。

原项目的 MIT 版权见 [LICENSE](../LICENSE)。第三方资源状态见 [基线报告](BASELINE_REPORT.md)。

封锁区是第一张原创关卡。维修员从新存档即可选择，拥有额外起始生命与最多跳转三个敌人的连锁电弧。玩家在反应堆设施先击败巡逻哨机，完成波间补给，再面对按剩余血量切换脉冲、锁定落点和双圈预警的守卫。主要界面采用简体中文，主菜单、普通战斗和守卫战使用三首独立曲目。[开发计划](DEVELOPMENT_PLAN.md) · [候选版与署名](RELEASE.md)
