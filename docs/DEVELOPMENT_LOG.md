# 开发日志

## 2026-12-01 · 原版基线

- 核实本机 Unity `6000.0.58f2`、实际依赖、入口场景、第三方插件及当前 Git 状态。
- 在独立副本完成 Unity 干净导入、Addressables 内容构建、Windows x64 构建和实际窗口测试。使用独立的公司名隔离测试存档。记录详见 [基线报告](BASELINE_REPORT.md)。
- 调整 `.gitignore` 中本地笔记目录的命名，避免 Windows 的 `core.ignorecase=true` 将 `docs/` 排除。增加实际 Addressables 设置目录下生成的内容状态文件忽略规则。
- 建立中文项目文档。项目运行文件维持现有版本，Git 方案记录在基线报告。

## 2026-12-01 · 架构盘点

- 记录用户确认原工程 Play Mode 验收通过，完成阶段 1。
- 核对 C#、场景与 Prefab 序列化数据、SO 资产和事件连接，梳理启动、战斗、结算、对象池与存档路径。两张演示关卡共用地图和刷怪配置，三名角色共用初始玩家属性配置并各有开局技能。
- 记录运行时固定步长、目标全表查询、地图对象数量、跨局对象池与订阅等验证点。现阶段结论来自源码和既有基线日志。
- 比较 2D、2.5D 和 3D，提出沿用 2D Built-in 的首版方案，更新分阶段验收与性能采样方案。本阶段交付为文档，运行时代码和场景未改动。

## 2026-12-01 · 本地基线、回收修复与两波次原型

- 初始化本地 Git，提交已验收源文件和资源并打标签 `baseline-original-6000.0.58f2`（`bedffb4`）。未配置远程。通过 Unity Editor API 创建独立性能场景和原型配置，并向原关卡选择 Prefab 追加一个引用。
- 同一个生命周期探针连续三轮让原版 Ghost 超时。修复前，每轮池的活跃数归零时敌人仍留在登记表，退场后连续两次取回同一实例，而且没有完成信号。修复后，同样三轮均正确摘除，恢复取到不同实例，并各发出一次完成信号。探针可用基准 Player 的 `-combat-lifecycle -combat-output <JSON路径>` 复现。
- 统一死亡与主动退场的摘除，拒绝重复入池，使同配置的二次注册可重复调用安全。补对称的场景和经验事件解绑，停止回收对象的溶解和受击动画，并等待原关卡的随机刷怪段结束再发胜利信号。
- 准备、战斗、波间补给与退出由 `WaveRun` 驱动。两波时限分别为 14 和 18 秒，清空所有已排程敌人可提前结算。固定补给为 10 金币修复最多 25 点生命。HUD 按金币变化刷新，暂停期间也可见余额。随机货架、武器交易与成长仍按后续增量实施。
- Windows 初版从菜单卸载后失去选中的 Two-Wave Trial 配置。诊断显示共享选择对象的 ID 未变，但原型配置已随菜单专属依赖一起卸载。把新配置目录加入已有 Addressables `ScriptableObjects` 分组后，Player 在战斗场景仍读取到正确配置。
- 专用压力 Player 与原型游戏 Windows x64 构建均成功。GUI 通过鼠标进入原型，经历两次自然升级、波间修复、第二波和胜利。最终自动验证覆盖原版升级弹窗暂停恢复、补给扣费与回血、两波胜利、退出、死亡回菜单和原关卡刷怪与重开。原型 Player 使用隔离存档目录。
- 性能场景按 100 和 500 个同时存活敌人各采样 3 次。500 个时低于扩容阈值，主要开销在 Physics2D。[性能报告](PERFORMANCE_REPORT.md)列出了原始样本位置和可复现参数。基准 Development Player 退出时出现 ComputeBuffer 清理警告，未中断采样或生命周期验证。
- 修复前后探针、逐帧采样和 `stage3-acceptance.txt` 位于 `Results/`。原工程仍使用 Unity 6000.0.58f2 和 Built-in。

## 2026-12-01 · 波间商店与武器成长

