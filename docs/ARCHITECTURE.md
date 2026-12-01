# 原版架构与二次开发边界

2026-12-01。原版分析对应本地标签 `baseline-original-6000.0.58f2`，依据该版本的 C#、场景和 Prefab 序列化引用、ScriptableObject 资产及[基线实测](BASELINE_REPORT.md)。阶段增量见文末与[开发日志](DEVELOPMENT_LOG.md)。

## 目录与运行时状态

| 目录 | 职责 |
| --- | --- |
| `Assets/RGame/RoguelikeKit/Scenes` | 内置入口 `Initialization`，Addressables 管理场景 `PersistentManagers`、`GamePlay`，菜单 `MainMenu`，地图场景 `Game`。另有测试场景 `Test`。 |
| `Assets/RGame/RoguelikeKit/Scripts` | `SceneManagement` 管理切场景，`Input` 封装输入，`Game` 挂载玩家、敌人和掉落，`System` 组织战斗系统，`UI` 处理菜单与 HUD，`SOData` 定义配置。 |
| `Assets/RGame/RoguelikeKit/ScriptableObjects` | `DataSO` 保存武器、Buff、敌人、关卡等配置，`LogicSO` 保存事件通道和场景引用，`RuntimeDataSO` 保存池、属性等运行数据。部分资产跨场景共享。 |
| `Assets/RGame/RSOFramework` | 属性值和修饰器、ScriptableObject 事件、对象池、状态机与黑板、编辑器工具。 |
| `Assets/RGame/RoguelikeKit/Prefabs`、`Art`、`Settings` | 角色、敌人、技能、UI 预制体，美术与输入配置。另有 Addressables 分组和 Localization 数据。 |
| `Packages`、`ProjectSettings`、`Assets/Plugins` | Unity 依赖、项目设置和 DOTween 插件。 |

## 启动和单局生命周期

```mermaid
flowchart TD
    A["InitializationLoader.Start"] --> B["Addressables 加载 PersistentManagers"]
    B --> C["LoadMenu_Channel 与 SceneLoader"]
    C --> D["MainMenu 与角色、关卡选择"]
    D --> E["选中项写入 LevelAndCharacterSO"]
    E --> F["UIMenuManager 发出 LoadLevel_Channel"]
    F --> G["SceneLoader 加载 GamePlay 和 Game"]
    G --> H["LevelGenerator 生成地图、玩家并启动刷怪"]
    H --> I["移动、技能、敌人、经验与升级"]
    I --> J["OnGameOver 或 OnGameWin"]
    J --> K["GameEndPanel 结算、存档和回收"]
    K --> C
```

- `InitializationLoader` 加载常驻管理场景和菜单加载通道，然后卸载构建索引 0 的入口场景。`PersistentManagers` 内挂 `SceneLoader`、`SaveSystem` 和 `SettingsSystem`。前者用 `isLoading` 拦截重入，处理淡入淡出、输入禁用、叠加场景载入、活动场景设置与 `OnSceneReady` 广播。菜单与战斗往返经过 `LoadMenu_Channel`，进入战斗经过 `LoadLevel_Channel`。[入口](../Assets/RGame/RoguelikeKit/Scripts/SceneManagement/InitializationLoader.cs) · [场景加载](../Assets/RGame/RoguelikeKit/Scripts/SceneManagement/SceneLoader.cs)
- `CharacterItem` 和 `LevelItem` 的按钮把配置写入 `LevelAndCharacterSO`。`UIMenuManager.LoadGame` 直接发出关卡加载事件。进入 `Game` 后，`LevelGenerator.Start` 等待 0.5 秒，再启用玩法 Action Map、请求地图生成、实例化角色、填入 `GlobalConfigSO.GlobalPlayer` 并发布启动刷怪事件。`Player.Start` 发布玩家生成和初始技能事件。HUD、相机和刷怪系统通过玩家生成事件接入。[菜单](../Assets/RGame/RoguelikeKit/Scripts/UI/MainMenu/UIMenuManager.cs) · [关卡入口](../Assets/RGame/RoguelikeKit/Scripts/System/Level/LevelGenerator.cs) · [玩家入口](../Assets/RGame/RoguelikeKit/Scripts/Game/Player/Player.cs)
- 目前单局流程由场景、事件及各面板对 `Time.timeScale` 的控制共同驱动。升级和宝箱弹层暂停模拟，选完恢复。`PlayerHit` 在死亡演出后广播失败；`StageManager` 的胜利事件接到另一块 `GameEndPanel`。结算面板回收对象、清理 Buff，退出时结转金钱、触发存档并请求主菜单。失败重开有实测，胜利条件和完整通关仍按静态证据记录。[玩家受击](../Assets/RGame/RoguelikeKit/Scripts/Game/Player/Hit/PlayerHit.cs) · [结算面板](../Assets/RGame/RoguelikeKit/Scripts/UI/MainMenu/GameEndPanel.cs)

