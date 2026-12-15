# 外部素材接入指南 · Local pet packs

[中文首页](../README.zh-CN.md) · [English README](../README.md) · [Mod 格式](../MODDING.md) · [Agent 工作约定](../AGENTS.md)

**For agents.** Use only the local artwork the user supplies or identifies for this task and check its permitted uses. Keep the source intact. Create a new pack under `Pets/local-<id>/` beside the running EXE. Map the actual sprite frames, test with `--check-mod`, reload, and verify interactions. Keep third-party art and derived previews out of the public MIT release unless separate redistribution rights are established. The example below contains only configuration and frame indices.

## 复制给 Agent 的任务

> 帮我把指定的本地素材接入 desktoppet，作为独立的个人宠物包。先读 AGENTS.md、MODDING.md、docs/EXTERNAL-PETS.md 和 schemas 下的两份 JSON Schema。
> 素材路径：〔用户提供的文件或目录〕
> 使用范围和来源：〔填写来源、许可或授权说明〕
> 宠物名称和稳定 ID：〔名称〕、〔local-开头的唯一 ID〕
> 先确认实际 EXE 的 Pets 目录和图片尺寸，检查朝向、透明度、每行内容、空格及混入的其他角色。保留原件，不运行素材自带脚本。先用一张合适的待机图或已有图集做最小可用包，再按实际帧补动作、抓点、食谱、游戏、称号和中英日翻译。不要臆造帧、拉伸角色或硬编码某个宠物的逻辑。
> 完成后校验 Schema 和 --check-mod，重载并检查动画与交互。只在本地交付，列出素材来源、生成文件、已验证动作、缺少的帧和授权范围。不要将第三方素材、生成预览或个人包提交到公开仓库。若缺原始文件，请指出具体缺什么。

## 1. 先确定边界

以个人版小火龙为例。用户指定了一份本机已保存的精灵表，个人包沿用对应的像素风格。公开版只提供通用加载器和三套原创示例。用公开版也可以加载本地 PNG 宠物包，不需要个人版源码或私有的表情绘制层。

