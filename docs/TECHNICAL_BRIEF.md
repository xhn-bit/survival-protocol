# Survival Protocol 技术说明

**项目**　Unity 6 / Windows x64 的 2D 生存竞技场。基于 Survivors Roguelike Kit 增量开发，加入封锁区、维修员、波间武器交易和三阶段 Boss。工程主要验证大规模敌人的生命周期、碰撞负载和脚本调度。

## 案例 · 接触唤醒近战武器

近战敌人仍保留原有 `Trigger Collider2D`。玩家受击区进入时，触发回调绑定 `PlayerHit` 并启用该武器的 `FixedUpdate`。离开后清除目标并暂停更新。下次接触时按固定时钟补算空闲时间，冷却按实际经过时间推进。敌人退场和回池会清除目标并恢复 Prefab 原状态。[近战武器实现](../Assets/RGame/RoguelikeKit/Scripts/Game/Enemy/Weapon/EnemyMeleeWeapon.cs)

## 实测 · 3000 敌人混合战斗

保持完整碰撞形状及传感器过滤。混合工况使用真实投射物、伤害、掉落、溶解和死后回池补刷。每次启动独立进程，预热 5 秒、采样约 10 秒，两组各三轮，第二轮逆序。

| 指标 | 逐步更新 | 接触唤醒 |
| --- | ---: | ---: |
| 平均 FPS 的三轮原值 | 53.97、47.33、55.17 | 63.23、67.24、65.63 |
| 平均 FPS 的三轮中位数 | **53.97** | **65.63** |
| CPU 主线程 P50 / P95 | 17.99 / 28.61 ms | 14.30 / 24.23 ms |
| 近战脚本每固定步 | 0.1017 ms | 0.0025 ms |

硬件为 Ryzen 9 7945HX、RTX 4060 Laptop、约 15.7 GiB 内存。Unity `6000.0.58f2` Windows Development Player、D3D11、1280×720、Ultra、关闭 VSync、240 FPS 上限，120 Hz 物理步、种子 `2718`。5000 个敌人保留完整形状时，纯追击仍低于 30 FPS。表格来自历史压力测试，正式关卡帧率需另测。

## 复现

从 Unity 菜单 **Survival Protocol → Performance → Build Windows Benchmark** 生成 `CombatBenchmark.exe`。以下命令各跑三轮，把 `fixed` 改为 `contact` 进行对照，并为每轮指定不同输出文件。取各轮 JSON 的 `averageFps`，再取组内中位数。[压力测试口径与原始样本位置](PERFORMANCE_REPORT.md)

```powershell
.\CombatBenchmark.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -combat-count 3000 -combat-fixed-hz 120 -combat-filter-sensors -combat-crowd separation -combat-physics-jobs sorted -combat-movement staggered -combat-workload mixed -combat-melee-weapon fixed -combat-seed 2718 -combat-warmup 5 -combat-sample 10 -combat-output .\mixed-3000-fixed-r1.json
```
