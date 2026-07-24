# Tick Tock Cat UI 与美术资源接入说明

本文档面向继续维护 Unity UI、玩法逻辑和美术资源的程序员。当前系统包含：

- `UI_Scenes_2` 的 uGUI 页面生成与页面切换控制；
- `Cat_ART.zip` 的 PSD 批量拆图工具；
- 经视觉复核后可直接供 Unity 使用的精选 PNG；
- 自动统一精选 PNG 导入设置的 Editor 脚本；
- 完整拆层清单、缩略图和运行日志。

## 1. 当前处理结果

处理日期：2026-07-25

输入文件：

```text
C:\Users\Administrator\Desktop\Cat_ART.zip
```

输入 SHA-256：

```text
42E278E3B12CC31AC420A8C0DBC39662BB9F7C2C99EEB46CC25D97C1F3A97633
```

结果：

- 9 个 PSD 已安全解压，中文文件名保持正常；
- 285 个可见图层候选已导出；
- 另有 9 张 PSD 整图预览，共 294 张 PNG；
- 完整导出约 25.36 MB；
- 视觉复核后精选 76 个正式 Unity PNG，共约 9.65 MB；
- 精选复制失败 0；
- 原始 PSD 没有被修改。

正式接入场景时只使用：

```text
Assets/UI/Art/Curated/
```

不要让场景或 Prefab 引用带时间戳的 `Art/Generated/` 文件。该目录属于中间产物，未来重新运行会产生新的批次。

## 2. 目录结构

```text
Assets/UI/
├─ Art/
│  ├─ Curated/                 # 已复核、允许在 Unity 中引用的正式 PNG
│  │  ├─ Animations/Cat/
│  │  │  ├─ Entrance/
│  │  │  └─ Movement/
│  │  ├─ Backgrounds/
│  │  └─ UI/
│  └─ Generated/
│     └─ 20260725_034903/      # 全量拆层结果，不作为稳定引用路径
├─ ArtSource~/
│  └─ Imported_20260725_034903/# 原始 PSD 留档；Unity 忽略以 ~ 结尾的目录
├─ ArtPipelineLogs~/
│  └─ 20260725_034903/         # JSON/CSV 清单、缩略图、运行记录
├─ Tools~/
│  └─ PsdPipeline/             # Python 工具、依赖和项目虚拟环境
├─ Editor/                     # UI 构建器与 Unity 图片导入规则
├─ Scripts/                    # 运行时 UI 控制器
└─ README.md
```

以 `~` 结尾的目录不会被 Unity 导入。这样可以保留 PSD、Python 环境和报告，又不会触发 Unity 对大量源文件的反复刷新。

## 3. Python 与 PyCharm 环境

本机已安装：

```text
Python: 3.12.10
Python 路径:
C:\Users\Administrator\AppData\Local\Programs\Python\Python312\python.exe

PyCharm: 2026.2
PyCharm 路径:
C:\Users\Administrator\AppData\Local\Programs\PyCharm 2026.2\bin\pycharm64.exe
```

PyCharm 2026.2 是统一版。核心 Python 开发功能可以免费使用，首次安装会提供 30 天 Pro 功能试用；试用结束后仍可继续使用免费核心功能。

项目专用解释器：

```text
Assets/UI/Tools~/PsdPipeline/.venv/Scripts/python.exe
```

当前关键依赖：

```text
psd-tools 1.17.4
Pillow 12.3.0
numpy 2.5.1
```

### 在 PyCharm 中打开

1. 启动 PyCharm。
2. 选择 `Open`。
3. 打开：

```text
D:\Backup\Documents\GitHub\Tick-Tock-Cat\Assets\UI\Tools~\PsdPipeline
```

4. 如果 PyCharm 没有自动识别解释器，进入：

```text
Settings > Python > Interpreter > Add Interpreter > Existing
```

5. 选择：

```text
D:\Backup\Documents\GitHub\Tick-Tock-Cat\Assets\UI\Tools~\PsdPipeline\.venv\Scripts\python.exe
```

不要选择系统 Python 直接安装项目依赖。使用 `.venv` 可以避免影响其他工程。