授权要分别看代码、图像、音效、派生图和发布方式。例如 [codex-pokepets 的许可](https://github.com/dnnyngyen/codex-pokepets/blob/main/LICENSE) 第 1 部分和第 2 部分对脚本及角色素材作了不同说明。不能据此把角色图像一同标为 MIT，也不能仅凭素材能下载就假设独立应用的使用或再分发已获授权。项目不提供第三方角色的自动下载器。

- 记录文件出处、作者和允许的用途。个人试用、仓库公开、随 ZIP 分发和商用分别核对。权限不明确时，公开演示使用原创示例。
- 在托盘菜单中选择「打开宠物目录」，或从「我的宠物 → 打开目录」找到运行版本实际读取的位置。建议直接在便携版目录中新建 `Pets/local-buddy/`，保留原件和原包。
- 源码工作区默认忽略 `/Pets/local-*/`，但已跟踪的文件仍会被 Git 跟踪。普通开发构建也会复制本地宠物。独立发布只使用干净目录和公开白名单。不要把自己的整个安装文件夹直接发给别人。

## 2. 识别图集

| 拿到的素材 | 处理方法 |
| --- | --- |
| 已有 desktoppet 包 | 确认 pet.json、atlas.png、motions.json 引用一致。保持原 ID 才能继续使用同一份进度 |
| Codex 风格 PNG / WebP 图集 | 查看原配置和逐格预览。WebP 先无损解码为真正的透明 PNG，不能仅修改扩展名 |
| 独立序列帧 | 统一脚底、朝向和角色比例，再按动作顺序放进 192 × 208 的透明格子，保留跳跃时的位移 |
| 只有截图 | 只能确认外观。优先索取原始素材。只有一帧可用时先做静态包，不宣称已有完整动画 |

每格 192 × 208，最多 16 列、48 行。索引从 0 开始，格号等于行号乘以实际列数再加列号。源图朝左，程序会负责镜像。建议先输出带格号的本地联系图，再选取确实有像素的帧。

### 一个已有图集的映射实例

以下仅描述曾经核对的那张 1536 × 1872、8 列 × 9 行的本地图集。其他包即使尺寸相同也可能使用不同动作。不要仅从目录名或行名推断语义。

| 原行号 | 该表中的可用格号 | 应用动作 | 检查项 |
| --- | --- | --- | --- |
| 0 | 0～5 | idle | 脚底稳定，尾部完整 |
| 1、2 | 8～15 或 16～23 | run | 这一份选择第一组朝左帧，避免重复镜像 |
| 3 | 24～27 | wave | 挥手幅度较小 |
| 4 | 32～36 | jump | 保留原始腾空位移 |
| 5 | 40～47 | 按需选取 | 有变暗帧，不直接当普通落地 |
| 6 | 48～53 | watch | 保留自然等待 |
| 7 | 56～61 | play | 可作活跃反应，不能代替所有特写 |
| 8 | 64～69 | 视内容决定 | 注意是否有自带道具、漂浮或另一种形态 |

对 8 列 × 11 行的表，先检查最后两行是否属于视线方向。不要把方向静帧串成待机循环。含多种形象的表要逐行核对，避免播放时意外变身。

## 3. 先做一个能加载的包

下例配置和上表相互配套，使用虚构的示例名称。图片由用户自行提供。使用不同图片时要重新定位头部、嘴、尾部和脚底。

```text
Pets/local-buddy/
  atlas.png
  pet.json
  motions.json
```

### pet.json

```json
{
  "id": "local-buddy",
  "name": "火苗",
  "head": [69, 69],
  "cursor": { "theme": "capsule" },
  "signature": "jump",
  "idleActions": ["watch", "wave"],
  "exploration": { "canJump": true, "canSit": false, "canClimb": false },
  "foods": [
    { "label": "暖汤", "icon": "bowl", "kind": "meal", "animation": "wave" },
    { "label": "冰莓", "icon": "berry", "kind": "snack", "animation": "play", "effect": "cold", "seconds": 20 }
  ],
  "games": [
    { "label": "穿泡泡", "icon": "ring", "template": "pointer_enter", "rounds": 3, "variants": { "cold": "frost" } }
  ],
  "translations": {
    "en": { "火苗": "Spark", "暖汤": "Soup", "冰莓": "Ice berry", "穿泡泡": "Bubble rings" },
    "ja": { "火苗": "ほのお", "暖汤": "スープ", "冰莓": "氷の実", "穿泡泡": "泡の輪" }
  }
}
```

### motions.json

```json
{
  "idle": [[0, 280, 0, 0, 0, 44, 96, 156, 92], [1, 180, 0, 0, 0, 44, 104, 156, 92], [2, 140, 0, 0, 0, 44, 96, 163, 107], [3, 320, 0, 0, 0, 44, 96, 156, 92]],
  "run": [[8, 95, 0, 0, 0, 44, 94, 161, 102], [9, 95, 0, 0, 0, 44, 102, 163, 113], [10, 95, 0, 0, 0, 44, 98, 153, 90], [11, 95, 0, 0, 0, 48, 110, 152, 84]],
  "wave": [[24, 140, 0, 0, 0, 44, 94, 162, 108], [25, 170, 0, 0, 0, 44, 94, 161, 102], [26, 140, 0, 0, 0, 44, 94, 162, 108], [27, 240, 0, 0, 0, 44, 104, 156, 92]],
  "jump": [[32, 140, 0, 0, 0, 44, 106, 156, 100], [33, 100, 0, 0, 0, 44, 78, 162, 92], [34, 130, 0, 0, 0, 44, 62, 162, 76], [35, 100, 0, 0, 0, 44, 78, 162, 92], [36, 170, 0, 0, 0, 44, 102, 156, 96]],
  "watch": [[48, 600, 0, 0, 0, 44, 96, 156, 92], [49, 450, 0, 0, 0, 44, 96, 156, 92]],
  "play": [[56, 110, 0, 0, 0, 44, 94, 161, 102], [59, 130, 0, 0, 0, 48, 116, 152, 90], [60, 110, 0, 0, 0, 36, 110, 150, 100], [61, 150, 0, 0, 0, 44, 94, 162, 108]]
}
```

不要将上表用于单张图。最小静态包可省略 motions.json，建议先禁用未支持的能力。上述示例保留六组基础动作。缺失的动作会回退，只有具备对应攀爬、悬挂、翻越或坐姿帧后再启用相关选项。不要复制私有包特有的 expressionLayer。需要更多动作时可参考公开包的动作名和数据结构。

## 4. 验证与交付

在可写目录运行，路径替换为真实 EXE 和新建宠物包。下例从便携版目录执行。

```powershell
.\desktoppet.exe --check-mod .\Pets\local-buddy | Out-Null
$code = $LASTEXITCODE
Get-Content -Raw -Encoding UTF8 .\artifacts\mod-check.json
if ($code -ne 0) { throw 'Pet pack validation failed' }
```

有源码时也可用 `dotnet run --project src/desktoppet.csproj -c Release -- --check-mod Pets/local-buddy`。运行时检查不能判断一个格子里是否画了正确的角色。还需对照 [pet.json Schema](../schemas/pet.schema.json) 与 [motions.json Schema](../schemas/motions.schema.json)，完成以下检查。

- 重新加载后，能看到新宠物且没有覆盖旧包。依次切换中文、英文和日文，缺少的译文回到原文。
- 点播动作、拖放、投喂、镜像。嘴部与食物接触，尾部特效跟随，落地不穿透。试用冰莓与泡泡组合。
- 若有探索动作，检查抓点和坐姿基准。没有相关动作时不强制开启。
- 核对 `git status --short`、`git ls-files` 和最终 ZIP 清单，排除未获分发许可的素材与衍生物。输出简短接入报告，附支持与缺失的动作、测试结果、保存路径及许可备注。
