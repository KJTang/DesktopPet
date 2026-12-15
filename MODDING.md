# 制作一只宠物

[中文首页](README.zh-CN.md) · [English](README.md) · [第三方素材接入与 Agent 任务模板](docs/EXTERNAL-PETS.md)

## v0.5 多语言

将下面的字段合并到 pet.json 顶层。以原有显示文本为键，保持 ID 和动作名不变。可翻译 name、description、careLabel、titles 中的称号和 foods、games、activities 的 label。如果包的原文是英文，也可以填写 zh-Hans 和 ja 的翻译。

```json
{
  "translations": {
    "en": { "芽芽": "Sprout", "浇水": "Water", "露珠": "Dew", "追光": "Chase the light" },
    "ja": { "芽芽": "ふたば", "浇水": "水やり", "露珠": "しずく", "追光": "光を追う" }
  }
}
```

缺少译文时直接使用原文。未配置的通用照料、常备餐和默认称号由应用翻译。重新加载后，可在「设置 → 语言」或托盘的语言菜单中检查。语言切换不改变游戏进度。

## 选择起点

公开版预装了三套完整示例，解压即可使用。右键宠物，点左下角「我的宠物」，点击头像切换。每个包的 atlas.png 和 motions.json 都已经生成，不需要安装 Node。

| 目录 | 角色 | 适合参考 |
| --- | --- | --- |
| Pets/mochi | 麻薯，橘白猫 | 把冰莓当玩具、抛接毛线球、猫爪指针 |
| Pets/sprig | 芽龙，薄荷色幼龙 | 烤云朵、霜露果与泡泡效果联动、偏好爬高 |
| Pets/taro | 芋圆，紫色垂耳兔 | 布丁改变花球外观、追月光、偏好窗沿坐姿 |

三套原创示例都可单独复制。制作自己的宠物时请使用新 ID，保留原始示例。若只想新增一只，直接把完整目录放在 EXE 旁的 Pets 下即可。

从「我的宠物 → 打开目录」进入 Pets。每个一级子目录代表一个宠物包。最简单的做法是复制 mochi 文件夹，改目录名、pet.json 的 id 和 name，再点「重新加载」。配置采用 UTF-8 JSON，目录不支持嵌套宠物包，id 必须唯一。

## 一张图也能用

新建 Pets/sprout，准备一张透明的 192 × 208 PNG，命名为 atlas.png，脚底尽量对齐 y=197，面朝左。再放一份 pet.json。无需重启或执行脚本。

```json
{
  "id": "sprout",
  "name": "芽芽",
  "accent": "A6E6B0",
  "head": [78, 72],
  "careLabel": "浇水",
  "foods": [
    { "label": "露珠", "icon": "dew", "animation": "eat" }
  ],
  "games": [
    { "label": "追光", "icon": "light", "template": "chase", "rounds": 2 }
  ],
  "activities": [
    { "label": "晒太阳", "icon": "lamp", "animation": "work", "minutes": 5 }
  ],
  "titles": ["小嫩芽", "一片叶子", "窗台新绿", "盛夏", "小小森林"]
}
```

自定义道具放在同目录的 props 子目录，例如 props/dew.png。建议透明正方形，最大 512 × 512，单张不超过 2 MB，每包最多读取 64 个。没有 dew.png 时会显示默认星光。自定义道具优先于同名内置道具。

<a id="cursor"></a>

## v0.4.1 专属鼠标指针

可直接选内置主题。在 pet.json 顶层加入这个字段，或编辑已有的 cursor 对象。

```json
{
  "cursor": {
    "theme": "paw",
    "hotspot": [1, 1]
  }
}
```

- `paw` 是猫爪，`capsule` 是红白捕捉球。旧包没有配置时默认使用猫爪，内置箭头尖端是点击位置。
- 自定义时把透明方形 [cursor.png](docs/cursor.png) 放到与 pet.json 同一目录。可再放一张相同尺寸的 [cursor-down.png](docs/cursor-down.png) 作为按下图。两张模板可以直接另存修改。没有按下图时两种状态共用第一张。
- 每张图边长 16～128 像素，最多 1 MB。自定义图的 `hotspot` 是源图中实际点中的位置，左上角是 [0, 0]，例如 32 × 32 的圆形图标可用 [16, 16]。系统按 DPI 等比例缩放位置和图片。无效图片会记录提示，并回退到可用指针。
- 保存后点「我的宠物 → 重新加载」。在「设置 → 探索设置」最后一行切换点击范围和专属指针。点击范围属于玩家设置，宠物包不能扩张拦截区域。

