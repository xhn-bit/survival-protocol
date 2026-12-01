# 配乐和字库署名

## 配乐

三首循环均由 Survival Protocol 项目的音符、节奏和合成源码生成，并按 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 提供。

| 源文件 | 游戏用途 |
| --- | --- |
| `ControlRoom.ogg` | 主菜单及设置 |
| `LockdownResponse.ogg` | 普通战斗、波间补给与限时试炼 |
| `ReactorOverload.ogg` | 封锁区的反应堆守卫开战后 |

三首音乐位于 `Assets/SurvivalProtocol/Presentation/Music/`。可用 Python、NumPy 和带 Vorbis 编码器的 FFmpeg 从[生成源码](../tools/render_soundtrack.py)重建。

```powershell
python tools/render_soundtrack.py --ffmpeg <FFmpeg 路径>
```

## 中文字体

`SurvivalUi.otf` 来自 Noto Sans CJK SC Regular。项目从上游提交 `f8d157532fbfaeda587e826d4cd5b21a49186f7c` 取原文件，校对 Git blob 后缩减为游戏所需字形，并以 Survival UI 命名。动态 UGUI 文本与 TextMesh Pro 后备字库均引用这一字体资产。版权声明和 SIL Open Font License 1.1 见随字体的 [OFL.txt](../Assets/Resources/SurvivalChinese/OFL.txt)。[字体上游文件](https://github.com/notofonts/noto-cjk/blob/f8d157532fbfaeda587e826d4cd5b21a49186f7c/Sans/OTF/SimplifiedChinese/NotoSansCJKsc-Regular.otf)