### 在另一台电脑重建环境

进入 `Assets/UI/Tools~/PsdPipeline` 后运行：

```powershell
.\setup_environment.ps1
```

如果 Python 不在 PATH：

```powershell
.\setup_environment.ps1 -PythonExe "C:\完整路径\python.exe"
```

## 4. PSD 批量拆图

主脚本：

```text
Assets/UI/Tools~/PsdPipeline/psd_pipeline.py
```

一键运行：

```powershell
.\run_cat_art.ps1
```

指定其他压缩包：

```powershell
.\run_cat_art.ps1 -InputPath "D:\Art\Other_UI.zip"
```

默认使用 `all` 模式，导出可见的顶层组和子图层，适合第一次完整盘点：

```powershell
.\run_cat_art.ps1 -ExportLevel all
```

可用层级：

- `top`：只导出 PSD 顶层图层/组，速度快，适合图层组织规范的 PSD；
- `leaf`：只导出叶子图层；
- `all`：导出所有可见层级，最完整，但会产生父组、填色、线稿等重复项。

隐藏层默认不导出。确实需要时：

```powershell
.\run_cat_art.ps1 -IncludeHidden
```

脚本会：

1. 防止 ZIP 路径越界并恢复常见中文 ZIP 文件名；
2. 计算输入文件 SHA-256；
3. 原样保留 PSD；
4. 导出 PSD 整图预览；
5. 导出透明裁切后的 PNG；
6. 记录原 PSD 画布、图层路径、类型、可见性和坐标；
7. 生成 `manifest.json`、`manifest.csv`、`RUN_LOG.md`；
8. 生成每页 25 张的缩略图总览；
9. 为每次运行创建独立时间戳目录，不覆盖旧结果。

如果运行被外部超时中断，可以使用 `--resume`。已有 PNG 会被跳过，只补缺失导出和报告：

```powershell
.\.venv\Scripts\python.exe .\psd_pipeline.py `
  "D:\...\Assets\UI\ArtSource~\Imported_时间" `
  --export-level all `
  --output-dir "D:\...\Assets\UI\Art\Generated\同一时间" `
  --report-dir "D:\...\Assets\UI\ArtPipelineLogs~\同一时间" `
  --resume
```

## 5. 精选与规范命名

精选脚本：

```text
Assets/UI/Tools~/PsdPipeline/curate_unity_assets.py
```

本次选择规则写在脚本的 `SELECTIONS` 中，可以代码审查和重复执行。它只复制已导出的 PNG，不修改原始 PSD，也不删除完整拆层结果。

重新生成本次精选目录：

```powershell
.\.venv\Scripts\python.exe .\curate_unity_assets.py `
  "..\..\ArtPipelineLogs~\20260725_034903\manifest.json" `
  --replace-existing