## 动画与坐标

atlas.png 的宽高分别是 192 与 208 的整数倍。最大 3072 × 9984（16 列、48 行）。动作表为可选的 motions.json。省略文件时默认使用第一格，提供文件时必须包含 idle。未提供的普通动作回退到 idle。

```json
{
  "idle": [[0, 400, 0, 0, 0, 64, 98, 154, 100]],
  "wave": [[0, 140, 0, 0, 0, 64, 98, 154, 100], [0, 220, 0, -3, 3, 64, 98, 154, 100]]
}
```

每帧 9 个整数按顺序代表格号、时长（毫秒）、横移、纵移、顺时针角度、嘴 X、嘴 Y、尾尖 X、尾尖 Y。格号从 0 开始，先行内从左到右，再从上到下。锚点以当前格左上角为原点，随宠物一起旋转、缩放和镜像。时长范围 10～60000 毫秒，每组最多 512 帧。角色初始朝左，不能再给右侧动作手动镜像一遍。

| 行为 | 动作名 |
| --- | --- |
| 基础 | idle、run、watch、wave、jump、stretch、curious |
| 交互 | pet、drag、fall、land、eat、full、chill、blow |
| 玩耍 | play、catch、bump |
| 休息 | nap、sleep、wake |
| 陪伴 | study、work |

pet.json 里用 greeting、signature、strokeMotion 决定单击、双击、抚摸动作，touchEffect 和 tailEffect 指定反馈道具。head 是头部中心。idleActions 是普通自主行为列表，空数组关闭普通随机动作，状态反馈独立触发。

## v0.4 探索能力

把以下可选片段并入 pet.json。窗口只提供位置，游戏区的点击范围由应用管理。Mod 不能声明真实窗口目标或扩大拦截区。

```json
{
  "exploration": {
    "canClimb": true, "canJump": true, "canSit": true,
    "grip": [24, 70], "seat": [96, 168],
    "preferredHeight": 0.45, "activity": 0.74,
    "behaviors": { "jumpWindow": 27, "climbWall": 18, "sitOnEdge": 40, "lookDown": 15 }
  }
}
```

- grip 是面朝左的悬挂爪点，X 范围 0～95，Y 范围 0～196。seat 是坐姿接触点，X 范围 0～191，Y 范围 0～197。坐下和起身会平滑过渡到脚底基准线。靠窗坐姿下垂部分允许点击标题栏。
- preferredHeight 和 activity 范围 0～1，分别表示偏好高度和自主探索频率。activity 为 0 只保留手动控制。四种行为权重各为 0～100，0 会排除对应自主选择，并不关闭菜单。行为在可达的落点之间选择，不保证出现次数。
- 「自主活动」由玩家控制，默认开启。标准和活泼模式下，宠物会优先尝试前台窗口，沿用 climbWall、jumpWindow 等权重。追逐鼠标需要 run，activity 越低，追逐间隔越长。指针在附近停留约 0.7 秒会触发抓取动作，优先使用 catch，缺少时使用 bump，两者都缺失则跳过。抓取有独立冷却。idleActions 为空或 activity 为 0 时不发起追逐、抓取或窗口探访。无需为旧包添加字段。
- 旧包不必补字段。没有 wall_grab 或 climb 则不爬墙。要从侧面翻上窗沿还需 hang 和 pull_up。没有 sit_idle 时可停留张望。只使用已有的 jump / fall / land 也能参与窗沿移动。旧版存档首次迁移会保留 .pre-v04.bak。