## 战斗模块与调用关系

| 模块 | 现有路径和数据结构 |
| --- | --- |
| 玩家移动与属性 | `InputReader.OnMove → MoveEvent → PlayerMovement`。在 `FixedUpdate` 归一化方向，按 `MoveSpeed` 写 `Rigidbody2D.linearVelocity`，更新角色方向和 Sprite 朝向。玩家和系统共享 `PlayerRuntimeStat`，按字符串访问 `CommonStatRuntimeSO.RuntimeValues`；局外属性由 `AttributeManager` 应用。三名角色分别以 `ToNearestSkill`、`BouncingSkill`、`BothSideSkill` 开局，三份 Prefab 的受击与移动同指向一份玩家属性数据。 |
| 自动武器与升级 | `SkillManager` 按 key 建立配置和施法器字典，复制局内技能数据，用 `HashSet` 跟踪已启用项。攻击技能首次获得时注册池和重复计时器，`TimeStepManager.FixedUpdate → Cast → PoolRuntimeSO.Request → SkillBase` 实例。施法器各自处理弹道、伤害、数量和选目标。最多六个攻击和六个属性技能，升级抽取最多三项，空位补钱袋。满级攻击技能与指定属性技能满足条件后可经宝箱进化。 |
| Buff | `SkillBase.Attack → AddBuffEvent → BuffManager.AddBuff`。按 `(敌人, BuffName)` 去重，已有项刷新计时，新项实例化 SO。集中固定步驱动持续时间与周期效果。已有燃烧、冻结、减速；移除会撤销效果并清除表项。 |
| 普通敌人 | `BaseEnemy` 负责每实例属性、固定步移动、死亡与掉落。近战追击、远程保持攻击距离、冲锋分支各自实现 `Move`。`BaseEnemyWeapon` 处理攻击冷却，命中经 `EnemyHit.Hit` 扣血、请求伤害数字、触发动画。死亡动画结束后 `StageManager.HandleEnemyDeath` 摘除敌人、归还池并更新存活数。 |
| 敌人状态机 | `RSOFramework.StateMachine → StateMachineSO → ActionStateNode / StateTransition`，配套黑板。原局的 `Stage1` 配置包含 Crow，它的 Prefab 引用 `EasyBossSM`。当前可见图为 Entry 经计时进入缩放节点，已有冲刺、传送和多种弹幕节点代码可复用。完整分阶段 Boss 流程仍需开发与验证。 |
| 刷怪与胜利 | `StageManager` 按 `StartTime` 排序 `SpawnSet`。Random 段用强度曲线、基础频率、Curse 和 `deltaTime` 累加刷新预算，按权重抽池 key；Circle、Dense 按配置一次放置。当前胜利检查位于敌人死亡回调，判断存活数和段游标。游标代表刷怪段已启动，独立运行的随机段可能仍在进行。 |
| 地图 | `GeneratorMapChannel → MapManager.CreateMap / SpawnProp`。地块按权重抽取 Sprite，每格生成 GameObject 和 SpriteRenderer；道具按网格分布。两张演示关卡引用同一份 `Map1` 和 `Stage1`；`Map1` 为 100×100 地块与 20 个道具。 |
| 掉落和经验 | 敌人按 `_dropKeys` 生成掉落，部分地图箱体被技能击中后按权重掉落。实际吸附在 `IDropOut.FixedUpdate`，`Pickup` 组件只是占位。吸附范围取 Magnet，`Exp.Do` 按 Growth 增加经验，`LevelManager.ExpChange` 扣升阶阈值、加等级、发升级事件，`UpgradeSkillPanel` 选择后回传技能 key。钱袋及技能奖励增加局内金钱，结算后并入局外余额。 |