```

命名约定：

```text
ui_bg_*       背景
ui_btn_*      按钮底图
ui_panel_*    面板
ui_frame_*    边框/取景框
ui_ico_*      图标
ui_deco_*     装饰
ui_logo_*     品牌标题
ui_chr_*      角色或动画帧
```

所有正式文件名使用小写英文、数字和下划线，不在运行时代码中依赖中文文件名。

## 6. 视觉复核结论

### 可以正式使用

- 草地封面背景与游戏标题；
- 粉色手绘按钮底图；
- 带猫图案的拍照结果纸张；
- 相机快门、取景框和状态面板；
- 结算页的纸张、卡片、标题条、猫耳图标与叶片装饰；
- 公园/长椅游戏背景；
- 32 张配色猫出场候选帧；
- 11 张配色猫起身/移动候选帧。

### 只留档，不直接接入

- 动画线稿版；
- 单独的填色层和轮廓层；
- 与父组完全重复的子图层；
- 烘焙了英文的按钮文字和状态文字；
- PSD 中的纯白背景辅助层。

英文文字不要当作按钮图片继续使用。正式 UI 使用 TextMeshPro，图片只负责底图、边框和装饰，这样可以修改文案、适配分辨率并支持本地化。

### 仍需在 Unity 中确认

- 动画帧当前按 PSD 堆栈顺序编号。制作 `AnimationClip` 后，如果播放方向相反，应整体反转帧顺序；
- `ui_bg_start_meadow.png` 原始尺寸是 1920×1280，而 UI 参考分辨率是 1920×1080，需要采用 Cover/Crop，不要强行拉伸；
- 两个“耄耋配色”PSD 存在不规范的全局蒙版尾部数据。图层和 PNG 已成功导出，但若发现阴影、蒙版边缘与 Photoshop 不一致，应以 PSD 的 Photoshop 视觉为准人工复核；
- PSD 图层大多命名为“新建组/图层”，语义不足，因此本次英文名称来自视觉判断和位置判断。

## 7. Unity 图片导入设置

脚本：

```text
Assets/UI/Editor/TickTockCatCuratedArtImporter.cs
```

它只作用于：

```text
Assets/UI/Art/Curated/
```

统一设置：

- Texture Type：Sprite (2D and UI)
- Sprite Mode：Single
- Pixels Per Unit：100
- sRGB：开启
- Alpha Is Transparency：开启
- Mip Maps：关闭
- Read/Write：关闭
- Wrap Mode：Clamp
- Filter Mode：Bilinear
- Max Size：4096
- Compression：High Quality

在 Unity 菜单中可以强制重新应用：

```text
Tick Tock Cat > UI > Reimport Curated Art
```

按钮底图如果需要九宫格缩放，应在 Sprite Editor 中人工设置 Border，然后将 uGUI `Image Type` 改为 `Sliced`。当前工具不会猜测九宫格边界，避免切坏手绘边缘。

## 8. 推荐的 Unity UI 层级

```text
Canvas_UI
└─ SafeArea
   ├─ Background
   ├─ Screens
   │  ├─ S00_Start
   │  ├─ S01_GameplayHUD
   │  ├─ S02_PhotoResult
   │  ├─ S03_FinalRound
   │  └─ S04_Album
   └─ Overlays
      ├─ Modal
      └─ Loading
EventSystem
```

规则：

- 同一时间只激活一个主页面；
- 背景始终是页面最前面的第一个子节点，即视觉上的最底层；
- 装饰图的 `Raycast Target` 关闭；
- 只有按钮和用于阻断点击的模态遮罩开启 Raycast；
- `Reference` 和调试引导默认关闭；
- 不要在 `Canvas_UI` 或整个页面根节点上添加 `Mask/RectMask2D`；
- 只有滚动列表、头像裁切等局部容器可以使用 `RectMask2D`；
- 模态遮罩放在弹窗之前，弹窗放在页面最后；
- 当前 `Canvas_UI` 使用 Screen Space Overlay、Sorting Order 100、Reference Resolution 1920×1080。

## 9. 页面与美术资源对应

建议接入：

```text
S00_Start
├─ Background  -> Backgrounds/ui_bg_start_meadow.png
├─ Logo        -> UI/Branding/ui_logo_tick_tock_cat.png
└─ Buttons     -> UI/Buttons/ui_btn_menu_pink.png + TMP

S01_GameplayHUD
├─ Background  -> Backgrounds/ui_bg_gameplay_park.png
├─ Viewfinder  -> UI/Camera/ui_frame_camera_viewfinder.png
├─ Shutter     -> UI/Icons/ui_ico_camera_shutter.png
└─ Status      -> UI/Camera/ui_panel_camera_status_*.png + TMP

S02_PhotoResult
├─ Base        -> UI/PhotoResult/ui_panel_photo_result_base.png
├─ Frame       -> UI/PhotoResult/ui_frame_photo_result_cats.png
├─ Photo       -> 运行时截图 Texture/Sprite
└─ Buttons     -> UI/Buttons/ui_btn_action_*.png + TMP

