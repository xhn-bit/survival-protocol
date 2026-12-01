# 性能报告

## 2026-12-01 · 原版压力基线

用原版 `MapManager` 生成 `Map1` 的 10,000 个地块，使用真实 `Slime` Prefab、原版 2D 碰撞和追击脚本。固定种子在半径 6 至 35 的范围生成敌人，全部追击同一个按固定步移动的目标。每 8 个固定步执行一次原版最近目标查询。目标没有参与受击，场景没有生成武器弹体或掉落，可保持同一并发存活数。该工况测量追击、拥挤碰撞、查询和渲染。

- AMD Ryzen 9 7945HX，RTX 4060 Laptop GPU，系统可用物理内存约 15.7 GiB，Windows「野兽模式」电源方案。Unity 6000.0.58f2，Windows x64 Development Player，D3D11，Built-in，1280×720，Ultra，VSync 关闭，目标 240 FPS，原版固定步长 `1/240` 秒。原工程编辑器保持在后台。
- 以基线标签 `baseline-original-6000.0.58f2`（`bedffb4`）为参考，采样 Player 使用修复前的池和战斗逻辑，额外加入专用场景和 Profiler 标记。地图生成单独计时。每种规模独立启动 3 次，固定种子 `2718`，各预热 5 秒、采样约 10 秒。初次隐藏窗口试跑的 Draw Call 为零，以下统计只使用可见窗口采样。
- FPS 取各次采样帧数除以实时时长后的中位数。帧时指标汇总全部有效帧，报 P50/P95，查询耗时为全部查询的加权平均。GPU 和 ProfilerRecorder 的帧末采样延迟可能不同，表中的分项用于各自的分布比较。

| 指标 | 100 个 Slime | 500 个 Slime |
| --- | ---: | ---: |
| 实际存活数，采样首尾 | 100 → 100 | 500 → 500 |
| FPS 中位数（3 次范围） | 239.95（239.91–239.95） | 1.89（1.88–1.90） |
| 帧时间 P50/P95，ms | 4.17 / 4.17 | 531.04 / 624.26 |
| CPU 主线程 P50/P95，ms | 1.11 / 1.45 | 494.00 / 603.56 |
| GPU P50/P95，ms | 0.38 / 0.43 | 0.63 / 1.07 |
| Physics2D P50/P95，ms/帧 | 0.45 / 0.60 | 494.87 / 588.27 |
| 敌人基础移动 P50/P95，ms/帧 | 0.037 / 0.062 | 14.24 / 15.89 |
| 固定步数 P50 | 1 | 80 |
| 查询次数，约次/秒 | 29.99 | 15.66 |
| 平均查询耗时，µs/次 | 34.11 | 99.07 |
| GC Alloc P50/P95，bytes/帧 | 640 / 2,128 | 100,004 / 104,288 |
| Unity 已用内存 P50，MiB | 162.52 | 184.28 |
| Draw Call P50/P95 | 83 / 149 | 325 / 341 |
| 地图生成和敌人实例化中位数，ms | 61.13 和 4.10 | 60.91 和 15.57 |
| 汇总帧数，有效 GPU 样本 | 7,200 / 7,200 | 58 / 46 |

500 个敌人时，每个显示帧消耗约 80 次固定步，Physics2D 是此工况的主要 CPU 开销。目标查询也变慢，但它在本次采样中的绝对耗时远低于物理模拟。原版三次采样均低于 30 FPS 扩容阈值，因此原版在 500 停止。58 帧足以指出明显卡顿，尾部百分位仍需更长的窗口复核。

