# Tick Tock Cat 正式音频资源

本目录中的 27 个音频文件来自
`Tick_Tock_Cat_GMTK2026_音频素材来源表.xlsx`，当前统一选用候选 A。

## 目录

- `Selected/`：按交付表音效 ID 命名的正式 AudioClip。
- `Assets/Resources/Audio/TickTockCatAudioCatalog.asset`：
  音量、循环、空间声和最短触发间隔配置。
- `Assets/Game/Audio/`：运行时音频管理和事件桥接脚本。

## 已自动接入

- 开始界面音乐和 SampleScene 环境声。
- 所有现有 UI Button 的点击、鼠标悬停反馈。
- 快门、拍到小猫、拍空和 S 评级反馈。
- 相册打开、照片条目显现和相册音乐。
- 当前橘猫的入场与行走脚步。

## 已配置但等待玩法事件

普通/急促滴答、归零、超时、下一轮转场、橘猫叫声、
黑猫预兆/穿过/脚步/离场，以及终局猫相关音效。

玩法脚本可通过以下方式触发：

```csharp
AudioManager.Instance.PlayOneShot(AudioCueId.ClockTick);
AudioManager.Instance.PlayAtPosition(AudioCueId.ShadowOmen, worldPosition);
```

橘猫叫声可在 Animator 动画帧上添加
`AnimationEvent_PlayVocal` Animation Event。

## 注意

候选包原文件仍保留在 `Assets/UI` 下，没有被覆盖或删除。
发布前仍需实际试听、调整音量、检查循环接缝，并按交付表核对署名。