- Two-Wave Trial 第一波结算后从六种原版攻击技能中抽出三种武器。初始刷新费 4 金币，每次成功刷新增加 2 金币。出售按基础价和阶数返还，合成消耗另一件同名同阶武器。回血补给仍为 10 金币恢复最多 25 HP。
- 攻击武器按槽保存独立运行数据和施法计时器。合成沿用原技能的升级表，出售和合成消耗会取消相应计时器。战斗 HUD 由当前武器列表刷新，回收的技能对象清理残留回调和视觉状态。
- Windows 实际窗口通过购买、刷新、同名武器合成、出售和第二波胜利。自动测试核对固定种子货架序列、余额不足、满槽、材料不匹配和重复提交。自动施法用例用隔离金币和生命值构造边界，用实际计时器和池对象验证购买武器能施法、已售武器停止施法。也复测了原版地图刷怪和宝箱进化，进化保留原武器计时器，并通过原版死亡回菜单路径。
- 本地验证记录中， `acceptance.txt` 为最终自动验收，`shop-combined.png` 和 `shop-win.png` 为实际窗口截图。Unity 版本、渲染管线和包版本沿用上一阶段。本次未重新采集性能数据。

## 2026-12-01 · 固定步长与敌人传感器

- 沿用原有 Windows 压力场景，在 500 敌人下执行七种配置各三次。区分降低固定频率、过滤敌人传感器与关掉敌人实体自碰撞的作用。240 Hz 原设置 1.98 FPS，120 Hz 加过滤 181.08 FPS。1000 个同设置敌人的 FPS 中位数 1.69，按 30 FPS 阈值停止扩容。参数、范围和逐帧记录见[性能报告](PERFORMANCE_REPORT.md)。
- 通过 Editor API 在空闲的第 10 层登记 `EnemySensors`，在 Two-Wave Trial 配置 120 Hz 和传感器过滤。场景保留实体阻挡和玩家受击、武器触发的层间交互。回池归还敌人触发器原层，胜利、死亡、主动离开和销毁均恢复物理设置。原版关卡保持原配置。
- 构建 Windows x64 游戏和基准 Player。自动游戏回归覆盖实际输入移动、敌人近战触发伤害、玩家投射物触发击杀、Buff 周期及到期、经验拾取和升级暂停。商店验证复测金币、六槽上限、武器合成及施法。还核对胜利、主动退出、死亡后物理设置恢复，回到原版关卡后验证其触发器层、宝箱进化和退出。Ghost 超时回池探针三轮通过。
- 游戏验收见 `physics-acceptance.txt`，池回归见 `lifecycle.json`。继续沿用 Unity 6000.0.58f2、Built-in、既有包依赖和项目默认 Physics2D 碰撞矩阵。

## 2026-12-01 · 近战局部分离

- 用相同的 120 Hz 和传感器过滤跑完 1000 敌人的三种模式，各重复三轮。硬碰撞 1.76 FPS，关闭同类实体碰撞 210.29 FPS，加空间网格局部分离 225.37 FPS。同一模拟时刻近邻对由 86 对降为 5 对。3000 个敌人扩容得到 2.18 FPS，本轮在此停止。[性能报告](PERFORMANCE_REPORT.md)
- 通过 Editor API 登记 `CrowdEnemy` 层。在 Two-Wave Trial 为近战追击敌人启用 30 Hz 局部分离。退出时恢复碰撞配置。原关卡继续走原有物理和刷怪路径。
- Windows x64 游戏与基准 Player 构建成功。网格探针通过单体、负坐标、越格、半径外、1 万个共点和清格测试。完整游戏回归覆盖玩家移动、双方命中、Buff、经验、商店并验证回池后恢复实体层与触发器层。另复测胜利、死亡、主动退出的设置恢复，以及原关卡运行和宝箱进化。原 Ghost 回池探针三轮通过。
- 验收与逐帧 JSON 保存在本地验收目录。游戏记录为 `crowd-acceptance.txt`，网格探针为 `crowd-probe.json`，原回池探针为 `lifecycle.json`。

## 2026-12-01 · 自动攻击索敌修复

- 以 `c46414d` 构建 Windows 对照 Player。在 Two-Wave Trial 用实际 Slime 和施法器复现死亡动画内占用近敌候选、近敌弹被死亡受击区挡掉，以及连锁弹漏掉重叠敌人和换目标滞后。随机攻击原 Prefab 使用 `PoolMono`，在当前的武器注册路径中无法装备。
- 把受击资格与登记、死亡动画和回池分开。查询仅保留最近活体，严格排除 XY 范围边界，同距按登记顺序。近敌弹朝受击区中心发射并穿过死亡受击区。连锁按实际碰撞命中推进，最多命中三个不同敌人。通过 Unity Editor API 给随机攻击 Prefab 换用 `SkillBase`，原 Prefab GUID 和根对象引用保持有效。
- 施法路径复用结果列表，并以定长缓冲维护距离，省去每次创建候选列表和全量排序。本轮未采集独立的查询耗时、GC 或整帧性能对照。
- Unity `6000.0.58f2` 的 Windows x64 构建和复测记录保存在本地验收目录。构建日志为 `acceptance-build.log`，改动前对照为 `Results/targeting-baseline.txt`，专项验证为 `Results/targeting-final.txt`。
- Windows Player 以 `-targeting-smoke` 验证空目标、范围边界、同距、死亡动画、近敌弹实际命中、随机攻击装备和特效回池、连锁三次命中与途中换目标。另以 `-physics-smoke` 复测移动、战斗命中、经验升级、波间商店、胜负和原关卡宝箱进化，记录见 `Results/game-final.txt`。

