# desktoppet 维护与 Mod 协作

## GitHub 自动发布

以公开仓库的 `.github/workflows/windows.yml`（Windows desktop build）为准。先用 `git rev-parse --show-toplevel` 和 `git remote get-url origin` 确认操作的是 `KJTang/DesktopPet`。在包含个人版的开发工作区中，公开仓库位于 `dist/github/desktoppet`。直接克隆公开仓库时在克隆根目录执行。

- 分支推送、PR 和手动运行只构建、测试并上传 `desktoppet-win-x64` 产物。只有向远端推送**新建的正式版本标签**才会发布 Release。仅在本地提交或创建标签不会发布。
- 版本号取自 `src/desktoppet.csproj` 的 `<Version>`。标签使用小写 `v` 加三段数字，例如 `0.5.0` 对应 `v0.5.0`。各段不能有多余前导零。预发布后缀不触发此流程。
- 发布前检查待发布提交已包含工作流、版本变更和中英文说明。公开包用 `./build.ps1` 构建，当前只含 `mochi`、`sprig`、`taro`。不要混入 `-Personal` 构建、私有素材、存档或本地生成物。

**执行顺序**（PowerShell）。只在用户授权的范围内推送。若用户只要求本地提交、更新文档或验证构建，跳过下列远程发布操作。

1. 在 `master` 上提交准备发布的改动，执行 `git push origin master`。在 Actions 中确认该提交的 Windows desktop build 成功。
2. 从已验证的提交读取版本。确认本地和远端都没有同名标签，查询失败时先排查错误。