模块入口见 [SkillManager](../Assets/RGame/RoguelikeKit/Scripts/System/Skill/SkillManager.cs) · [TimeStepManager](../Assets/RGame/RoguelikeKit/Scripts/System/TimeStep/TimeStepManager.cs) · [BuffManager](../Assets/RGame/RoguelikeKit/Scripts/System/Buff/BuffManager.cs) · [StageManager](../Assets/RGame/RoguelikeKit/Scripts/System/Stage/StageManager.cs) · [MapManager](../Assets/RGame/RoguelikeKit/Scripts/System/Map/MapManager.cs) · [IDropOut](../Assets/RGame/RoguelikeKit/Scripts/Game/DropOut/IDropOut.cs) · [LevelManager](../Assets/RGame/RoguelikeKit/Scripts/System/Level/LevelManager.cs)。

## 事件、资源和存档

- 场景切换、玩家生成、升级、Buff 等跨模块通知通过 Inspector 连线的 SO 事件通道，组件局部事件使用 C# 或 UnityAction。广播是同步调用，回调生命周期需要和场景、池对象生命周期配对。资源引用由各场景和配置持有，Addressables 负责叠加场景与启动通道。当前加载回调直接消费 `Result`；异常路径和句柄对称释放值得在重复切场景实验中核对。[LoadEventChannelSO](../Assets/RGame/RoguelikeKit/Scripts/Event/SceneEvent/LoadEventChannelSO.cs) · [SceneLoader](../Assets/RGame/RoguelikeKit/Scripts/SceneManagement/SceneLoader.cs)
- `PoolRuntimeSO` 按 key 管理配置、容器、空闲 `Queue<GameObject>` 和活跃 `HashSet<GameObject>`。首次请求可创建跨场景的池根对象，队列空时扩容，`IPoolR.Request / Return` 给组件重置机会。结束回收会先复制活跃集合。池配置跨局持续，`SkillManager` 按局创建并再次注册技能池，符合基线日志中 `ToNearestSkill` 重复键的现象。[池实现](../Assets/RGame/RSOFramework/Pool/PoolRuntimeSO.cs)
- `SaveSystemSO` 把设置、局外属性与金币、角色解锁写入 JSON，`FileManager` 在 `persistentDataPath` 管理主档和备份文件。首次启动及生成非空存档和备份已有观察，自动回读备份与损坏存档恢复未验证。`SettingsSystem` 应用分辨率、全屏、本地化及音量通道。[存档](../Assets/RGame/RoguelikeKit/Scripts/System/Save/SaveSystemSO.cs) · [设置](../Assets/RGame/RoguelikeKit/Scripts/System/Setting/SettingsSystem.cs)

## 原版能力与开发边界

| 方向 | 原版有实现或配置 | Survival Protocol 需求 |
| --- | --- | --- |
| 角色与成长 | 三个角色、各自初始技能、角色金币解锁、局外 `POWER UP` | 角色独立初始属性配置及相应存档兼容 |
| 局内战斗 | 自动多武器、主动与被动技能、经验抽选、宝箱进化、伤害与状态效果 | 武器商品实例、出售、合成结果与交易槽位 |
| 刷怪与局流程 | 按时间开始的连续刷怪段、配置化难度、胜负面板与再开局 | 有明确倒计时和收尾规则的波次、波次结算、随机商店和刷新 |
| 敌人 | 近战、远程、冲锋，Crow 引用示例状态机 | 明确的精英词缀、多阶段 Boss、可控的群体移动与局部避障 |
| 工程与性能 | SO、事件通道、Addressables、对象池、属性表与部分集中计时 | 可测的会话状态与退场边界、空间查询、集中式敌人更新、必要时 Jobs/Burst |
| 视觉 | 原模板 2D 和 Built-in，SpriteRenderer 驱动 | 独立美术、角色、怪物、HUD 和 UI。方案见[开发计划](DEVELOPMENT_PLAN.md) |

## 首轮验证点

下表记录原版基线盘点时的源码状态，后续实现见本节之后的记录。