## 2026-12-01 · Physics2D 多线程与高负载切换

- 以 `39421b1` 为可恢复基线。在独立 Windows 压力场景对照离散检测、触发形状数量、固定步频率和 Physics2D 作业选项。正式对照各三轮，均用 120 Hz，并保留完整的敌人碰撞形状和过滤规则。3000 敌人从 2.71 到 41.58 FPS 中位数，5000 敌人多线程为 2.09 FPS，按 30 FPS 门槛停止扩容。[性能报告](PERFORMANCE_REPORT.md)
- Two-Wave Trial 以活跃敌人数启用多线程及一致性排序，2000 个启用，低于 1600 时恢复。WaveRun 在显示帧末评估阈值。通过 Unity Editor API 保存遭遇配置，保留引用和 GUID。既有的项目级作业选项由局内 `CombatPhysicsScope` 保存和恢复。
- Unity 6000.0.58f2 的独立基准和游戏 Windows x64 构建成功。三轮压力采样、汇总和开关探针位于 `Results/`。开关探针覆盖入场阈值、退出滞回、重复启用、销毁恢复和继承既有多线程设置，Ghost 回池探针三轮通过。
- 游戏回归分别使用正式阈值和测试阈值 1，覆盖移动、实际触发命中、升级、商店、波间恢复及退出恢复。初版验收脚本首次发现敌人时即移动刚体，默认模式未观测到受击。复测等待敌人初始化并用触发器中心对齐。索敌同距用例固定世界坐标并关闭测试敌人的刚体插值。游戏记录为 `game-default-final.txt`、`game-jobs-final.txt`，索敌记录为 `targeting-regression-r*.txt`。

## 2026-12-01 · 集中追击与实时索敌

- 以 `d50d804` 为可恢复基线。近战驱动复用局部分离的活跃列表，由 `CrowdSeparation` 共用玩家位置并分四步计算远处意图。9 个单位内每物理步更新，回池清理分步时钟。使用 Unity Editor API 保存 Two-Wave Trial 的分步配置，原关卡继续使用逐敌更新。
- 同一 Windows Development Player 做三轮 A/B。3000 敌人从 43.75 到 66.58 FPS 中位数，5000 敌人从 2.15 到 2.38 FPS。5000 的集中全量组有一次在结果落盘后异常退出，正式统计采用复跑。压力场景的碰撞形状、传感器和物理频率与上轮相同。[性能报告](PERFORMANCE_REPORT.md)
- 索敌缓存 Transform 引用并提前做 XY 范围判断。用同一 5000 敌人快照复现旧扫描，单次查询从 0.59 到 0.39 ms，三条路径在 128 个查询中心均返回相同目标和顺序。快照网格在 6 次共用查询时包含重建耗时为 0.70 ms，当前战斗继续实时扫描。
- Unity 6000.0.58f2 下构建 Windows 游戏和 Development Player。移动验收核对四组远处追击逐步轮转、进入近处恢复每步更新、命中、回池和原关卡。快照、空间网格、Ghost 退场及 Physics2D 切换探针都在隔离 Player 中运行，日志与原始采样位于 `Results/`。

## 2026-12-01 · 近战空转与混合战斗压测