S03_FinalRound / S04_Album
├─ Background  -> UI/Result/ui_bg_result_paper.png
├─ Cards       -> UI/Result/ui_card_result_*.png
├─ Header      -> UI/Result/ui_banner_result_title.png
└─ Decoration  -> UI/Result/ui_deco_result_leaf.png
```

不要把实际游戏截图烘焙进 UI 图片。截图区域应使用 `RawImage` 或运行时创建的 `Sprite`。

## 10. 运行时页面接口

控制器：

```text
Assets/UI/Scripts/TickTockCatUIController.cs
```

命名空间：

```csharp
TickTockCat.UI
```

公开页面方法：

```csharp
ShowStart();
ShowGameplay();
ShowPhotoResult();
ShowFinalRound();
ShowAlbum();
ShowHowToPlay();
HideHowToPlay();
QuitGame();
```

玩法代码推荐通过 Inspector 引用控制器，不要每帧 `GameObject.Find`：

```csharp
using TickTockCat.UI;
using UnityEngine;

public sealed class GameFlowBridge : MonoBehaviour
{
    [SerializeField] private TickTockCatUIController ui;

    public void BeginRound()
    {
        // 先重置玩法状态，再切换页面。
        ui.ShowGameplay();
    }

    public void OnPhotoReady()
    {
        // 先把截图和评价数据写入 View，再显示结果页。
        ui.ShowPhotoResult();
    }

    public void FinishRound()
    {
        ui.ShowFinalRound();
    }
}
```

当前控制器只负责页面显隐，不负责：

- 倒计时；
- 猫检测；
- 摄像机截图；
- 评分；
- 音频；
- 相册数据保存。

这些功能应由玩法系统实现，再通过一个 Bridge/ViewBinder 把数据写到 UI。

## 11. 生成或修复 UI_Scenes_2

如果打开 `Assets/Scenes/UI_Scenes_2.unity` 只看到 Main Camera，说明 UI 尚未生成并保存，并不是图片遮罩导致。

在 Unity 中执行：

```text
Tick Tock Cat > UI > Rebuild And Save UI_Scenes_2
```

通用当前场景生成：

```text
Tick Tock Cat > UI > Build Or Update All UI
```

生成器依赖固定页面名。不要随意重命名：

```text
Canvas_UI
S00_Start
S01_GameplayHUD
S02_PhotoResult
S03_FinalRound
S04_Album
```

## 12. 版本管理与安全

- `ArtSource~`：原始 PSD 留档，当前由 `Assets/UI/.gitignore` 排除，避免误提交约 111 MB 源文件；
- `ArtPipelineLogs~`：建议提交 JSON/CSV 和 `RUN_LOG.md`，缩略图可按仓库策略决定；
- `Tools~/PsdPipeline/.venv`：已由 `.gitignore` 忽略，不应提交；
- `Art/Generated`：属于可再生中间产物，已被忽略，不应让场景引用；
- `Art/Curated`：正式资产，应该提交；
- `curated_manifest.json`：记录每张正式资源来自哪个 PSD 和图层，应该提交；
- 不要手工修改 Unity 场景 YAML；
- 重新拆图不会覆盖旧批次；
- 精选脚本默认拒绝覆盖；只有明确使用 `--replace-existing` 才替换已知目标。

## 13. 本次工作留痕

```text
2026-07-25
1. 检查 Cat_ART.zip：38,041,203 bytes，9 个 PSD。
2. 安装 Python 3.12.10，并验证 Python Software Foundation 数字签名。
3. 创建项目专用 .venv。
4. 安装并验证 psd-tools 1.17.4 / Pillow 12.3.0。
5. 编写 psd_pipeline.py、断点恢复、清单和缩略图功能。
6. 完整导出 285 个图层候选与 9 张整图预览。
7. 视觉检查 12 张缩略图总览。
8. 排除线稿、纯填色和重复子层，精选 76 个正式 PNG。
9. 编写 curate_unity_assets.py，精选复制失败 0。
10. 添加 Unity 精选图片自动导入规则。
11. 安装 PyCharm 2026.2。
12. PyCharm 安装包同时通过 JetBrains SHA-256 和 JetBrains Windows 数字签名验证。
```

相关官方资料：

- PyCharm 安装说明：<https://www.jetbrains.com/help/pycharm/installation-guide.html>
- PyCharm 统一版说明：<https://www.jetbrains.com/help/pycharm/unified-pycharm.html>
- Python Windows 下载：<https://www.python.org/downloads/windows/>
- psd-tools：<https://pypi.org/project/psd-tools/>
