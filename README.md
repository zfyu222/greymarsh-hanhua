# Greymarsh 汉化项目

[下载简体中文补丁](https://github.com/zfyu222/greymarsh-hanhua/releases/)

## 游戏信息
- 原名：Greymarsh
- 中文名：灰沼（暂译）
- 开发商及发行商：Nimavoha Interactive
- 发行平台：Steam（Windows），2023 年 4 月 7 日发行
- 引擎：Unity 6000.3.9f1（Mono，本地 Steam Build 22208557）
- 原语言：英语

## 游戏简介

玩家在灰沼城中探索街巷、遗迹和竞技场，阅读剧情并选择接下来的行动。游戏以传统冒险书为灵感，结合分支剧情、回合制战斗和轻量物品管理。[Steam 商店](https://store.steampowered.com/app/2367690/Greymarsh/)

## 汉化目标
- 范围：剧情、对话、选项、界面及图片文字
- 目标语言：简体中文
- 图片文字翻译：启用

## 图片文字流程
- 选择记录：`localization_project.json`。
- 启用时：常规解包 → `game-image-extract` → `game-translate`（常规/图片数据集独立）→ `game-image-repack` → 引擎回填。

## 技术栈
| 环节 | 工具 | 版本 |
|------|------|------|
| 提取 | dnSpy Console、Mono.Cecil、UnityPy 与 TypeTreeGeneratorAPI | UnityPy 1.25.4 |
| 翻译 | StaticHanHua API 工作流 | 按本地选路配置实际使用 Codex CLI / `gpt-6-luna` |
| 回填 | Mono.Cecil、UnityPy、TextMeshPro 动态字库 | UnityPy 1.25.4，Unity 6000.3.9f1 |

## 文本提取

- 共 2,525 条源文。托管程序集内有 2,071 条，覆盖五章、赫拉加王路线、库存及运行时战斗提示。场景与地图有 454 条，来自 `level1` 的 TextMeshPro 对象及场景管理器。
- 用 dnSpy Console 确认显示路径，用 `Scripts/ManagedText` 枚举 `ldstr`，运行 `Scripts/extract_text.py` 生成单列 CSV。程序集文本由方法令牌和 IL 偏移定位。场景文本由 path ID 和字段路径定位。映射绑定源 CSV 及各处原文的 SHA-256。
- 音效、天气、图片、场景和 Steam 成就的资源键保留原值。回填时保留动态拼接边界和富文本。
- `Scripts/export_images.py` 从 Unity 序列化文件及 .resS 侧载文件导出 195 张纹理，按像素去重后有 193 张 OCR 输入。贴图绑定原始资源文件及 path ID。

## 图片文字提取

- PP-OCRv6 medium 在 CUDA 上覆盖全部 193 张去重纹理，再由本地 Qwen3-VL 8B 复核 52 张。对话代理从原图确认主菜单标题，另核查 22 张插画候选。
- 标题位于 `sharedassets1.assets#25`，由主菜单的 `Title_image` 引用。原文、完整透明区域和证据绑定见 `greymarsh_images_text.mapping.json`。
- `ImageText/review_summary.json` 记录素材范围、抽查结果及依据。范围中的标题交由独立译文工程处理。141 张纹理由模型筛选排除。

## 翻译

- 常规文本使用共用 API 流程，按本项目配置处理分章叙事、选项、短界面及动态战斗片段。
- 全文术语提取及四维审校完成，冻结 22 个人物用词、67 个术语和 2 个保护项。「Greymarsh」定为「灰沼」，「King Hraga」定为「赫拉加王」，「The Pit」定为「斗坑」。对两个审校回复校正了原句摘录和术语适用范围，并用原任务校验提交，保留原始回复。
- 方括号保护范围为 `[ENEMY]`、`[DAMAGE]` 和内部标记 `[FILL IN DYNAMICALLY]`。存档点提示正文可翻译并保留括号。修订仅命中该条提示，随后 2,525 条草稿全部通过机械校验。
- 150 条随机试译全部通过程序检查。对话代理抽查各章剧情及界面，确认进入全文翻译。
- 全部 2,525 条完成独立润色和六维审校。两条润色候选按原文恢复实际换行，四个审校批次使用已保存回复修复交接格式并重新收集。最终整轮检查无失败或未决争议。从原文与译文重新核对的 19 个中英混排候选均属于占位符、署名或 Steam 名称。正式导出记录见 [final_validation.json](TranslateFiles/reports/final_validation.json)。

## 回填

- `Scripts/build_patch.py` 按原文映射写回程序集和场景，构建中文字体回退，并导入静态检查通过的中文标题贴图。
- 用原文完成一次隔离回放，复读确认 2,071 处程序集字符串和 454 处场景字段。主菜单标题纹理的序列化回放验证尺寸、像素和其他对象数据。
- `Scripts/install_patch.py` 负责本机同步及恢复，安装目标和原件备份均使用 SHA-256 检查。
- 已将通过正式译文检查的 5 个文件同步到本机 Steam 的 Greymarsh（Build 22208557）。部署后逐个核对程序集、场景、中文标题纹理及字体文件，原版文件备份在 `Work/original-build-22208557/`。字体使用思源宋体静态子集，包含 2,370 个映射码位。
- 可直接从 Steam 启动本机测试。建议先查看主菜单、设置和新游戏开场，再检查地图、库存及首场战斗中的长文换行、动态数值和中文字符。
- 恢复原版时在项目根目录运行 `python Scripts/install_patch.py --payload Work/test-payload --restore`。

### 2026-12-04 本机排版修订

- 正文以书页上沿和第一项选择之间的空间排版。正文与选项会按各自的区域自动调整字号，保留段落和完整文字。中文回退字体保留自身行度量，自动适配时允许缩小字号，行距维持为各面板指定的值。
- 属性表按照实际分隔线计算七行位置，标签和数值共享行中心。书页左下角的生命值、力量、战斗力和护甲各自为标签与数值预留独立区域。短标签、背包物品、难度描述和设置按各自可用空间适配。
- 已从原版资源重新构建、读回核对 2,071 处托管文本。隔离运行用实际字形边界检查截图所涉两段正文及 16 段最长正文，同时检查四组状态标签和数值、七行属性对齐以及分辨率标题。已同步 `Work/layout-correction-payload` 至本机 Steam，五个目标文件均通过哈希校验。完整游戏流程仍待实机走查。恢复原版可用 `python Scripts/install_patch.py --payload Work/layout-correction-payload --restore`。

### 2026-12-07 选项分隔线

- 选项文字和分隔线共用 TextMeshPro，旧版把分隔线也放进按钮文字区域，导致下划线换成三行并穿过文字。现在只对选项文字应用自适应布局，分隔线沿用场景里的原始位置和尺寸。
- 用 Unity 的实际字形网格重放旧版，复现了三行分隔线。修正版检查了 1,204 次选项摆放，其中 1,189 次带横线，包括教程开场三项。四条分隔线均为单行，文字与对应横线的最小间距为 14.99 个布局单位。回归探针与结果保存在本地 `Work/layout-probe-v2/LayoutProbe.cs` 和 `Work/layout-probe-game-divider-*/layout-check.txt`。
- 已将 `Work/layout-divider-payload` 同步到本机 Steam Build 22208557，校验了全部五个目标文件。恢复原版可运行 `python Scripts/install_patch.py --payload Work/layout-divider-payload --restore`。

### 2026-12-13 地图节点

- 按按钮的 IndicatingCurrentLocation 子对象识别地图地名。清除显示用硬换行和额外缩放，按纸签宽高留白、居中并调整字号，长地名按词尾分行。
- 在隔离 Unity 中以 1280×800 和 1920×1080 启动检查。旧版 109 个节点有 29 个字形越界或报告溢出。修正版两次检查均无越界或溢出，核对了全部地名字符和多行间距。证据见 Work/layout-probe-game-map-final 和 Work/layout-probe-game-map-hd 下的 map.txt、layout-check.txt。未逐个点击快速旅行。
- 已用 Work/map-layout-payload 同步到 Steam Build 22208557，五个目标文件校验通过。

## 图片文字合入

- 「灰沼」由独立图片译文工程正式导出并通过审校。使用思源宋体约 850 字重，复现原题字的米白字面与红色描边和投影。贴图保持 1280 × 229 和透明底。
- 对清字底图和成图分别进行视觉复核。重新序列化后从 `sharedassets1.assets#25` 读回，像素与通过检查的 PNG 一致。

## 已知问题

- v1.1 在隔离 Unity 游戏中检查了 575 个预置正文、1 个运行时拼接正文和 1,204 次选项摆放，包括斗坑入口的两种选项文本。覆盖背包 32 个槽位、玩家与敌方战斗数值、玩家属性、难度和设置。检查范围以排版回归为主，尚未逐条游玩所有分支。

## 开发与构建

- 译文位于 [常规文本](greymarsh_text_translated.csv) 和 [图片文字](greymarsh_images_text_translated.csv)。对应 [常规文本映射](greymarsh_text.mapping.json)、[图片映射](greymarsh_images_text.mapping.json) 和 [标题资源清单](ReleaseAssets/title/IMAGE_PATCH_MANIFEST.json)。
- 将本仓库放在 [StaticHanHua](https://github.com/zfyu222/StaticHanHua) 的 `Projects/greymarsh` 下。为项目的 `Game` 建立指向 Windows Steam Build 22208557 原版游戏的目录联接。需有 Python 3.12、UnityPy 1.25.4、TypeTreeGeneratorAPI、Pillow、fontTools 和 .NET 8 SDK。准备工作区的 `Tools/BepInEx/bin/Unity.Mono/Mono.Cecil.dll`、`Tools/Fonts/NotoSC/NotoSerifSC-variable.ttf` 及共用资源映射工具。
- 在项目根目录运行以下命令。程序重新提取本机英文，和公开映射逐条核对，再构建并读回校验译文、标题纹理和字体。公开工程的 [字体许可](Scripts/NotoSerifSC-OFL.txt) 随补丁分发。

```powershell
New-Item -ItemType Directory -Force Work | Out-Null
dotnet run --project Scripts/ManagedText -c Release -- Game/Greymarsh_Data/Managed/Assembly-CSharp.dll Work/managed.json
python Scripts/extract_text.py --source-only
python Scripts/build_patch.py --image-patch ReleaseAssets/title --output Work/rebuilt
```

- [发布构建入口](Scripts/package_release.py) 另需本项目本地部署的载荷、原件备份和工作流验收库，以及工作区 `Projects/ctrl-alt-ego` 的 Windows Delta 工具与安装器适配。用 `--payload` 指定已验收载荷目录，`--dry-run` 核对发布输入，`--stage` 生成隔离回放载荷。

## 对外发布

- `Greymarsh_子非鱼汉化1.0.zip` 面向 Steam Windows Build 22208557。玩家脚本用三个差分重建改动的游戏资源，并安装中文字体和字体支持组件。安装和卸载入口均使用 Windows 自带 PowerShell。
- 在含中文与空格的隔离安装目录验证首次安装、重复安装、卸载与重装，检查五个游戏目标以及备份哈希。[补丁下载页](https://github.com/zfyu222/greymarsh-hanhua/releases/)
- [发布封面](Dispatch/Artwork/title.png) 以 Steam 官方商店横幅为参考制作，来源载于 [制作记录](Dispatch/Artwork/source.json)。
- 2026-12-01 发布 [v1.0](https://github.com/zfyu222/greymarsh-hanhua/releases/tag/v1.0)。正式 ZIP 经匿名下载核对，SHA-256 为 `e1b6a9a8642b85db4969dc407a0dcd24700a0399000965cf9f19bc96b7e50827`。公开工程已通过原文重建和五个补丁目标的构建验证。
- `Greymarsh_子非鱼汉化1.1.zip` 继续支持 Steam Windows Build 22208557。正文保留中文字体行距，选项适配按钮实际高度，战斗属性按数值的实际字形行逐行对齐。本机同步载荷为 `Work/release-layout-v1.1`，五个目标已通过哈希校验。[v1.1 下载](https://github.com/zfyu222/greymarsh-hanhua/releases/tag/v1.1)
- 2026-12-04 发布 v1.1。正式 ZIP 在含中文和空格的路径完成 v1.0 升级、重复安装、卸载、重装和错误载荷保留旧版文件的回放。匿名下载的 SHA-256 与本地一致，为 `eec9f72161e793bceea35c4ab2c15349acd7e29c3e047c5a1d22ad34245db98b`。
- 2026-12-07 发布 `Greymarsh_子非鱼汉化1.2.zip`，继续支持 Steam Windows Build 22208557。本版修复剧情选项文字和分隔线重叠，使用已部署的 `Work/layout-divider-payload`，包含五个安装目标。正式 ZIP 通过 v1.1 升级、重复安装、卸载、重装、错误载荷和文件校验回放。匿名下载的 SHA-256 为 `dbf5d1cb6a84fc25bc35e4b818fc68785c819b649e38e402c397dcb695e9a136`。[v1.2 下载](https://github.com/zfyu222/greymarsh-hanhua/releases/tag/v1.2)
- 2026-12-13 发布 [v1.3](https://github.com/zfyu222/greymarsh-hanhua/releases/tag/v1.3)（Greymarsh_子非鱼汉化1.3.zip），适用 Steam Windows Build 22208557。使用 Work/map-layout-payload 的五个目标文件修复地图地名排版。已验证 v1.2 升级、重复安装、错误载荷保护、卸载与重装。匿名下载 SHA-256 为 `c6d8452875606c26339042d7a205884a16f4c1da1207d525c97ce3a6e292a503`。

## 版本记录
- 2026-11-28 - 初始化汉化项目工作区（start-translate skill）
- 2026-11-28 - 完成简体中文翻译及主菜单标题，安装到本机 Steam Build 22208557，交付实机测试。