| 优先级 | 源码事实与潜在影响 | 验证方法 |
| --- | --- | --- |
| P0 生命周期 | `ChargeEnemy.FixedUpdate` 超时自行回池，没有经过 `StageManager.HandleEnemyDeath` 的摘除与计数路径。战斗结束与场景退出又各有回收入口。`StageManager.OnDisable` 未取消两条监听，`LevelManager.Start` 注册 Exp 监听，类内无对应解绑。 | 在三次重开、冲锋超时、死亡与退场同帧条件下记录每个实例的登记、移除、回收和回调次数；验证空闲与活跃集合互斥。 |
| P0 状态与计时 | 设置组件在运行时把 `Time.fixedDeltaTime` 设为 `1/240`，覆盖项目文件的 0.02 秒。胜利检查未显式等待所有进行中的生成段。结算面板设 timeScale=0 后使用缩放时间等待。局外成长由 `AttributeManager.Awake` 应用，`LevelManager.Start` 随后重置同一属性表。 | 记录固定步每帧次数、Physics2D 和物理步脚本耗时。用缩短的生成配置复核胜负、早退和不同时间尺度下的按钮。对比购买一次局外成长前后的战斗初值。固定步改动单独 A/B 测试。 |
| P1 最近目标 | 对 N 个登记敌人计算距离、用严格轴向半宽过滤，再排序 K 个候选并取至多 10 个，单次 `O(N + K log K)`，会创建结果与候选列表。近敌弹、随机技能和连锁技能共用查询。 | 先记录每次查询候选数、耗时和 GC。以线性扫描为基准，比较复用缓冲、固定容量 Top-K 和 Spatial Hash。保留 XY 半宽、距离和结果上限，并显式约定原排序未保证的同距顺序。 |
| P1 生成、模拟与渲染 | 地图单格单对象，一张地图有 10000 个地块对象。敌人、武器、掉落等有独立固定步。受击和溶解路径访问 `renderer.material`；箱体每固定步调用返回数组的 `OverlapCircleAll`。 | 分开记录地图构建峰值、战斗稳态、渲染统计和内存；用 Frame Debugger 验证材质实例与批次关系。 |
| P2 并行候选 | 当前可见玩法路径使用 GameObject 与 2D 组件，锁文件已有 Burst/Collections。结果筛选、距离和移动意图可整理为位置、速度、ID 等数值缓冲。 | 比较主线程版本与 Jobs/Burst 的总成本，单独记快照、调度、同步和结果写回。主线程继续处理 GameObject、2D 碰撞回调与事件。 |