- 以 `bede27c` 为可恢复基线。Two-Wave Trial 的群体近战武器保留攻击触发器，接触玩家时启用武器更新，脱离时休眠。沿固定时钟计算空闲期间的冷却。回池恢复 Prefab 原状态，两个武器模式都在停用时清理接触。
- 压测新增近战脚本计时、Physics2D 形状、变换同步与宽相计数。5000 个敌人的纯追击三轮对照中，保留两个触发器时接触驱动为 6.32 FPS，逐步更新为 2.51 FPS。仅保留受击触发器的诊断组为 25.26 FPS，正式玩法保留完整触发器。
- 用 Editor API 保存混合基准场景与 Two-Wave Trial 配置。初次 1000 敌人混合试跑只观测到敌人受伤，加入可复现的近身接触后再采样。后续排除了死亡溶解期和池清理不一致的早期试跑。最终混合模式用实际武器、伤害特效、掉落和回池补刷，并记录双方伤害和每轮存量。[性能报告](PERFORMANCE_REPORT.md)
- 最终混合 3000 对照的 FPS 中位数为 53.97 和 65.63，1000 对照为 220.95 和 226.85。默认和强制多线程 Windows 游戏分别通过武器接触唤醒、离开暂停、冷却跨空闲期、回池恢复、波次和原关卡回归。专项索敌也重新运行。游戏记录、生命周期探针与逐帧压测位于 `Results/`。

## 2026-12-01 · Lockdown Sector

- 以 `70d7adf` 为可恢复基线。通过 Editor API 新增独立关卡入口、48 × 40 工业地面、两个目标敌人的 Prefab 和配套配置。保留限时 Two-Wave Trial，两张演示关卡使用原有入口。
- 巡逻哨机使用锁定落点。反应堆守卫在 66% 和 31% 血量时依次切换为锁定落点和双重脉冲。引入可选目标波，在目标死亡动画结束后结算。HUD 提供目标血量、阶段和预警。
- Windows 画面检查发现玩家移到地面边缘时原摄像机约束会裁掉攻击圈。封锁区加入可见的 28 × 20 单位活动边界。地图选择原内容区固定高度，新增条目后改用 Content Size Fitter 计算滚动范围。
- 敌人图集 `Assets/SurvivalProtocol/Waves/Config/Lockdown/LockdownEnemies.png` 使用内置 ImageGen 生成并保留原始透明通道，通过 Unity Sprite Editor 按两块裁切区域导入。地砖由 Editor 像素图案生成。目标敌人的命中、溶解材质和对象池复用模板现有资源。
- 在 Unity 6000.0.58f2 构建 Windows x64 Player。固定种子的空存档回归用虚拟键盘驱动 Fighter，经关卡滚动选择、自动攻击、商店修复和实际购买武器完成两波并返回主菜单。专项验证覆盖活动边界、躲圈免伤、Boss 阶段切换、双圈重叠只扣一次血、暂停和退出回池。Two-Wave Trial 与原关卡回归通过。对应记录为 `verified-trade.txt`、`playable-rules.txt` 和 `playable-trial.txt`。

<details>
<summary>敌人图集的 ImageGen 提示词</summary>

Use case: stylized-concept. Asset type: Unity sprite atlas for an original 2D top-down industrial survival arena. Single square sheet with two isolated full-body enemy sprites side by side, centered separately at one-quarter and three-quarters canvas width. LEFT: compact amber and copper hover drone with two shoulder thrusters and a bright triangular cyan scanning lens, security-patrol silhouette. RIGHT: larger bulky dark-titanium ground robot reactor warden with four compact support feet, layered armor and a single bright red concentric reactor core, unmistakable heavy square silhouette. Straight front-facing three-quarter overhead view with tops and fronts both visible, crisply outlined, hand-rendered 2D game art, strong light/dark values, simple angular shapes for readability at 48 to 96 pixels. Match art direction between the two. Genuine transparent background, no scene, precisely empty vertical gutter across whole canvas at center, each subject contained fully in its own half with generous padding on every edge. No floor shadows, labels, text, effects outside the silhouettes, logos, borders, or extra sprites.

</details>

## 2026-12-02 · 维修员与 Windows 候选版