```powershell
$commit = git rev-parse HEAD
$project = [xml]((git show "${commit}:src/desktoppet.csproj") -join "`n")
$tag = "v$($project.Project.PropertyGroup.Version)"
git tag --list $tag
git ls-remote --tags --refs origin "refs/tags/$tag"
```

3. 确认 `$commit` 与通过检查的提交一致后，在同一终端执行。第二条命令会触发公开发布。

```powershell
git tag -a $tag $commit -m "desktoppet $tag"
git push origin "refs/tags/$tag"
```

4. 标签构建会校验版本、公开宠物、离线测试和便携包。仅发布任务使用内置 `GITHUB_TOKEN` 的 `contents: write` 权限。它会核对 EXE 版本及标签指向，生成发行说明并上传 `desktoppet-<版本号>-win-x64.zip` 和同名 `.zip.sha256`。在 [Actions](https://github.com/KJTang/DesktopPet/actions) 查看两个任务，在 [Releases](https://github.com/KJTang/DesktopPet/releases) 核实附件与校验值后再报告发布成功。

**发布失败时**，临时故障可重跑原标签对应的失败任务。已有同名 Release 时工作流会跳过，需核对附件是否完整。代码有变更时使用新版本号和新标签，不强推或移动已发布的标签。修改发布机制时同步更新本节、[中文 README](README.zh-CN.md) 和 [英文 README](README.md)。

## 外部素材接入

用户希望接入第三方或非 MIT 素材时，先读 [外部宠物接入指南](docs/EXTERNAL-PETS.md)。按该文档的模板收集来源和用途，优先在实际运行目录建立独立的 Pets/local-<id>/。核对每行、格号和锚点，记录缺帧，不把用户的个人图集、预览、衍生素材或路径放入公共提交和发布包。使用 --check-mod 并目检实际动作。

## v0.5 语言

- 界面文案使用 src/Locales 下的 zh-Hans.json、en.json、ja.json，在 C# 中通过 T(key, ...) 引用。三份文件的键及占位符保持一致。不要翻译动作 ID、存档键和游戏模板名。
- 宠物包可在 pet.json 的 translations 中提供显示文本。键用包内原文，缺项保留原文。使用 DisplayName、LabelOf、FeedName 和 Title 读取内容。切换语言不得重建角色或改变计时。
- 更新 UI 后运行 --verify，检查 artifacts/checks 里的三语言菜单图。说明文件同步维护 README.md 和 README.zh-CN.md。

## 先识别任务范围

- 运行环境为 Windows x64，应用源码在 src，客户端使用 .NET 10。程序目录和源码目录可能不同。先确认存在 src/desktoppet.csproj 或 desktoppet.exe。
- 新增宠物时先读 MODDING.md、schemas/pet.schema.json、schemas/motions.schema.json，再看 Pets/mochi、Pets/sprig 和 Pets/taro。普通 Mod 只需单独的 Pets/<id> 文件夹。若要预装到公开发布包，须同时更新 src/desktoppet.csproj 的发布白名单、.github/workflows/windows.yml、src/Checks.cs 和说明文档。
- 三个示例的已生成 PNG 与 JSON 随仓库提交。可选的 Tools/Mochi/build.cjs 和 check.cjs 接受 mochi、sprig 或 taro 参数。不要把生成器加入运行或部署依赖。
- 内置小猫是回归测试基准。派生角色先复制文件，改唯一的 id 和 name。保持已发布的 id 稳定，状态存档按这个键查找。用户已给出素材时仅处理指定素材，保留原件。
- 所有配置用 UTF-8。宠物包是数据，只包含 PNG 和 JSON。不要运行来自宠物包的脚本，不在包内写入系统路径、快捷方式或私有数据。

## 创建或扩展宠物

1. 最小包包含 pet.json 和 atlas.png。默认角色朝左，每格 192 × 208，足底尽量对齐 y=197。首格必须可见。自定义道具放 props/<icon>.png。
2. 要做动画时添加 motions.json。每帧依次为格号、毫秒、dx、dy、顺时针角度、嘴 X、嘴 Y、尾尖 X、尾尖 Y。索引从 0 开始，先横后纵。idle 必填。未定义的动作会回退到 idle。
3. 分别设计 foods、games、activities。新包明确填写食物 kind（meal、snack、toy）。缺少主食时程序提供常备餐。新游戏优先组合 pointer_enter、throw_return、chase。用 reactions 配置 hungry、happy、sad、tired。困倦使用 nap → sleep → wake。动画预览不能发放数值奖励。
4. 修改引擎模板时同步 src/Model.cs 的加载规则、src/Interaction.cs 的行为、src/Checks.cs 与 src/CareChecks.cs 测试、Schema、样例与文档。状态更新与动作优先级在 src/Care.cs 和 src/Scene.cs，菜单在 src/Menu.cs、src/CareMenu.cs，启动项逻辑在 src/LoginStart.cs。
5. 保持离线运行，不在测试中操作真实启动项目录或使用玩家正式存档。发布前只打包有分发权限的素材。

## v0.4.1 指针

- 指针配置与两张可选 PNG 见 MODDING.md。优先复用内置 paw 或 capsule。自定义图使用源像素热点，保持按下、抬起的点击位置一致。载入时不要锁定源文件。
- src/PetPointer.cs 管理进程内原生句柄，src/InputArea.cs 定义点击容差与道具命中。指针和实际拾取应共用 CanUseToy。游戏区空白只拦截误点，不显示专属指针。不要替换系统光标方案。
- 验证 src/PointerChecks.cs、窗口测试和菜单空白、标题栏穿透、切宠重载、错误回退。点击范围选项保持由用户设置。

## v0.4 桌面探索与点击保护

- 阅读 docs/WINDOWS.md。窗口几何在 src/Terrain.cs，移动与状态在 src/Exploration.cs 和 src/Routes.cs，绘制与命中分离在 src/InputArea.cs。不要读取窗口标题或客户区内容、模拟用户操作、改动其他应用。
- 旧包未配置 exploration 时保留正常交互。每格 192 × 208，图集最多 16 列、48 行。新增动作不要打乱旧格顺序。验证 grip、seat、左右镜像，缺少素材时跳过对应能力。
- 改动输入后运行 --verify 和 --smoke。有可交互桌面时使用 --window-test，查看 artifacts/windows/result.txt。只向测试进程发计数消息。断言空心目标、回传路线和换帧间隔能接住点击，区域外、游戏结束与全局穿透时放行。
- 游戏区大小由应用决定。支持面消失时优先完成正在进行的按压。自动动作不得触发养成结算。不要持久化窗口句柄。保留旧版数据与 .pre-v04.bak。

## 养成与轻量互动

- 阅读 [养成规则](docs/CARE.md) 和 MODDING.md。菜单预估调用 Needs.Quote，实际结算调用 Needs.Settle。清醒时每次直接左键点击宠物心情 +1，双击按两次实际点击计算。完整游戏只在最后一轮成功时结算一次，默认心情 +10 × 轮数。点击和游戏均无心情冷却，不占用其他照料额度，心情最高 100。
- 保留旧包的 onDrop、fullness、mood、energy 和道具 ID。食物入口结算一次。玩具或摸头最多 +1、零食 +1、主食 +2，这些照料合计每滚动 60 分钟最多 +4、24 小时最多 +14。每只宠物独立计时。禁止在拖动、唤醒、预览、开菜单、取消、自动动作或每帧渲染时给予心情奖励。
- 真实时间决定奖励、消化与最近三局消耗。三项数值、安心时间和主动提示间隔只按当前宠物可见的游戏时间变化。不要重置旧档、覆盖升级备份或将个人版存档与公开版混用。
- 修改状态系统后运行八天推演、旧档迁移、时间边界和动作预览检查。新增菜单时更新 docs 中的公开版截图，避免引用个人图集。

## 验收命令

在源码目录使用以下 PowerShell 命令。把 my-pet 换成当前包目录名。

```powershell
dotnet run --project src/desktoppet.csproj -c Release -- --check-mod Pets/my-pet
Get-Content -Raw -Encoding UTF8 artifacts/mod-check.json
dotnet run --project src/desktoppet.csproj -c Release -- --verify
Get-Content -Encoding UTF8 artifacts/checks/result.txt
```

只有便携版时，在可写目录使用以下命令。检查器返回 0 代表成功，非零时修复报告中的问题后重跑。

```powershell
.\desktoppet.exe --check-mod .\Pets\my-pet | Out-Null
Get-Content -Raw -Encoding UTF8 .\artifacts\mod-check.json
```

运行时校验覆盖载入、动作边界和常见配置错误，不会替代 JSON Schema 全字段检查。检查图集透明边缘、落地基线、左右镜像、进食接触点、尾尖与高 DPI。手动从「我的宠物 → 重新加载」选中目标宠物，测试拖放、睡醒、菜单、游戏完成与取消、状态变化、重启恢复。交互桌面可再运行 --smoke。告知用户改动文件、验证结果和未覆盖项目。