| 动作组 | 键名 | 动画要求 |
| --- | --- | --- |
| 攀爬 | wall_grab、climb、climb_look、wall_slide、wall_jump | 左侧贴墙，手脚交替，镜像由引擎完成 |
| 翻越 | hang、peek、pull_up | 挂住时爪点固定。翻越前 20% 保持悬挂，随后引擎移动到平台 |
| 坐卧 | sit_down、sit_idle、stand_up、ledge_look | 保持坐姿接触点，腿和尾巴可以向下摆动 |
| 意外 | balance、surprise_fall | 站稳、短暂抓空后接普通下落 |

从羽毛图标进入「探索 → 动作预览」。先检查单个动作，再实际拖到窗沿检查爪点、坐姿、左右镜像及窗口移动。更多用法见 [桌面交互指南](docs/WINDOWS.md)。

## 互动配置

- foods、games、activities 各自决定对应菜单。数组可增删和排序。游戏与陪伴数组为空时隐藏入口，没有能恢复饱食度的主食时运行时会补充常备餐。label 为显示名，icon 为道具 ID。
- 食物跟随鼠标，在嘴部锚点附近稍停才入口，onDrop 设为 bat 可拨走。animation 控制动作。roast 填写烤好后的道具 ID，设置后必须先在烤架上停留 1.2 秒，再送到嘴边。只有成功入口才结算 effect，seconds 为 1～600 秒。
- 三个游戏模板均使用整个桌面，支持多屏。pointer_enter 会把圈送到远处，throw_return 让宠物追到落地道具并捡回，chase 让宠物追逐跟随鼠标的光点。后两种玩法需要解除位置锁定。追光沿用 exploration 能力和窗沿路线。建议为投掷提供 run、catch，为追光提供 run、play 和攀爬动作。
- rounds 为 1～20。可以用 variants 将已获得的食物效果名映射到游戏道具。未知模板只隐藏相应项。新玩法逻辑需要引擎支持。无需修改已有包的 ID 或新增字段。
- 陪伴活动的 minutes 范围为 1～180，animation 指定循环动作。合并累计时间，titles 按 0、10、60、300、1200 分钟依次显示，缺失后续阶段会沿用最后一项。

内置像素道具可直接引用 berry、pudding、sugar、toasted、grill、fish、star、yarn、light、ring、frost、caramel、scroll、lamp、book、books、heart、spark、snow、dot、zzz、note、question、happy、puff、pointer、moon、bowl、home、ball、badge、gear、feather、paw。

## v0.3 状态与行为

以下是可以合并到 pet.json 的配置片段。直接覆盖数组会替换原菜单项目。每项变化为 −100 到 100 之间的整数，饱食度和精力限制在 0～100，心情限制在 20～100。三项分别是 fullness 饱腹、mood 心情、energy 精力。

```json
{
  "foods": [
    { "label": "鱼饼", "kind": "meal", "icon": "fish", "animation": "eat", "fullness": 45, "mood": 2 },
    { "label": "冰莓", "kind": "snack", "icon": "berry", "animation": "chill", "effect": "cold", "seconds": 20, "fullness": 12 },
    { "label": "烤棉花糖", "kind": "snack", "icon": "sugar", "roast": "toasted", "effect": "caramel", "seconds": 20, "animation": "eat" },
    { "label": "滚动果", "kind": "toy", "icon": "berry", "animation": "play" }
  ],
  "games": [
    { "label": "追泡泡", "icon": "ring", "template": "pointer_enter", "rounds": 3, "variants": { "cold": "frost", "caramel": "caramel" }, "energy": -4 },
    { "label": "捡星星", "icon": "star", "template": "throw_return", "rounds": 3 },
    { "label": "追萤火", "icon": "light", "template": "chase", "rounds": 3 }
  ],
  "reactions": {
    "hungry": { "animation": "curious", "icon": "fish" },
    "happy": { "animation": "play", "icon": "heart" },
    "sad": { "animation": "watch", "icon": "question" },
    "tired": { "animation": "stretch", "icon": "zzz" }
  }
}
```