- 以 `56c2d7d` 为可恢复基线。Field Technician 作为第四名角色从空存档直接可选，旧角色的存档位沿用原有顺序。进入关卡后 `Player.Start` 在广播出生前加 20 点当前和最大生命。起始 `ChainArc` 有独立的 `SkillDataSO` 和施法注册，复用 `ChainSkillCast`、原预制体和三目标跳转。原版 `ChainSkill` 实战起步过慢，最终 Chain Arc 基础冷却 2.15 秒、基础伤害参数 11，原技能配置沿用原值。
- 统一标题、主菜单按钮、角色卡片和地图列表的工业色板。实机画面发现主菜单场景给旧按钮留有位置覆盖，通过 Unity Editor API 重新写入这八个按钮的位置与尺寸。锁定角色的购买、实际选择和高亮统一在 `Button.onClick`，并修复主菜单 QUIT 缺少订阅及 Power Up 关闭事件的解绑。
- 维修员 Sprite 和机库菜单背景使用内置 ImageGen 生成。资产分别为 `Assets/SurvivalProtocol/Presentation/FieldTechnician.png` 与 `Assets/SurvivalProtocol/Presentation/ReactorHangar.png`。维修员图像保留透明通道，通过 Unity Sprite Editor 设定裁切、像素尺寸和使用引用。新增两段移动与待机动画。
- 首次解压测试发现打包脚本在 Windows 长路径下跳过两个 Addressables bundle。改用短路径归档并逐文件校验后，ZIP 的 266 个文件和九个 bundle 均通过解压核对。缩短地图条目后，640 × 480 窗口里四个关卡都可直接点击。候选 Player 从解压目录经实际鼠标选择维修员和封锁区，键盘移动并命中目标，主菜单 QUIT 正常退出。退出日志仍有模板的 ComputeBuffer 清理警告。
- Unity `6000.0.58f2` Windows x64 的验收和候选构建均无构建错误。带探针的 Player 用空存档通关，观测到维修员的 120/120 HP、首波电弧实际命中、商店扣费与装备、Boss 三阶段和胜利。通关后同进程切回 Fighter，验证 100/100 HP 和原始武器。Fighter 的 Two-Wave Trial、原版地图刷怪及宝箱进化通过回归。测试与截图保存在本地验收目录。候选 ZIP 与 SHA-256 文件另行归档。

<details>
<summary>维修员与机库的 ImageGen 提示词</summary>

Use case: stylized-concept. Game asset for Survival Protocol. One isolated full-body sprite of an original industrial maintenance technician, three-quarter overhead front view for a 2D arena. A compact adult figure in an off-white industrial pressure suit, dark graphite boots and gloves, dull teal armored tool backpack, one cyan headlamp on a broad rounded work helmet, opaque dark face visor, restrained safety orange cuffs. Holding a compact short industrial pulse tool close to the torso. Head and boots clearly readable at 64 pixels. Centered upright neutral stance, symmetrical weight, strong silhouette, crisp contour, hand-painted game illustration and subtle edge highlights. Wide empty transparent padding around all sides, genuine transparent alpha, no shadow, no scene, no UI, no text, no extra subjects.

Use case: stylized-concept. Wide 16:9 main menu background art for a 2D industrial survival arena game. Dark maintenance hangar in a sealed reactor sector, low camera looking through steel bulkheads, teal utility lights and amber hazard lamps, mist and visible industrial conduits, a single circular reactor hatch on the right behind the walkway. Place most visual detail and the hatch in the right two-thirds. The left third has exceptionally dark deep-navy negative space for a live title and controls; preserve contrast also at top center. Premium cohesive hand-painted videogame concept art, grounded materials, limited graphite, blue-green and amber palette, crisp silhouettes and no blown out lights. No characters, no text, no letters, no logo, no graphics or UI.

</details>

## 2026-12-02 · 冷启动验收与作品集

- 重新校验并解压 RC1。Windows 11 26200、Ryzen 9 7945HX、RTX 4060 Laptop、约 15.7 GiB 内存，使用 D3D11 和 640×480 窗口。在本机现有 Windows 用户下临时移走候选版游戏存档，用真实鼠标和键盘设定主音量及伤害显示，再以维修员通关并入账 82 金币。从确认地图到胜利约 32 秒。RC2 从空档重复验证，额外经历升级弹窗，通关入账 80 金币。两轮都在重启后从 UI 核对设置、从存档核对金币，并逐字节恢复原文件。本轮未覆盖另一台 PC、另一 Windows 用户或不同 GPU。[候选版说明](RELEASE.md)
- 从固定种子的验收 Player 捕获 1280×720 实机内容，剪成 84.17 秒 H.264 MP4。片中标注脚本输入和慢放，展示武器交易、Boss 阶段和胜利。片尾数据源为阶段 4.3.3 的六份原始采样，本阶段未重新跑性能压测。视频全程解码通过，并抽检关键画面。[演示](../Media/SurvivalProtocol-Demo.mp4) · [一页技术说明](TECHNICAL_BRIEF.md)
- RC2 保留 RC1 的运行库、游戏程序和九个 Addressables bundle，新增原版 DOTween `1.2.765` 厂商存档和对应源码说明，更新试玩及署名文本。对比校验了 RC1 中 265 个原文件及 RC2 解压后的全部 268 个文件。通过上游 Git 树核对了 86 个美术源文件的出处，素材逐项授权资料仍待齐备。[授权盘点](RELEASE.md)
- RC2 ZIP、校验和及冷启动验收记录已在本地归档。

