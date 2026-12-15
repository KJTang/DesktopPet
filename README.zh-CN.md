# desktoppet

[English](README.md) · **简体中文** · [下载最新 Windows 版](https://github.com/KJTang/DesktopPet/releases/latest)

一款离线运行的 Windows 像素桌宠。你可以把宠物拎到窗沿上，看它坐着晃腿，也可以扔一颗毛线球，等它跑过去捡回。

**v0.6.0 更新** · 宠物可以跨屏追逐鼠标、攀爬可达的窗沿，在指针停留时尝试抓取。喂食和游戏支持全屏操作，悬停在菜单属性上即可查看状态说明。点击互动每次心情 +1，完成游戏按每轮 +10 结算。

<p align="center">
  <img src="docs/samples.gif" width="528" alt="麻薯、芽龙和芋圆挥手、跳跃、坐下和睡觉的动画">
</p>

**项目完全通过 OpenAI Codex 的 Vibe Coding 方式开发。** 创作者用自然语言提出想法，试玩并调整设计。Codex 编写了全部程序代码、像素动画生成工具、测试和发布脚本。

[下载运行](#下载运行) · [切换语言](#切换语言) · [桌面探索](#桌面探索) · [日常照料](#日常照料) · [制作宠物](#制作宠物) · [源码构建](#源码构建) · [MIT 许可证](LICENSE)

## 下载运行

支持 **Windows 10 / 11 x64**。便携包已包含 .NET 运行时，无需安装 Codex、登录或联网。

1. 从仓库 **Releases** 下载 Windows x64 便携包。若尚未发布，可从 **Actions → Windows desktop build** 最近一次成功记录下载 `desktoppet-win-x64`，或按下方说明自行编译。
2. 将整个 ZIP 解压到可写目录，保留 `desktoppet.exe` 和旁边的 `Pets` 文件夹。
3. 双击 EXE，宠物会出现在光标所在屏幕的右下角。右键打开菜单，点左下角「我的宠物」，再点头像切换。

三只原创宠物随源码和便携包提供，每只都有 37 组动画、275 个帧位，各有不同的食谱、小游戏和探索习惯。

| 宠物 | 第一次可以试试 |
| --- | --- |
| 麻薯 · 橘白猫 | 扔毛线球，等它拍回来。给它一颗冰莓，看看它会吃还是会玩 |
| 芽龙 · 薄荷色幼龙 | 喂霜露果，20 秒内开始穿泡泡游戏，泡泡会结冰 |
| 芋圆 · 紫色垂耳兔 | 喂芋泥布丁，25 秒内玩抛花球，花球会变成爱心 |

<p align="center"><img src="docs/pets.png" alt="我的宠物中的三个示例包" width="290"></p>

找不到宠物时，单击托盘图标可以召回并解除鼠标穿透。右键托盘图标可以打开菜单、切换语言或退出。

## 切换语言

支持 **简体中文、English、日本語**。右键宠物 → 齿轮「设置」→ 底部中间的「语言」，也可以右键托盘图标选择语言。切换立即生效，会保存到当前配置，进行中的陪伴和养成数据不受影响。

默认跟随 Windows 显示语言。中文系统使用简体中文，日文系统使用日文，其他系统使用英文。旧 Mod 缺少翻译时显示作者原文。

<p align="center">
  <img src="docs/zh-Hans-language.png" alt="语言选择" width="288">
  <img src="docs/ja-home.png" alt="日语主菜单" width="288">
</p>

## 日常操作

<p align="center">
  <img src="docs/menu.png" alt="右键主菜单" width="300">
  <img src="docs/settings.png" alt="设置与开机启动" width="300">
</p>

| 操作 | 效果 |
| --- | --- |
| 单击、双击 | 清醒时每次左键点击心情 +1。双击触发招牌动作，共 +2 |
| 在头部来回移动光标约一秒 | 摸头，触发专属表情 |
| 拖动、松手、滚轮 | 跨屏移动、抛出、落地、缩放 |
| 喂食 | 选好食物后移动鼠标送到嘴边，不用按住鼠标。标有「先烤制」的食物要先在烤架上停留 |
| 玩耍 | 移动鼠标穿圈、拖起玩具甩出去，或带着光点让宠物追赶 |
| 陪伴 | 学习和工作共享累计时间，达到 10 分钟、1 小时、5 小时、20 小时更换称号 |
| 休息 | 主动安排后需要单击叫醒，自行打盹会自动醒来 |
| 右键、Esc | 收起玩具或关闭菜单。前台应用也可能收到 Esc |

在「设置」可以开启专注模式、锁定位置、全屏隐藏、鼠标穿透和开机启动。开机启动默认关闭，仅在当前用户的启动目录创建 `desktoppet.lnk`。按 Win + R 输入 `shell:startup` 可查看。

## 桌面探索

<p align="center"><img src="docs/exploration.gif" alt="用示意窗框演示爬墙、翻越、坐窗沿" width="336"></p>

打开一个宽一些的普通窗口，保留上方空间。把宠物拖到窗口顶部，看到短线后缓慢松手。它会站在窗沿上，跟随窗口移动。窗口最小化后，它会落到下方的平台或地面。

想看跳跃时，可以把窗沿放到比任务栏高约一个宠物身高的位置，右键选择羽毛图标「探索 → 跳上去」。也可以拖到窗口露出的左侧或屏幕外边缘，等爪印出现后松开。

<p align="center">
  <img src="docs/explore.png" alt="跳跃、爬墙与坐姿指令" width="300">
  <img src="docs/roam.png" alt="探索设置" width="300">
</p>

**自主活动默认开启。** 右键宠物，进入「设置 → 探索设置」，或在托盘菜单中切换。关闭后，宠物会停止自行走动和随机表演，仍会回应手动指令、提示饥饿和按需入睡。

在「标准」或「活泼」模式下，约 8 秒没操作宠物，三只示例宠物就会尝试散步。鼠标停着、没有合适的窗口也能触发。饥饿或心情低落时会走慢一些，刚好有状态提示时会先播完提示。手动放置、睡眠和专注等限制仍然生效。

- 移动鼠标时，宠物会偶尔追向指针。远距离追逐会持续到接近目标，在旁边留出点击空间。高处有可达的窗沿时，宠物可以爬上去或跳上去。
- 将鼠标停在宠物附近约 0.7 秒，宠物会面向指针做一次抓取动作。停在原处不会连续触发。抓取不计入小游戏或摸头奖励。
- **多屏行走默认开启**，跟随「自主活动」开关。把鼠标移到另一块屏幕的工作区，停留约 1.5 秒，空闲的宠物就会动身。它能通过中间屏绕行，也能在上下排列的屏幕间攀爬和下落。仅角点相接或没有可走的通道时，它会在目标屏安全位置重新出现。
- 保持一个普通窗口在前台，上方和左侧留出空间。宠物探索时会优先尝试爬上或跳上这个窗口，坐在窗沿陪你。手动放好宠物后，它会在原处至少待一分钟。

普通跨屏行走结束后，「标准」模式等 12 秒、「活泼」模式等 6 秒才会再次出发。正在追逐时可以跟着鼠标转向。想让宠物留在当前屏幕，可以把探索模式调为「仅手动」。

专注、锁定位置、鼠标穿透、喂食、游戏、睡眠和陪伴期间不会发起追逐或探访。自主活动不结算养成奖励。程序只用鼠标位置和窗口几何、前台状态来选择路线，不读取标题或窗口内容。

「探索设置」也可调整探索频率、攀爬、窗沿停留和点击范围，或关闭专属指针。点击范围默认「舒适」，还有「紧凑」与「宽松」两档。指针尖端就是实际点击点，按下后图标会变化。

<p align="center"><img src="docs/pointers.png" width="288" alt="猫爪指针的悬停和按下效果"></p>

## 全屏喂食与玩耍

鼠标和道具可以在多块显示器之间移动。只有宠物和角标标出的目标附近会拦住点击，桌面其他位置仍可操作。按 Esc 或右键宠物即可退出。未完成的游戏没有奖励，投掷和追光需要先解除位置锁定。

- **喂食**　食物跟随鼠标。移到嘴边稍停即可喂食。需要烤制时，先把食物放在宠物旁的烤架上约 1.2 秒，等进度条填满、食物变色后再送到嘴边。中途移开会重新计时。
- **投掷**　拖住玩具快速甩出，或移到远处停一下再松手。单击玩具也能抛出。「接星星」捡起一次即完成。多轮游戏中，等玩具回到宠物身边后再投。
- **追光**　移动鼠标带着光点跑，停下来等宠物追到。把光点带到可达的窗沿上方，宠物会尝试攀爬或跳上去。没有合适的落点时，把光点移低。「追萤火」捕获一次即完成。多轮游戏中，重新移动鼠标开始下一轮。
- **穿圈**　圈会飞向桌面不同位置，也可能飞到另一块屏幕。用鼠标穿过圈心或点击圈即可得分。

[查看芽龙的烤架和进度条](docs/grill.png) · [窗口和点击规则（英文）](docs/WINDOWS.md)

## 日常照料

初始饱食度 72、心情 40、精力 75。点击右键菜单上的状态条可查看原因、建议和剩余冷却时间。

**右键宠物，把鼠标停在饱食度、心情或精力上**，菜单顶部会显示当前数值、受影响的动作和恢复条件。移开鼠标即可收起，点击属性可查看详情。

桌面上的浅色气泡只用图标表达饥饿、心情和睡眠等状态。深色系统提示条显示操作说明、限制原因和处理结果。两者均会自动消失，点击可穿透。[查看精力提示](docs/status.png)

<p align="center">
  <img src="docs/mood.png" alt="心情与冷却说明" width="300">
  <img src="docs/food.png" alt="食物和收益预览" width="300">
</p>

- 主食在饱食度不超过 55 时可以吃，零食上限为 85，各自消化 30 分钟。
- 点击互动每次心情 +1。游戏按完成的整局计分，每轮 10 点，一轮游戏 +10，三轮游戏 +30。点击和游戏没有心情冷却，可以连续获得奖励，心情最高 100。
- 新宠物从 40 点心情开始，完整玩一次三轮游戏即可达到 70 点的愉快状态。点击或完成游戏还会重置 90 分钟安心时间。抚摸和进食仍按各自的冷却规则结算。
- 睡觉恢复精力。精力降到 20 时会在空闲时入睡，到 75 自动醒来。关闭应用后不扣状态。[完整规则和一周推演（英文）](docs/CARE.md)

## 制作宠物

从「我的宠物 → 打开目录」进入当前使用的 Pets 文件夹。复制一个示例包，修改 `pet.json` 中的 `id` 和 `name`，再点「重新加载」。保持已发布宠物的 ID 稳定，养成状态按 ID 保存。

最小宠物包只需要一张透明的 192 × 208 像素 `Pets/sprout/atlas.png` 和下列 `Pets/sprout/pet.json`。

```json
{
  "id": "sprout",
  "name": "芽芽",
  "careLabel": "浇水",
  "foods": [
    { "label": "雨水", "kind": "meal", "icon": "bowl" },
    { "label": "露珠", "kind": "snack", "icon": "berry" }
  ],
  "games": [
    { "label": "追光", "icon": "light", "template": "chase", "rounds": 3 }
  ],
  "translations": {
    "en": { "芽芽": "Sprout", "浇水": "Water", "雨水": "Rainwater", "露珠": "Dew", "追光": "Chase the light" },
    "ja": { "芽芽": "ふたば", "浇水": "水やり", "雨水": "雨水", "露珠": "しずく", "追光": "光を追う" }
  }
}
```

- [Mod 指南](MODDING.md) · [Agent 协作指南](AGENTS.md)
- [外部素材与本地宠物包接入](docs/EXTERNAL-PETS.md)，含可直接交给 Agent 的任务模板
- [宠物配置 Schema](schemas/pet.schema.json) · [动作配置 Schema](schemas/motions.schema.json)

## 源码构建

在 Windows x64 上安装 .NET 10 SDK，进入仓库根目录打开 PowerShell。首次还原可能需要连接 NuGet。

```powershell
dotnet build src/desktoppet.csproj -c Release
dotnet run --project src/desktoppet.csproj -c Release
```

应用使用 C#、WinForms、Win32 分层窗口和 System.Drawing。普通构建读取仓库内的 PNG 和 JSON，不依赖 Node。可选的 `Tools/Mochi/` 工具使用 Node.js 与 pngjs。运行 `node Tools/Mochi/check.cjs sprig` 校验图集，参数也可换成 mochi 或 taro。生成器 build.cjs 会覆盖目标宠物的图集和动作表，预览工具 samples.cjs 还需 sharp。

### 验证

```powershell
foreach ($pet in 'mochi','sprig','taro') {
    dotnet run --project src/desktoppet.csproj -c Release -- --check-mod "Pets/$pet"
    if ($LASTEXITCODE) { throw "Invalid pack: $pet" }
}
dotnet run --project src/desktoppet.csproj -c Release -- --verify
dotnet run --project src/desktoppet.csproj -c Release -- --smoke
dotnet run --project src/desktoppet.csproj -c Release -- --window-test
```

最后两项需要交互式 Windows 桌面，会短暂显示测试窗口。程序使用隔离存档和临时启动目录。报告分别在 `artifacts/mod-check.json`、`artifacts/checks/result.txt`、`artifacts/smoke/result.txt` 和 `artifacts/windows/result.txt`。

### 生成便携包

```powershell
.\build.ps1
Compress-Archive -LiteralPath .\dist\desktoppet-public -DestinationPath .\dist\desktoppet-win-x64.zip -Force
```

发布时使用干净的输出目录。脚本会打包自包含 EXE、三套示例、文档、Schema 和许可证，不会删除旧目录里的额外文件。

### 通过 Git 标签自动发布

普通分支推送、PR 和手动运行只会上传 Actions 构建产物。**推送一个新的正式版本标签**才会触发 GitHub Release。标签必须是小写 `v` 加三段版本号，并与 `src/desktoppet.csproj` 的 `<Version>` 一致。标签指向的提交必须已经包含自动发布工作流。

以项目版本 `0.5.0`、未使用过的标签 `v0.5.0` 为例。在公开仓库根目录执行，先推送分支，确认 Actions 检查通过后再创建和推送标签。

```powershell
git push origin master
git tag -a v0.5.0 -m "desktoppet v0.5.0"
git push origin refs/tags/v0.5.0
```

工作流会校验三套公开宠物、运行离线测试、编译 Windows 便携版。只有发布任务获得 `contents: write` 权限，使用 GitHub 内置令牌生成发行说明并附上 ZIP 和 SHA-256 校验文件，无需个人令牌。已有同名 Release 时保留原内容。

下一次发布先修改并提交项目版本，再推送与之匹配的新标签。失败时到 **Actions → Windows desktop build** 查看日志。临时故障可重跑失败任务。如果需要修复代码，请发布新版本，避免移动已公开的标签。

## 存档与升级

公开版存档在 `%LOCALAPPDATA%\desktoppet\profile.json`，个人版使用同目录的 `personal.json`，日志为 `pet.log`。喂食和玩耍暂停陪伴计时，切宠结束当次活动但保留已经累计的时间。离线结算最多到本次活动原定结束时刻。

退出旧版后将新版解压到独立目录，再复制自制宠物目录。v0.6 可直接读取 v0.4 和 v0.5 存档。更早版本首次迁移时会在存档旁保留 `.pre-v04.bak` 备份。若启用开机启动，移动程序前先关闭，移动后重新开启。

卸载前关闭开机启动，从托盘退出并删除程序目录。存档可以保留供下次使用。

## 许可证

[MIT 许可证](LICENSE) 覆盖项目原创代码、文档和麻薯、芽龙、芋圆的原创素材。可修改、再分发和商用，需保留版权及许可声明。第三方组件和独立导入的角色素材遵循各自的许可条款。
