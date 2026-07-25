# Tick Tock Cat — GMTK Jam 2026 音频候选包

本目录是音频调研与试听区，不是 Unity 正式资源目录。

## 当前结果

- 需求数：27
- 候选数：54
- 每条需求：A / B 两个候选
- 来源站点：Kenney、OpenGameArt
- 本批许可证：CC0 1.0
- 当前状态：全部待人工试听
- 生成式 AI 音频：未使用

## 目录说明

- `Candidates/`：按音效 ID 和 A/B 候选整理的试听文件。
- `SourcePacks/`：Kenney 原始下载包。
- `Extracted/`：Kenney 原始包的解压内容。
- `OpenGameArtRaw/`：OpenGameArt 下载文件及解压内容。
- `audio_candidates_enriched.json`：机器可读的完整候选清单。
- `audio_sources.csv`：可用表格软件打开的来源清单。
- `CREDITS_AUDIO.md`：可复制到 itch.io 游戏页的署名文本。

完整 Excel 位于：

`outputs/audio_research_gmtk_2026/Tick_Tock_Cat_GMTK2026_音频素材来源表.xlsx`

## 试听与选用流程

1. 打开 Excel 的“素材来源”工作表。
2. 按“音效ID”筛选，同一需求比较 A / B。
3. 在“状态”列标记：
   - `已试听-保留`
   - `已试听-淘汰`
   - `已选用`
4. 结合原表目标时长和验收标准，在游戏画面中做音画同步测试。
5. 只把最终选中的文件复制到 `Assets/Audio`。
6. 按原音效表的正式路径和命名重命名，不要让程序引用 `AudioResearch~`。
7. 发布前再次打开素材页核对许可证，并把 `CREDITS_AUDIO.md` 的内容放到 itch.io 游戏说明页。

## 需要二次加工的常见项目

- 标题音乐候选需要按乐句裁切或重复组织为 30–60 秒。
- 环境底噪候选需要延长循环，并检查至少 2 分钟无明显接缝。
- 快门、猫叫和部分动作音需要裁切静音尾部。
- 猫脚步需要升调、缩短并降低响度，避免听起来像人类脚步。
- 急促滴答需要与普通滴答统一音色，再加强瞬态。
- 所有候选都必须人工试听；文件名和时长分析不能替代听感判断。

## 比赛规则提醒

GMTK Game Jam 2026 允许使用拥有合法使用权的既有音乐和音效，但要求在游戏说明页注明所有外部音频来源。

比赛明确禁止使用生成式 AI 制作游戏音频。本目录只包含来自比赛页面所列素材站点的既有 CC0 文件。

规则页：

https://itch.io/jam/gmtk-jam-2026