## 2026-12-02 · 中文界面与配乐

- 游戏内简介、角色及关卡、永久强化、设置、升级、商店、波次、Boss 预警和结算使用简体中文。复用既有 Unity Localization 表和 Addressables，迁移现有 Locale 与字符串表时保留 GUID。武器键、存档字段和战斗机理沿用原实现。OFL 中文字库同时用于 TMP 和运行时 UGUI。
- 主菜单、普通战斗和反应堆守卫使用三首可循环 CC0 配乐。维护合成源码，音频监听原有的主音量和音乐音量事件。新存档默认主音量 8、音乐音量 6，现有存档读取已有音量。首轮回归发现跳过整个空存档初始化会造成角色可提前解锁，修复后仅回填音量设置并沿用原角色和金币初始化。[配乐与字库署名](AUDIO_AND_FONTS.md)
- Unity 6000.0.58f2 Windows x64 的验证和发行构建均成功。空存档测试验证菜单音频有实际解码样本、音量可静音和恢复、战斗及守卫曲目依次切换、维修员可通关并返回主菜单。双波试炼和原有训练场回归覆盖中文升级、宝箱与失败结算。发行 ZIP 共 271 个文件、九个 Addressables bundle，逐文件比对解压 SHA-256。解压后的版本以实际鼠标和键盘完成选角、进图、移动及退出。测试记录和中文试玩包已在本地归档。

## 2026-12-02 · 无尽封锁与商店图标

- 以本地 `8094c2a` 为基线。关卡列表加入“无尽封锁”，循环两波各 30 秒的生存战与一波首领战。反应堆守卫和熔断哨兵交替登场。熔断哨兵沿用巡逻哨机的现有美术，新的首领配置依次启用定点标记、近身脉冲和双圈警报。
- 有效战斗时间每 15 秒增加一级威胁。新怪的生命、攻击、移速和生成密度分档提升，支援敌人随时间加入。场上敌人最多 96 个，首领波仍有支援敌人。波间补给、波前准备和升级暂停期间停止计时。首领曲目切换、金钱入账、主动结束和阵亡沿用现有流程。结算增加有效战斗时间、完成波数和首领击败数。
- 商店库存和装备槽读取现有武器图标，售空和空槽隐藏图标。通过 Unity Editor API 更新地图入口和结算面板，沿用已有资源 GUID，补齐简体中文字库。静态复核确认新关卡资源引用均唯一解析，新增 UI 所需汉字包含在运行时字体和 TMP 图集中。
- 检查首轮实机截图后，关闭了遮挡无尽统计的原版失败字样图片。重新构建后，从最终 ZIP 解压启动 Windows x64 Player。640×480 窗口用真实键鼠完成选角、首波生存、升级、购买、刷新和主动结算，核对购买后货架售空、装备槽新增同一图标以及三项统计可见。Unity 6000.0.58f2 的验证与发行构建均为零构建错误，归档 271 个文件和九个 Addressables bundle，解压后逐文件核对 SHA-256。
- 脚本化 Windows Player 回归分别在有效战斗 30 和 60 秒打开补给，在第 3 和第 6 波生成两名首领，验证体力和阶段阈值、预警、音乐切换、击败后回池及移除出生加成。两次首领击败后继续第 7 波，检查主动结算、重新开局、阵亡结算及返回双波试炼。首波使用普通生命值，随后给测试角色加临时生命并用命中接口推进首领阶段。刷怪上限在临时设为 3 的受控场景中验证。本轮未采集长期数值平衡数据和性能基准。
- 封锁区回归验证旧首领的阶段预警、重叠范围只命中一次、主动结束清理预警以及返回主菜单。退出 Windows Player 时仍出现已知的 ComputeBuffer 清理警告。最终构建、验收截图、试玩包和校验和已在本地归档。

## 公开源码整理

- 公开版保留 Unity 工程、现有资源 GUID、玩法与性能测试源码、项目实机截图与授权文件。排除上游宣传素材、未引用的示例资源和本地验收产物。
- 首次克隆后先运行 DOTween 恢复脚本。脚本校验固定版本的官方 ZIP，恢复所用的原版文件，与仓库保留的 Unity 元数据配对。