逐帧 JSON 与日志保存在本地验收目录，正式采样文件名为 `combat-100-r*.json` 和 `combat-500-r*.json`。Unity 计数器说明见 [ProfilerRecorder](https://docs.unity.com/en-us/engine/6000.0/script-reference/unity/profiling/profilerrecorder) 和 [FrameTimingManager](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/frametimingmanager)。

## 2026-12-01 · 固定步长与碰撞对照

在商店提交 `c4dcf2b` 的运行逻辑上复测。使用相同 Map1、Slime Prefab、出生分布、移动公式、可见的 1280×720 D3D11 窗口、Ultra、240 FPS 上限与关闭 VSync 的配置。硬件与电源方案沿用原版基线。每组固定出生种子 2718、预热 5 秒，独立启动三次，每次采样约 10 秒。第二轮逆序执行候选配置。每模拟秒查询目标 30 次。过载时实际模拟进度和每现实秒查询数会下降，表中 FPS 是相同时长窗口内的端到端结果。

本轮添加了固定频率、敌人传感器过滤和敌人实体自碰撞三个实验入口。传感器过滤仅将原先处于 Default 的敌人受击与近战触发器暂移到 `EnemySensors`，排除它们对其他敌人受击、近战触发器及敌人实体的无效碰撞，继续保留与 Default 层玩家受击盒和武器的交互。敌人实体的碰撞层与阻挡规则照旧。单独关闭敌人实体自碰撞的变体用于对照。[Unity 碰撞层 API](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/physics2d/ignorelayercollision) · [Unity 固定步长说明](https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/physics-optimization/cpu/frequency)

| 500 个存活敌人 | 三次 FPS 中位数（范围） | 帧时间 P95，ms | Physics2D P95，ms/帧 |
| --- | ---: | ---: | ---: |
| 240 Hz，原始碰撞 | 1.98（1.85–2.07） | 614.96 | 578.60 |
| 240 Hz，过滤敌人传感器 | 31.00（28.81–80.77） | 72.98 | 65.32 |
| 240 Hz，仅取消敌人实体自碰撞 | 2.38（2.21–2.43） | 654.72 | 603.39 |
| 120 Hz，原始碰撞 | 12.21（5.27–37.34） | 291.64 | 273.21 |
| 60 Hz，原始碰撞 | 116.70（110.61–117.92） | 14.76 | 12.44 |
| **120 Hz，过滤敌人传感器** | **181.08（171.36–186.15）** | **7.49** | **5.57** |
| 60 Hz，过滤敌人传感器 | 202.09（198.87–206.89） | 7.84 | 5.80 |

| 指标 | 500 · 240 Hz 原设置 | 500 · 120 Hz＋过滤 | 1000 · 120 Hz＋过滤 |
| --- | ---: | ---: | ---: |
| 实际存活数，三轮采样首尾 | 500 → 500 | 500 → 500 | 1000 → 1000 |
| FPS 中位数 | 1.98 | 181.08 | 1.69 |
| CPU 主线程 P50/P95，ms | 466.97 / 588.04 | 5.70 / 7.48 | 584.35 / 672.15 |
| GPU P50/P95，ms | 0.40 / 1.28 | 0.53 / 1.19 | 0.87 / 1.27 |
| Physics2D P50/P95，ms/帧 | 486.18 / 578.60 | 4.07 / 5.57 | 557.23 / 618.23 |
| 固定步数 P50 | 80 | 1 | 40 |
| 每现实秒查询次数 | 16.17 | 30.02 | 14.21 |
| 每次查询平均耗时，µs | 101.48 | 123.70 | 201.51 |
| GC Alloc P50/P95，bytes/帧 | 99,912 / 103,776 | 672 / 5,336 | 114,084 / 116,000 |
| Unity 已用内存 P50，MiB | 184.30 | 172.72 | 191.13 |
| Draw Call P50/P95 | 325 / 341 | 351 / 693 | 651 / 709 |

本轮选择 120 Hz 加过滤接入 Two-Wave Trial，在 500 敌人的测试中维持更高模拟频率且尾部帧时接近 60 Hz 加过滤。1000 敌人的三次结果为 1.65、1.76 和 1.69 FPS，依照 30 FPS 扩容阈值停止，3000 至 10000 尚未采样。结果适用于这套 Slime 高密度追击场景。1000 个时的 Physics2D 仍是主要开销，三轮合计仅 54 帧，尾部百分位用于定位卡顿。帧末物理计数器读取上一个已结束的显示帧。无固定步的显示帧记录 0 物理耗时，GPU 不可用样本按缺失处理。

原始逐帧数据保存在本地验收目录。对照用 `500-*-r*.json`，扩容用 `1000-120-sensors-r*.json`。最终构建的 500 敌人同参数复测为 175.34 FPS，见 `final-profile-500.json`。两波次正式验证记录为同目录下的 `physics-acceptance.txt`。

## 复现

- 在 Unity 中打开 `Assets/SurvivalProtocol/Performance/CombatBenchmark.unity` 可直接 Play，默认 100 个敌人、10 秒预热和 30 秒采样。Inspector 的 Benchmark 组件可调整实例数。做渲染对照时，用 **Survival Protocol > Performance > Build Windows Benchmark** 构建专用 Development Player。该构建入口只打包性能场景。原游戏的 Build Profiles 场景表保留原有入口。
- 可见窗口运行命令如下。每组使用新的输出文件，再改 `-combat-count` 重测。

```powershell
& .\CombatBenchmark.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -combat-count 100 -combat-seed 2718 -combat-warmup 5 -combat-sample 10 -combat-output .\Results\combat-100.json
```

对照原设置时用 `-combat-fixed-hz 240`。复跑 Two-Wave Trial 的配置时用 `-combat-fixed-hz 120 -combat-filter-sensors`。实体自碰撞变体单独加 `-combat-ignore-bodies`，并使用不同输出文件。

## 2026-12-01 · 近战局部分离

在 `eef6355` 对照配置上继续使用 120 Hz 模拟、传感器过滤、Map1 和 240 FPS 显示上限。1000 个 Slime 比较同类近战实体硬碰撞、关闭同类实体碰撞和关闭后加入 30 Hz 局部分离。三组共用出生种子 2718、相同追击与相机、1280×720 可见 D3D11 窗口、Ultra 和关闭 VSync。分别独立运行三次，预热 5 秒，采样约 10 秒。第二轮逆序运行。各组的 GPU 数据仍来自可用帧，CPU 主线程和 Physics2D 的计数时刻沿用前节。

额外记录 Physics2D 的 `Total Contacts`、`Added Contacts` 与 `Total Callbacks`。接触数含碰撞和触发器。在第 480 个固定步开始时保存位置快照，对应约 4 个模拟秒。中心距离 <0.35 的近邻对和 <0.05 的几乎共点对由计时窗口后离线枚举，数值仅描述中心间距。[Unity Physics 2D Profiler 计数器](https://docs.unity.com/en-us/engine/6000.0/manual/unity2d/2d-physics/physics-2d-profiler/module-reference)

| 配置 | FPS（三次中位数及范围） | 帧时间 P95，ms | Physics2D P95，ms | 接触数 P50/P95 | 近邻对 / 几乎共点对中位数 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1000，实体硬碰撞 | 1.76（1.72–1.76） | 714.09 | 649.17 | 1474 / 5547 | 0 / 0 |
| 1000，关闭同类近战实体碰撞 | 210.29（207.35–212.10） | 6.71 | 2.71 | 0 / 0 | 86 / 3 |
| **1000，同层关闭＋局部分离** | **225.37（218.30–226.28）** | **5.72** | **1.39** | **0 / 0** | **5 / 0** |
| 3000，同层关闭＋局部分离 | 2.18（2.12–2.39） | 585.73 | 398.31 | 0 / 0 | 35 / 0 |

| 指标 | 1000 · 硬碰撞 | 1000 · 关闭碰撞 | 1000 · 局部分离 | 3000 · 局部分离 |
| --- | ---: | ---: | ---: | ---: |
| CPU 主线程 P50/P95，ms | 589.30 / 702.32 | 3.84 / 6.70 | 3.55 / 5.70 | 425.32 / 585.72 |
| GPU P50/P95，ms | 0.87 / 1.15 | 0.95 / 2.06 | 0.96 / 2.10 | 2.81 / 4.13 |
| 角色移动脚本 P50，ms/帧 | 17.36 | 0.51 | 0.47 | 74.87 |
| 局部分离平均耗时，ms/次更新（三轮范围） | — | — | 0.81–0.85 | 2.57–2.67 |
| 平均查询耗时，µs/次 | 211.40 | 242.70 | 198.28 | 571.94 |
| GC Alloc P50/P95，bytes/帧 | 114,080 / 116,016 | 648 / 17,624 | 648 / 9,464 | 362,724 / 366,240 |
| Unity 已用内存 P50，MiB | 191.28 | 185.92 | 186.14 | 254.17 |
| Draw Call P50/P95 | 647 / 707 | 669 / 1469 | 671 / 1439 | 1953 / 2007 |
| 固定步数 P50 | 40 | 1 | 1 | 40 |
| 三轮合计采样帧（有效 GPU 帧） | 55（50） | 6299（5776） | 6700（6130） | 68（63） |

1000 敌人的主要收益来自移除同类实体接触。局部分离额外减少了近距离重叠，提供软避让。它允许少量近距离穿插，与硬碰撞的间距不同。Two-Wave Trial 仅为近战追击敌人启用，保留玩家受击与武器命中所需的传感器。

3000 敌人的接触数 P50 与 P95 仍为零，Physics2D 和逐实体移动同时变重。下一轮先定位未产生接触时仍执行的模拟工作，当前记录尚未区分刚体与形状更新、变换同步及其他模拟环节的具体占比。依照 30 FPS 阈值本轮停在 3000。5000 和 10000 尚未进行此模式的渲染采样。

```powershell
& .\CombatBenchmark.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -combat-count 1000 -combat-fixed-hz 120 -combat-filter-sensors -combat-crowd separation -combat-seed 2718 -combat-warmup 5 -combat-sample 10 -combat-output .\Results\crowd-1000.json
& .\CombatBenchmark.exe -combat-crowd-probe -combat-output .\Results\crowd-probe.json
```

`-combat-crowd` 可取 `off`、`no-bodies` 或 `separation`。原始数据保存在本地验收目录，包括 1000 三组和 3000 扩容记录。交付构建的 1000 敌人同参数复测为 225.29 FPS、5 对近邻和 0 对几乎共点，见 `final-profile-1000.json`。

## 2026-12-01 · Physics2D 作业与扩容

从 `39421b1` 构建性能场景。沿用 Map1、Slime 出生规则、局部分离、敌人层过滤、硬件和电源方案。使用 Unity 6000.0.58f2、Windows x64 Development Player、可见的 1280×720 D3D11 窗口、Ultra、关闭 VSync 和 240 FPS 上限。种子为 2718。目标查询调用施法器共用的 `FillNearestEnemies`，复用结果缓冲。每个正式样本独立进程预热 5 秒、采样约 10 秒。每组运行三次，第二轮逆序。

### 3000 敌人变量筛选

下表为每个变体的一次试跑，预热 5 秒、采样约 8 秒。关闭碰撞器的变体仅用于定位成本，敌人移动和武器脚本继续运行。

| 配置 | 物理形状数 | FPS |
| --- | ---: | ---: |
| 120 Hz，原 Prefab，单线程 | 9000 | 2.75 |
| 120 Hz，切换离散检测 | 9000 | 2.35 |
| 60 Hz，原 Prefab | 9000 | 12.46 |
| 120 Hz，禁用近战攻击触发器，保留受击区 | 6000 | 15.40 |
| 120 Hz，仅保留刚体碰撞器 | 3000 | 68.20 |
| 120 Hz，原 Prefab，多线程和一致性排序 | 9000 | 49.70 |

减少形状后，接触数仍为零的工况也出现明显提速，说明过滤接触后形状相关的物理工作仍有成本。切换离散检测未见收益。正式 A/B 保留全部形状和原固定频率，仅切换 Unity Physics2D 的多线程和一致性排序。一致性排序用于处理顺序，并有额外排序成本。[Physics2D 作业选项](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/physics2d/joboptions) · [一致性排序](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PhysicsJobOptions2D-useConsistencySorting.html)

### 正式 A/B 与扩容

| 实际存活数（每轮首尾） | 单线程 FPS 中位数（范围） | 多线程＋一致性排序 FPS 中位数（范围） | Physics2D ms/固定步，单线程 → 多线程 |
| --- | ---: | ---: | ---: |
| 1000 → 1000 | 229.09（228.45–229.95） | 234.47（234.37–234.60） | 0.74 → 0.43 |
| 2000 → 2000 | 78.41（76.01–81.01） | 129.85（128.14–137.15） | 2.16 → 0.93 |
| 3000 → 3000 | 2.71（2.49–2.73） | 41.58（39.51–44.66） | 3.80 → 1.35 |
| 5000 → 5000 | — | 2.09（2.07–2.13） | 2.42（仅多线程） |

| 指标 | 3000 单线程 | 3000 多线程＋排序 | 5000 多线程＋排序 |
| --- | ---: | ---: | ---: |
| CPU 主线程 P50/P95，ms/帧 | 359.45 / 488.85 | 22.96 / 34.47 | 459.17 / 520.61 |
| GPU P50/P95，ms/帧 | 2.77 / 4.07 | 3.00 / 5.77 | 4.82 / 5.97 |
| Physics2D P50/P95，ms/帧 | 214.14 / 333.16 | 5.65 / 9.04 | 142.22 / 207.69 |
| 敌人移动 P50/P95，ms/帧 | 57.60 / 68.76 | 5.22 / 7.73 | 122.04 / 129.86 |
| 固定步数 P50/P95 | 40 / 40 | 3 / 4 | 40 / 40 |
| 接触数 P50/P95 | 0 / 0 | 0 / 0 | 0 / 0 |
| GC Alloc P50/P95，bytes/帧 | 28,936 / 32,368 | 2,176 / 3,416 | 34,564 / 45,077 |
| Unity 已用内存 P50，MiB | 250.92 | 220.03 | 262.39 |
| Draw Call P50/P95 | 1957 / 2083 | 1971 / 3774 | 3174 / 3230 |
| 平均目标查询，µs/次 | 631.04 | 659.87 | 1130.50 |
| 采样帧数（有效 GPU 样本） | 81（73） | 1260（1226） | 64（61） |

固定步均耗时为 Physics2D 耗时总和除以对应 Profiler 帧的固定步总数。3000 敌人的每步物理耗时下降约 65%，每显示帧的固定步也从中位 40 降至 3。5000 敌人超过本工况的负载预算，物理和逐实体移动均有较高开销，因此按 30 FPS 阈值停止扩容。10000 未采样。过载组有效帧较少，其百分位用于定位卡顿。压力场景持续追击和查询，未生成完整战斗的弹幕、掉落和伤害效果。

Two-Wave Trial 在 2000 个活跃敌人时启用多线程及一致性排序，低于 1600 恢复原作业选项。现有两波配置低于启用阈值。开关生命周期用单独探针和临时降低门槛的游戏回归验证。原版关卡沿用项目作业选项。

```powershell
& .\CombatBenchmark.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -combat-count 3000 -combat-fixed-hz 120 -combat-filter-sensors -combat-crowd separation -combat-physics-jobs sorted -combat-seed 2718 -combat-warmup 5 -combat-sample 10 -combat-output .\Results\3000-sorted.json
& .\CombatBenchmark.exe -combat-physics-jobs-probe -combat-output .\Results\jobs-scope.json
```

把 `-combat-physics-jobs sorted` 替换为 `-combat-physics-jobs project` 对照当前项目设置。筛选变体使用 `-combat-detection discrete`、`-combat-sensors hit-only`、`-combat-sensors none` 或 `-combat-fixed-hz 60`。原始逐帧数据和聚合结果保存在本地验收目录，包括 `screen-*.json`、`*-r*.json` 与 `summary.txt`。

## 2026-12-01 · 集中追击与距离分步

从 `d50d804` 更新移动和索敌后，用同一 Windows x64 Development Player 比较三个移动变体。沿用 120 Hz、Physics2D 多线程与一致性排序、原 Prefab 的碰撞检测和两个触发器、传感器过滤、局部分离、Map1、原硬件和电源方案。各组使用可见 1280×720 D3D11 窗口、Ultra、关闭 VSync、240 FPS 上限和种子 2718。各自独立运行三轮，预热 5 秒、采样约 10 秒，第二轮逆序。各组都使用优化后的实时索敌路径。

| 敌人数 | 移动模式 | FPS 中位数（范围） | 敌人移动 ms/固定步 | Physics2D ms/固定步 | CPU 主线程 P95，ms/帧 |
| ---: | --- | ---: | ---: | ---: | ---: |
| 3000 | 逐实体 | 43.75（35.94–51.38） | 1.06 | 1.37 | 34.34 |
| 3000 | 集中＋距离分步 | 66.58（63.74–69.89） | 0.59 | 1.38 | 24.86 |
| 5000 | 逐实体 | 2.15（2.13–2.16） | 1.68 | 2.52 | 503.84 |
| 5000 | 集中，每步更新所有近战 | 2.21（2.20–2.46） | 1.28 | 2.57 | 516.50 |
| 5000 | 集中＋距离分步 | 2.38（2.29–2.63） | 0.93 | 2.53 | 458.80 |

固定步指标按 Profiler 帧的固定步总数加权。集中模式每步共用玩家位置并避免重复缩放写入。分步模式在 9 个单位外让四组近战轮流更新意图。Physics2D 继续每步模拟完整的碰撞形状。4 模拟秒时，3000 敌人的中心近邻对中位数从 35 到 33，两组几乎共点数均为 0。

| 3000 敌人逐帧指标 | 逐实体 | 集中＋距离分步 |
| --- | ---: | ---: |
| GPU P50/P95，ms | 3.14 / 5.65 | 2.95 / 5.81 |
| GC Alloc P50/P95，bytes | 2120 / 3426 | 1456 / 2534 |
| Unity 已用内存 P50，MiB | 220.27 | 220.30 |
| Draw Call P50/P95 | 1969 / 3667 | 1967 / 3706 |
| 平均目标查询，µs/次 | 453.31 | 457.04 |
| 总帧数（有效 GPU 帧） | 1315（1287） | 2005（1889） |

5000 敌人保留 15000 个物理形状，三组接触数 P95 均为 0，仍未达到 30 FPS。固定步数中位数均为 40，选定方案的逐实体移动开销下降约 45%，每步物理模拟耗时基本持平。集中全量组有一次在写完采样后异常退出，正式统计使用复跑结果。追击压力场景未生成完整弹幕、掉落和伤害效果。

```powershell
& .\CombatBenchmark.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -combat-count 3000 -combat-fixed-hz 120 -combat-filter-sensors -combat-crowd separation -combat-physics-jobs sorted -combat-movement staggered -combat-seed 2718 -combat-warmup 5 -combat-sample 10 -combat-output .\Results\3000-staggered.json
```

`-combat-movement` 可取 `individual`、`batched` 或 `staggered`，后两种需要 `-combat-crowd separation`。逐帧 JSON、汇总和退出异常对照保存在本地验收目录。

### 索敌隔离测量

隔离 Unity Player 创建 5000 个实际 Slime 实例后暂停模拟，固定种子分布和 128 个查询中心，停用一个敌人检查过滤。旧扫描复现 `d50d804` 的先检查可受击状态路径，优化扫描调用实际战斗入口。快照网格每批重建一次，4 单位方格桶引用连续数组中的登记序号和 XY。单次查询只读取覆盖矩形的桶，Top-K 用登记序号解决同距顺序。三种方法在 128 组查询的实际结果和顺序一致。

| 同一快照上每批查询数 | 旧扫描 ms/批 | 优化扫描 ms/批 | 快照网格 ms/批（含重建） |
| ---: | ---: | ---: | ---: |
| 1 | 0.59 | **0.39** | 0.58 |
| 6 | 3.51 | 2.34 | **0.70** |
| 30 | 17.58 | 11.71 | **1.24** |

每种方法先预热，正式轮转四轮、每轮 36 批，取每批均耗时的中位数。用 `GC.GetAllocatedBytesForCurrentThread` 检查计时段，三组预热后记录均为 0 bytes。一次查询时采用范围优先的实时扫描。多次查询能共用同一安全快照时，快照网格值得继续评估。当前武器和连锁弹的查询分散在各自生命周期，运行时使用实时位置和受击状态。

探针为验证副本 `Assets/Stage3Validation/TargetQueryPerf.cs`，运行 `FinalBenchmark/CombatBenchmark.exe -combat-count 5000 -isolated-query-perf <输出JSON路径>`，结果为 `query-perf.json`。

## 2026-12-01 · 近战武器空转与混合战斗

以 `bede27c` 为基线。独立 Windows x64 Development Player 沿用 120 Hz、Physics2D 多线程与一致性排序、距离分步、局部分离、Map1 和种子 2718。使用可见的 1280×720 D3D11 窗口、Ultra、关闭 VSync 和 240 FPS 上限。每组独立进程预热 5 秒、采样约 10 秒，重复三次，第二轮逆序。

### 5000 个敌人纯追击

| 配置 | 物理形状数 | FPS 中位数（范围） | 近战武器 ms/固定步 | Physics2D ms/固定步 |
| --- | ---: | ---: | ---: | ---: |
| 逐步近战武器，两个触发器 | 15000 | 2.51（2.24–2.67） | 0.41 | 2.45 |
| 接触驱动，两个触发器 | 15000 | 6.32（5.68–8.81） | 0.00 | 2.35 |
| 接触驱动，仅保留受击触发器 | 10000 | 25.26（24.67–26.61） | 0.00 | 1.71 |

纯追击使用只有 `Player` 的目标，逐步武器会重复查找该目标上的受击组件。该对照同时反映空转回调和查找开销。正式玩法保留两个触发器，第三行仅供形状减量诊断。三组 `Broadphase Updates` 和 `Broadphase Pairs` 的 P95 记录为 0，`Transform Sync Colliders` P95 分别为 18.75、16.65 和 12 次每帧。删减 5000 个武器形状后，每步模拟时间仍明显下降，现有计数无法把收益归到某个物理子阶段。完整形状的 5000 个敌人低于 30 FPS，混合战斗在此规模前停止扩容。[Physics 2D Profiler 计数器](https://docs.unity.com/en-us/engine/6000.0/manual/unity2d/2d-physics/physics-2d-profiler/module-reference)

### 混合战斗工况

混合模式使用实际 Fighter 受击区、Slime 和 ToNearestSkill，覆盖受击闪烁、飘字、死亡溶解及 Exp40 掉落。每次 30 Hz 索敌最多发射三枚投射物，每模拟秒最多为四个已在场的 Slime 安排近身接触，确保低密度工况也能覆盖敌人攻击。死亡回池后在下一物理步补充。结束时校验活跃数与待补数之和，并要求实际产生玩家受伤、敌人死亡、活跃飘字及掉落。

| 敌人数 | 武器模式 | FPS 中位数（范围） | 武器 ms/固定步 | 投射物发射次数 | 敌人死亡数 | 玩家承受伤害 |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 1000 | 逐步 | 220.95（217.18–223.48） | 0.0346 | 900 | 410–421 | 160 |
| 1000 | 接触驱动 | 226.85（226.83–228.58） | 0.0006 | 900 | 415–416 | 160 |
| 3000 | 逐步 | 53.97（47.33–55.17） | 0.1017 | 900 | 445–447 | 428–440 |
| 3000 | 接触驱动 | 65.63（63.23–67.24） | 0.0025 | 900–903 | 441–446 | 440–464 |

| 3000 敌人逐帧指标 | 逐步 | 接触驱动 |
| --- | ---: | ---: |
| CPU 主线程 P50/P95，ms | 17.99 / 28.61 | 14.30 / 24.23 |
| GPU P50/P95，ms | 2.35 / 4.44 | 2.38 / 4.77 |
| Physics2D P50/P95，ms | 4.65 / 8.84 | 4.52 / 7.02 |
| 近战移动 P50/P95，ms | 1.80 / 3.41 | 1.74 / 2.88 |
| 接触总数 P50/P95 | 35 / 75 | 35 / 73 |
| GC Alloc P50/P95，bytes | 6316 / 31807 | 4690 / 26518 |
| Unity 已用内存 P50，MiB | 251.02 | 251.00 |
| Draw Call P50/P95 | 1784 / 3576 | 1785 / 3540 |
| 总帧数（有效 GPU 帧） | 1566（1484） | 1965（1869） |

混合 3000 的接触驱动样本中，活跃投射物、伤害飘字和经验掉落峰值分别为 25、102 和 264。逐步组的峰值为 24、101 和 266。回池补刷和玩家受伤在每轮均有发生。脚本成本下降主要来自停用空闲武器更新。5000 敌人的纯追击中，物理形状减量对模拟开销仍有明显影响。

```powershell
& .\CombatBenchmark.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -combat-count 3000 -combat-fixed-hz 120 -combat-filter-sensors -combat-crowd separation -combat-physics-jobs sorted -combat-movement staggered -combat-workload mixed -combat-melee-weapon contact -combat-seed 2718 -combat-warmup 5 -combat-sample 10 -combat-output .\Results\mixed-3000-contact.json
```

用 `-combat-melee-weapon fixed` 对照逐步武器。纯追击使用 `-combat-workload pursuit`，该模式可用 `-combat-sensors hit-only` 诊断形状减量。原始样本和汇总保存在本地验收目录，混合样本以 `final-mixed-` 开头。