源码定位 [EnemySystem](../Assets/RGame/RoguelikeKit/Scripts/System/Enemy/EnemySystem.cs) · [ChargeEnemy](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/ChargeEnemy.cs) · [Unity 固定步长](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/time/fixeddeltatime) · [Unity Job System](https://docs.unity.com/en-us/engine/6000.0/manual/scripting/programming-distribute-work-threads/job-system/overview)。

## 已接入的两波次原型

- `LevelConfigSO.WaveEncounter` 为可选的会话配置。原有两张演示关卡走原始事件路径。**Two-Wave Trial** 由 `LevelGenerator` 生成相同地图与玩家后启用 `WaveRun`。配置资产进入现有 Addressables 的 `ScriptableObjects` 分组，以便选择结果在菜单场景卸载后仍可用。[原型配置](../Assets/SurvivalProtocol/Waves/Config/TwoWaveEncounter.asset)
- `WaveRun` 只持有准备、战斗、波间补给和结束状态。每波用现有 `StageManager`，以全清或倒计时到期结束，结算回收本波敌人与池对象。第一波奖励 30 金币，第二波奖励 50 金币。10 枚局内金币可回复最多 25 点生命，金币不足或生命已满时禁用操作。最终胜利和玩家死亡仍复用原结算面板。主动结束返回菜单，放弃本次局内收益。[会话逻辑](../Assets/SurvivalProtocol/Waves/WaveRun.cs)
- 死亡与超时退场走同一敌人摘除与回收路径。阶段关闭解绑事件，拥有本局的波次控制器负责取消刷怪。仍有随机刷怪段未结束时，原关卡不会因当前敌人暂时清空而提前结算。[StageManager](../Assets/RGame/RoguelikeKit/Scripts/System/Stage/StageManager.cs)
- 性能场景单独构建。基线的高密度追击采样显示先测 Physics2D 和固定步比先重做查询更符合当前工况。对照规则和适用范围见[性能报告](PERFORMANCE_REPORT.md)。

## 波间商店与武器实例

- `WaveEncounterConfig.Shop` 配置现有攻击技能引用、显示名称、价格和刷新费用。单局 `WaveShop` 使用独立的随机源，每次从目录抽出最多三种不同武器，售出位置在下一次刷新补满。勾选资产中的 **Use Fixed Seed** 后，可用同一 Seed 和相同操作重放货架序列。[商店配置与规则](../Assets/SurvivalProtocol/Waves/WaveShop.cs)
- 每局最多六个攻击槽。同名武器占用不同槽位，分别持有 `SkillDataSO` 运行实例和冷却计时器。`SkillManager` 仍按技能 key 向原版经验升级和宝箱暴露代表武器，同名多件时代表取最高等级。同一施法器由各计时器传入具体武器数据。[武器管理](../Assets/RGame/RoguelikeKit/Scripts/System/Skill/SkillManager.cs)
- 购买成功后扣费并清空该货位。出售按基础价乘当前阶数后折半取整，最少返还 1 金币。合成消耗一件同名同阶武器，保留件按原有属性升级表提高一阶，上限沿用该武器的既有配置。出售和消耗会取消对应施法计时器，武器栏在成功后重绘。金币、武器实例和货架属于当前单局。[计时系统](../Assets/RGame/RoguelikeKit/Scripts/System/TimeStep/TimeStepManager.cs)

## 局内物理配置

- `WaveEncounterConfig` 可指定固定步频率和敌人传感器过滤。Two-Wave Trial 使用 120 Hz。配置由 `WaveRun` 在开局准备阶段应用，波间暂停保留设置，胜利、死亡和主动离开恢复上一设置。场景销毁再走一次可重复调用的释放流程。[配置作用域](../Assets/SurvivalProtocol/Combat/CombatPhysicsScope.cs)
- 刷怪时将原先在 Default 层的敌人受击与近战触发器迁入 `EnemySensors`，敌人的实体层继续用于阻挡。对象回池归还原来的触发器层，下次原关卡从同一个池请求对象时可沿用模板配置。工程只登记层名，过滤关系在这一局内设置。[敌人脚本](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/BaseEnemy.cs)

## 近战局部分离

- 启用 `UseCrowdSeparation` 的遭遇将符合原 Enemy 层约束的近战追击刚体暂移到 `CrowdEnemy`。作用域沿用 Enemy 对其他层的碰撞关系，同时忽略 `CrowdEnemy` 自身的实体接触。攻击和受击触发器继续由 `EnemySensors` 管理。回池时解除登记、归还实体层和触发器层，并清零残留分离向量。[配置作用域](../Assets/SurvivalProtocol/Combat/CombatPhysicsScope.cs) · [近战生命周期](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/MeleeEnemy.cs)
- `CrowdSeparation` 每秒在固定步里约重建 30 次空间网格。每格储存位置坐标之和与人数，单个敌人只检查周围九格。同格先扣除自身，完全共点用实例 ID 生成有界分离方向。分离与原追击向量合并后限制到原最大移动速度。空间复杂度为 O(N)，单次重建与转向总耗时为期望 O(N)，相邻桶再密集也无需逐对枚举。位置缓冲和桶跨帧复用，回收登记使用交换删除。[空间网格](../Assets/SurvivalProtocol/Combat/CrowdSeparation.cs)

## 自动攻击索敌

- `EnemySystem` 单次扫描登记表，过滤未就绪、停用和正在溶解的敌人。范围沿用各武器的 XY 矩形半宽，边界排除在外。按 XY 平方距离保留至多 10 个候选，同距沿用敌人登记顺序。施法器与连锁投射物各自复用结果缓冲，查询使用栈上的固定长度距离缓冲。[目标查询](../Assets/RGame/RoguelikeKit/Scripts/System/Enemy/EnemySystem.cs)
- 近敌弹发射时对准受击碰撞器的中心，沿首次方向飞行，并由碰撞区确认伤害。溶解中的受击区不会消耗近敌弹。随机攻击从最近候选中抽取不同活敌。其特效 Prefab 使用 `SkillBase` 恢复回池前被淡出 Tween 改动的 Sprite 透明度。[近敌弹](../Assets/RGame/RoguelikeKit/Scripts/System/Skill/Skill/Sport/ToNearestSkill.cs) · [随机攻击](../Assets/RGame/RoguelikeKit/Scripts/System/Skill/SkillCast/RandomSkillCast.cs)
- 连锁弹每次实际命中后才推进，以当前位置选择最近的未命中活敌。如果当前目标死亡或停用，连锁弹重新索敌。一次最多伤害 3 个不同敌人，无目标或总飞行时间达到 10 秒时回池。[连锁弹](../Assets/RGame/RoguelikeKit/Scripts/System/Skill/Skill/Sport/ChainSkill.cs)

## 高负载 Physics2D 调度

- `StageManager.ActiveEnemyCount` 沿用刷怪、死亡回收和主动退场共用的计数。已经进入死亡动画、仍在物理世界中的敌人计入负载，回池后扣除。`WaveRun` 在 `LateUpdate` 读取本波计数，物理作业模式在当帧固定步结束后切换。[刷怪管理](../Assets/RGame/RoguelikeKit/Scripts/System/Stage/StageManager.cs) · [波次流程](../Assets/SurvivalProtocol/Waves/WaveRun.cs)
- Two-Wave Trial 的 `PhysicsJobsEnemyThreshold` 配置为 2000。达到阈值时启用 Physics2D 多线程与一致性排序，低于入场阈值的 80% 时退出。项目原先启用多线程时继承原配置。波间清场回到原作业选项，胜利、死亡、主动退出和销毁走同一个释放路径。[作业选项作用域](../Assets/SurvivalProtocol/Combat/CombatPhysicsScope.cs)

## 集中追击与距离分步

- Two-Wave Trial 的 `CrowdMovement` 设为 `DistanceStaggered`。同一 `CrowdSeparation` 负责 30 Hz 的局部分离和近战移动调度，每个物理步只读取一次玩家位置。9 个单位内每步计算追击，外侧的近战敌人按登记顺序轮流分进四组，每组每四个物理步更新一次。未轮到的步继续保持刚体速度，由 Physics2D 正常模拟碰撞。
- 新登记的近战敌人首次立即计算移动，跨入近距离后恢复每步更新。分步时按距上次更新实际经过的固定时间推进瞬移冷却。连续同向时略过重复的缩放写入。死亡中的敌人停止更新，回池解除登记并清除分步计时。集中驱动时，每个近战组件的 `FixedUpdate` 只检查驱动模式。原关卡使用各敌人的固定步入口，远程和冲锋敌人沿用原控制器。[群体调度](../Assets/SurvivalProtocol/Combat/CrowdSeparation.cs) · [近战移动](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/MeleeEnemy.cs)
- 索敌缓存的是敌人 `Transform` 引用。每次查询先读取实际 XY 位置并检查严格范围，再读取可受击状态，继续使用有界 Top-K。受击区、死亡生命周期及查询时刻的实际位置沿用原接口。[目标扫描](../Assets/RGame/RoguelikeKit/Scripts/System/Enemy/EnemySystem.cs)

## 接触驱动的近战武器

- Two-Wave Trial 通过 `ContactDrivenMelee` 为登记进群体驱动的近战敌人启用该模式。武器触发器全程保留。玩家受击区进入时由触发回调绑定实际的 `PlayerHit`，并开启武器 `FixedUpdate`。离开后清除目标并暂停武器更新。Unity 6 的 2D 触发回调可以通知已停用的脚本组件。[近战武器](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/Weapon/EnemyMeleeWeapon.cs) · [Unity API](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/monobehaviour/ontriggerenter2d)
- 武器复用原攻击间隔。在场期间按当前固定时钟计算离开后的已过时间，对象回池时清掉接触并恢复 Prefab 的更新状态。逐步模式同样在停用时清掉接触引用。原关卡和远程武器沿用逐步更新入口。[原攻击流程](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/Weapon/BaseEnemyWeapon.cs)
- 独立压力场景的 `mixed` 模式用原 Fighter、Slime、ToNearestSkill 和对象池。玩家按原压测轨迹移动，模拟固定频率发射三枚近敌弹，并定期引入可复现的近身接触。死亡回调完成后挂起补充，在下一个物理步重新从池中取出敌人。[混合压力负载](../Assets/SurvivalProtocol/Performance/CombatWorkload.cs)

## 封锁区目标战

- 波次可选 `Objective`，由 `StageManager` 注册目标 Prefab，并沿现有敌人登记、自动攻击查询和池回收路径运行。目标死亡动画完成后，`WaveRun` 在下一次更新结算并清理本波。目标波使用击杀条件，限时波使用既有计时和清场条件。[波次流程](../Assets/SurvivalProtocol/Waves/WaveRun.cs)
- `LockdownEnemy` 复用 `BaseEnemy` 和 `EnemyHit`。Prefab 配置各阶段的血量门槛、预警时长、半径和伤害。预警开始时锁定攻击类型和世界落点，固定步推进状态。重叠圈对同一玩家只结算一次，回池关闭预警。[目标状态机](../Assets/SurvivalProtocol/Waves/LockdownEnemy.cs)
- Lockdown Sector 复用地图生成器和共享 Addressables 配置组。工业地砖使用独立 `MapConfigSO`。本关按固定步限制玩家下一步位置，并绘制 28 × 20 单位的可见边界，让预警留在镜头内侧。地图列表按条目首选高度展开，目标名、血条、阶段和预警复用波次 HUD 的 Canvas。[关卡配置](../Assets/SurvivalProtocol/Waves/Config/Lockdown/LockdownSector.asset)

## 无尽封锁

- `EndlessEncounterConfig` 配置波长、首领间隔、敌人解锁时间、刷新速率和场上数量上限。选择无尽地图后，`WaveRun` 使用 `StageManager` 的手动刷怪入口，沿用敌人登记、碰撞、索敌和对象池。首领算入场上总数，达到上限时清空刷怪预算。[无尽配置](../Assets/SurvivalProtocol/Waves/EndlessEncounterConfig.cs) · [波次流程](../Assets/SurvivalProtocol/Waves/WaveRun.cs)
- 威胁等级按累计有效战斗时间计算，增长作用于新生成的敌人。普通敌人通过 `BaseEnemy` 增加生命、攻击与移速，回池时撤回本次加成。首领使用本次出生生命作为阶段阈值的基准，预警攻击也读取本次攻击加成。[敌人基类](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/BaseEnemy.cs) · [首领行为](../Assets/SurvivalProtocol/Waves/LockdownEnemy.cs)
- 死亡或主动结束时将当前局的时间、完成波数、击败首领数交给原有结算面板，返回后清除该次统计。武器货架和装备栏从 `SkillDataSO.SkillIcon` 取图，交易成功后随现有商店数据刷新。[结算](../Assets/RGame/RoguelikeKit/Scripts/UI/MainMenu/GameEndPanel.cs) · [商店界面](../Assets/SurvivalProtocol/Waves/WaveRunView.cs)

## 维修员与菜单入口

- Field Technician 作为第四张角色卡追加到现有 Prefab，原有两条解锁存档位保持索引。角色卡以 `Button.onClick` 驱动解锁核对、当前选择、高亮和详情，选择仍通过共享 `LevelAndCharacterSO` 传到 `LevelGenerator`。[角色面板](../Assets/RGame/RoguelikeKit/Scripts/UI/MainMenu/CharacterSelect/CharacterSelectPanel.cs)
- `LevelManager` 开局重置共用属性。维修员 Prefab 在 `Player.Start` 广播出生前增加当前和最大生命，然后沿已有升级事件装备 `ChainArc`。`GamePlay` 注册独立的技能配置和施法键，复用 `ChainSkillCast` 及原连锁弹预制体的命中和回收路径。技能参数存于共享 Addressables 配置，菜单的角色选择资产仍位于已有数据目录。[角色入口](../Assets/RGame/RoguelikeKit/Scripts/Game/Player/Player.cs) · [Chain Arc 配置](../Assets/RGame/RoguelikeKit/ScriptableObjects/DataSO/Skill/AttackSkill/ChainArc.asset)