| 事件 | 默认饱腹变化 | 默认心情变化 | 默认精力变化 |
| --- | ---: | ---: | ---: |
| 主食 meal | +45 | +2 | 0 |
| 零食 snack | +12 | +1 | 0 |
| 玩具 toy 或 onDrop 为 bat | 0 | +1 | 0 |
| 每次直接点击清醒的宠物 | 0 | +1 | 0 |
| 完整游戏结算 | −2 | +10 × 轮数 | −4 |
| 在头部往返抚摸约一秒 | 0 | +1 | 0 |
| 拖动、唤醒、预览、取消 | 0 | 0 | 0 |

- 新宠物以饱食度 72、心情 40、精力 75 开始。右键点任一状态可查看阶段与原因。食物、游戏卡片按当前数值预估实际变化，最终以入口或整局完成时为准。
- 主食在饱食度 ≤55 时接受，零食在 ≤85 时接受。两类各有 30 分钟消化时间，心情共用一次进食额度。拒食播放 full，不消耗次数。玩具拨走时饱食变化固定为 0，心情与摸头共享次数。冰莓等风味效果单独结算。
- 各类收益可用 fullness、mood、energy 整数覆盖，0 有效。每项正向心情奖励最多为表中对应值。游戏的 mood 是整局总值。省略该字段时，一轮游戏 +10，三轮游戏 +30。旧包显式填写的较低值会保留。游戏只在最后一轮成功时结算，所有游戏合计过去 30 分钟只有前 3 局改变饱食和精力。
- 点击和游戏每次均可获得心情，双击按两次点击计算。摸头和进食各自每 60 分钟可计一次，合计滚动 1 小时最多 +4，24 小时最多 +14。点击和游戏不占用该额度。点击、完成游戏和满足分类间隔的照料都会重置 90 分钟安心时间。心情最高 100。
- 只对当前宠物计算在线时间。安心结束后心情每小时 −1.5，非常饿时每小时 −2。饱食度清醒每小时 −10，睡眠 −4。精力平时每小时 −6，陪伴期间合计 −12，睡眠每分钟 +3。
- reactions 支持 hungry（≤30，恢复到 40 解除）、happy（≥70，回落到 65 解除）、sad（≤35，恢复到 40 解除）、tired（≤25，恢复到 40 解除）。使用短动作，不使用 run、nap 或 sleep。低落动作可以搭配饥饿道具。提示间隔至少 20 分钟，专注模式不邀玩。精力 ≤20 时空闲会自动入睡，恢复到 75 醒来。主动安排休息需要手动叫醒。

## 从 v0.1 或 v0.2 升级

1. 退出旧版，先保留原目录，再将自制宠物的整个子目录复制到新版 Pets 下。保留原始 id，避免创建新的独立状态。同名内置包请优先使用新版，自己改过的字段可以逐项合并。
2. 旧包可以省略 kind。onDrop 为 bat 优先识别为 toy。未分类且没有 fullness 或 fullness 为正的按 meal 处理，其他按 snack 处理。没有可补充饱食度的主食时自动加入常备餐，原始 JSON 不会被重写。旧包中明确指定的饱食和精力变化会保留，心情奖励受新版上限约束。
3. 旧存档自动读取。称号、活动时间、设置、同 ID 的状态保留，原心情低于 20 时恢复至 20。首次升级会在原文件旁保留一份 .pre-v03.bak。新计时只影响之后的操作。公开版和个人版使用各自原有的存档文件。
4. [完整养成规则和一周推演](docs/CARE.md) 解释了边界、奖励与状态变化。

## 交给 Agent 维护

建议把 [AGENTS.md](AGENTS.md) 与目标宠物目录一并交给 Agent。编辑器可引用 [pet.schema.json](schemas/pet.schema.json) 和 [motions.schema.json](schemas/motions.schema.json)。不要在 motions.json 内写入 $schema，顶层每个键都会被解析为动作名。

示例提示词

> 读 AGENTS.md 和 MODDING.md。复制 Pets/mochi 到 Pets/orange，使用新的 id 与名称。添加一种恢复 25 饱腹的食物、一种完成后心情增加 10 的单轮游戏，并配置不开心时的动作。运行 --check-mod 和 --verify，说明实际测试结果。

如果配置损坏，程序会跳过无效宠物，并将原因写入 %LOCALAPPDATA%\desktoppet\pet.log。重新加载时若所有包都失效，保留已载入的宠物。
