# GameSystem 框架分析

> 分析日期：2026-11-28。基于工作区中的 Unity 实现，代码基线为 `a46dfeb`。
> 本文记录现有代码的职责、依赖、数据流与实现边界；后续开发建议单独列出，不代表已经实现。

## 1. 当前框架定位

当前 GameSystem 已建立卡牌配置、卡牌运行时数据、牌堆容器、效果触发基础结构、战斗阵容容器和卡牌 UI。能够直接体验的入口是卡牌 UI 演示：创建卡牌实例、显示卡面、修改费用、回收并复用视图。

它目前属于**卡牌基础框架与 UI 验证原型**。卡牌效果执行、角色属性、战斗能量、回合状态、出牌校验和胜负判定尚未形成完整战斗流程。Godot 代码迁移完成与游戏功能完成是两个不同的验收范围。

主要源码位于 [GameSystem](../../FX113A1/Assets/Scripts/GameSystem/)，项目使用 Unity `6000.3.29f1`。运行时源码共 37 个 C# 文件：CardSystem 27 个、BattleSystem 4 个、UISystem 3 个、Utils 3 个。另有 1 个演示生成工具和 2 个 EditMode 测试文件。

## 2. 目录与程序集

```text
FX113A1/Assets/
├─ Scripts/GameSystem/
│  ├─ GameSystem.asmdef
│  ├─ CardSystem/
│  │  ├─ Card/
│  │  │  ├─ So/          CardSo、CardEffectEntry
│  │  │  ├─ Entity/      CardDataRuntime、CardAttributeData
│  │  │  ├─ Mono/        CardMono
│  │  │  ├─ Manager/     CardManager
│  │  │  └─ Enum/        效果、职业、类型、稀有度、适用阶段
│  │  ├─ Deck/
│  │  │  ├─ DeckData/    Deck、Hand、DrawDeck、DiscardPile、SharePool
│  │  │  └─ Manager/     DeckManager、BattleDeckManager、OutDeckManage
│  │  └─ Effect/
│  │     ├─ impact/      Effect、BuffSo
│  │     ├─ Condition/SO/Condition
│  │     ├─ Trigger/     Trigger、Manager/TriggerManager
│  │     ├─ EffectNameBound/NameBound
│  │     ├─ EffectContext
│  │     └─ EventBus
│  ├─ BattleSystem/
│  │  ├─ BattleScene/    BattleSceneSO、BattleSceneMono
│  │  ├─ Enum/           TriggerTurn
│  │  └─ Turn/Manager/   TurnManager
│  ├─ UISystem/
│  │  ├─ UIBound/        CardUIBound
│  │  └─ UIManager/      UIManager、UIPool
│  └─ Utils/
│     ├─ CardColor.cs    CardOccupationToColor
│     ├─ StringMontage
│     └─ Text/           TextButton（演示控制器）
├─ Editor/UIMigrationDemoBuilder.cs
├─ Tests/EditMode/       MigrationTests、UIMigrationTests、测试程序集
├─ Scenes/CardUIDemo.unity
└─ UI/CardDemo/          Card.prefab、TrainingStrike.asset、DemoChinese.asset
```

[GameSystem.asmdef](../../FX113A1/Assets/Scripts/GameSystem/GameSystem.asmdef) 将全部运行时模块编译到同一程序集，显式引用 `UnityEngine.UI` 和 `Unity.TextMeshPro`。当前模块分层依靠目录与代码约定，没有通过多个程序集限制跨层访问。

[测试程序集](../../FX113A1/Assets/Tests/EditMode/GameSystem.EditModeTests.asmdef) 仅面向 Editor，引用 GameSystem、UI、TMP 和测试程序集支持。演示生成工具使用 `UnityEditor`，位于 `Assets/Editor`，不属于 GameSystem 运行时程序集。

### 2.1 实际依赖方向

以下箭头表示“使用或依赖”，不是自动执行顺序。

```mermaid
flowchart TD
    Demo[TextButton 演示控制器] --> Factory[CardManager]
    Demo --> UI[UIManager / UIPool / CardUIBound]
    Factory --> Card[CardMono / CardDataRuntime / CardAttributeData]
    Card --> Config[CardSo / CardEffectEntry / Effect 配置]
    Deck[Deck / DeckManager] --> Card
    UI --> Card
    UI --> Utils[职业颜色 / 描述拼接]
    Config --> Condition[Condition / CardEffect]
    Condition --> Timing[BattleSystem.TriggerTurn]
    Events[EventBus / Trigger / EffectContext] --> Timing
    Battle[BattleSceneMono] --> BattleConfig[BattleSceneSO]
```

CardSystem 的效果与条件部分引用 BattleSystem 中的 `TriggerTurn`，因此两者目前并非完全独立。`Utils` 也混合了通用显示辅助与依赖卡牌、UI 的演示控制器，不能把整个目录视为无业务依赖的工具层。

## 3. 卡牌：配置、实例与数值

### 3.1 CardSo：共享的卡牌模板

[CardSo](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/So/CardSo.cs) 继承 `ScriptableObject`，通过 `Create > GameSystem > Card` 创建资产。它保存名称、贴图、卡牌类型、职业、稀有度、基础费用、效果条目、描述，以及阶段和临时卡相关标记。

效果配置以 `List<CardEffectEntry>` 序列化，每个条目关联一个 `Effect` 资产和一组 `float` 参数。`GetEffects()` 将条目转为字典，并复制参数列表；无效条目被跳过，相同 Effect 引用重复出现时，后面的条目覆盖前面的值。

模板中存在 `battleOrManage`、`temp`、`cardClass` 等字段及访问方法，但当前没有规则执行器消费这些标记。它们不能直接表达已经实现了战斗结束清理或出牌后去向。

### 3.2 CardMono：单张卡牌的运行时入口

[CardMono](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Mono/CardMono.cs) 是普通 C# 类，**不继承 MonoBehaviour，也不需要挂到 GameObject 上**。

它持有共享模板 `CardSo` 与独立实例数据 `CardDataRuntime`，对外提供费用修改、效果数值修正、重置和 `DataChanged` 通知。`CardManager.CreateCard(template)` 只是统一工厂入口，内部直接构造 CardMono，没有全局卡牌列表、实例 ID 或销毁管理。

当前对象关系如下：

```mermaid
flowchart LR
    SO[同一个 CardSo 模板] --> A[CardMono A]
    SO --> B[CardMono B]
    A --> RA[独立 CardDataRuntime A]
    B --> RB[独立 CardDataRuntime B]
    RA --> AA[各效果的 CardAttributeData]
    RB --> AB[各效果的 CardAttributeData]
```

各卡牌实例复制费用和效果参数，实例之间的数值修改不会互相污染。Effect 资产引用仍共享，并作为运行时字典的键；不是按 `CardEffect` 枚举值查找。因此修改效果时应使用模板中的对应 Effect 引用。

卡名、图片和描述等显示信息仍从共享模板读取。模板拥有公开 setter，并不是强制不可变对象；运行期间修改模板可能影响多个实例的显示来源，但不会自动重建它们已经复制的运行时数值，也不会自动发出实例的 `DataChanged`。

### 3.3 CardDataRuntime 与 CardAttributeData

[CardDataRuntime](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Entity/CardDataRuntime.cs) 保存当前费用，以及 `Dictionary<Effect, CardAttributeData>`。传入空模板会抛出异常；空效果配置可以正常创建实例。

[CardAttributeData](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Entity/CardAttributeData.cs) 为一个效果的每个参数保存基础值、累计加法修正、累计乘法修正和当前值：

```text
当前值[i] = (基础值[i] + 累计加法修正[i]) × 累计乘法修正[i]
```

乘法修正初始为 1，多次乘法调用相乘。直接修改 CardAttributeData 后需要调用 `SetAllCurrent()` 才会重算；CardMono 的对应封装方法会自动重算并通知 UI。`GetCurrent()` 返回副本，修改返回列表不会写回实例。

`SetEffectBase()` 会改变该实例记录的基础值；之后 Reset 清除加法和乘法修正，恢复到这个基础值，不会重新从 CardSo 读取。`ResetAllEffects()` 只重置效果参数，费用不会随之重置。

**当前使用约束：**通过 CardMono 的修改方法更新需要同步到 UI 的数值。`GetCardData()` 和 `TryGetEffect()` 会暴露可变对象，绕过 CardMono 修改不会发出通知。费用接口本身也没有非负校验，Demo 中的下限 0 由演示控制器单独处理。

## 4. 牌堆与卡牌流转

### 4.1 Deck：基础容器

[Deck](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Deck/DeckData/Deck.cs) 是可序列化的普通 C# 类，内部卡牌列表标记为 `NonSerialized`，因此 Inspector 中的牌堆字段不等于持久化的局内卡牌列表。

它提供非空卡牌添加、按索引删除、从列表末尾抽取、数量与只读视图，以及 Fisher–Yates 洗牌。空堆抽牌或无效索引删除返回 null。随机源为共享的 `System.Random`，尚未提供可配置种子或战斗回放接口。

目前不会维护“单张卡牌只属于一个牌堆”的约束：直接向多个牌堆添加同一个 CardMono 引用是允许的。也没有牌堆变化事件，UI 不会因牌堆变化自动生成或回收视图。

### 4.2 派生牌堆与管理器

- `Hand`：默认上限 10。`CheckHandHold()` 在数量超限时取出末张牌；添加时不会自动校验容量，也不会自动调用该方法。
- `DrawDeck`：抽牌堆类型标记，行为继承 Deck。
- `DiscardPile`：保留了 `locked`、`recycled` 列表，但没有分区操作接口，基础增删仍操作继承的主列表。
- `SharePool`：公共保留池类型标记，尚无容量和允许转移方向限制。
- `BattleDeckManager`：持有手牌、战斗抽牌堆、弃牌堆和公共保留池。
- `OutDeckManage`：持有手牌、管理阶段抽牌堆和战斗抽牌堆；尚无探索流程控制。

[DeckManager](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Deck/Manager/DeckManager.cs) 处理基础转移，参数顺序沿用原型：**第一个牌堆接收，第二个牌堆提供**。

```text
DrawCardFromDeck(目标, 来源)
    → 取来源末尾的索引
    → TakeCardFromDeck(目标, 来源, 索引)
    → 从来源移除同一个 CardMono
    → 加入目标
    → 目标不是 Hand 时，打乱整个目标牌堆
```

空引用、自身转移和无效索引会被忽略。成功转移保留卡牌实例身份，但没有目标容量预检、结构化失败原因或业务流转规则。

### 4.3 与当前生命周期设计的差距

[战斗阶段卡牌生命周期](../card-system/02-战斗阶段卡牌生命周期.md) 要求相同卡牌合并占用手牌位、对所有入手途径执行容量限制、区分弃牌活区与锁区、限制公共保留池连接、处理使用后去向和战斗结束结算。这些规则目前均未接入。

`DeckManager` 是底层移动工具，还不能作为完整的规则入口。特别是当前设计要求通过特定手段让卡牌重新参与循环，后续不能直接套用“弃牌堆耗尽后自动洗回抽牌堆”等其他卡牌游戏的默认规则。

## 5. 效果、条件与事件触发

### 5.1 配置与运行时对象

- `CardEffect`：定义 DrawCard、RestoreCost、Damage、Defense、RestoreHp 五种效果标识，枚举存在不代表对应行为已经实现。
- `Effect`：ScriptableObject，关联 Condition、CardEffect 和另一个 Effect 引用；目前只提供配置读取，没有执行方法。
- `BuffSo`：继承 Effect，增加名称、图标、可叠加标记和最大层数；没有角色身上的 Buff 实例、叠层结算和移除流程。
- `Condition`：配置持续时间与触发时机。默认 `duration = -1` 表示永久，但没有条件判断、次数消耗或持续时间推进逻辑。
- `EffectContext`：保存触发时机、施法者、目标列表和参数。施法者与目标使用 object，参数使用 `List<int>`。
- `Trigger`：保存触发时机、上下文和回调，调用 `TriggerInvoke()` 时执行非空回调。

卡牌参数使用 float，EffectContext 使用 int，两者尚无转换规则。当前结构也没有强类型的角色、目标与结算结果。

### 5.2 EventBus 与尚未接通的执行链

[EventBus](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/EventBus.cs) 是需要调用方创建的普通对象，不是全局单例。它按 TriggerTurn 分组保存 Trigger，支持去重订阅、退订和发布。

发布时复制订阅列表，因此回调内增删订阅不会破坏遍历。本次发布仍按已取得的快照执行；退订不等于取消快照中尚未调用的项。TriggerType 可修改，但修改后不会自动调整注册分组，调用方需要管理退订与重新订阅。

目前能够独立使用的是：

```text
创建 EventBus → 构造 Trigger 并设置回调 → Subscribe → Invoke → 执行回调
```

尚未自动建立的是：

```text
卡牌/状态配置
    → 解析 Condition
    → 创建并注册 Trigger
    → 回合或战斗动作发布时机
    → 查找并执行具体效果
    → 更新角色、卡牌与牌堆
```

`TriggerManager` 当前为空类。[NameBound.Bounds](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/EffectNameBound/NameBound.cs) 提供 `CardEffect → EffectHandler` 字典，委托返回 bool，但没有内置注册项，也没有调用方把它接入效果执行。Effect 的嵌套引用同样没有遍历与结算逻辑。

`DataChanged` 与 EventBus 是两条独立机制：前者供卡牌 UI 刷新，后者是业务触发基础设施。修改卡牌费用不会自动在 EventBus 中发布战斗事件。

## 6. BattleSystem：当前是阵容容器

[BattleSceneSO](../../FX113A1/Assets/Scripts/GameSystem/BattleSystem/BattleScene/BattleSceneSO.cs) 保存己方与敌方 GameObject 引用列表，作为初始占位配置。列表索引表达逻辑位置，没有位置坐标、角色属性或生成规则。

[BattleSceneMono](../../FX113A1/Assets/Scripts/GameSystem/BattleSystem/BattleScene/BattleSceneMono.cs) 是场景组件，在 Awake 中读取已赋值的配置，也可显式调用 Initialize。它复制双方列表，避免运行时换位修改共享配置；列表中的 GameObject 引用仍然共享，不会复制或实例化角色。

`SetCharacter()` 和 `ExchangePosition()` 只操作己方列表。交换列表元素不会移动场景对象的 Transform，也没有敌方换位接口、死亡移除、目标选择或角色初始化。

`TriggerTurn` 定义 Nothing、TurnEnd、TurnStart、AfterBattle、AfterDraw、AfterTakeDamage 六个时机。`TurnManager` 仍为空类，当前不存在自动发布这些时机的回合流程。

BattleSystem 尚未统一管理战斗牌堆、效果总线、能量和 UI，也没有战斗开始到结束的统一入口。

## 7. UISystem：实例绑定与视图复用

### 7.1 CardUIBound

[CardUIBound](../../FX113A1/Assets/Scripts/GameSystem/UISystem/UIBound/CardUIBound.cs) 绑定一个 CardMono，负责名称、当前费用、描述、类型名称、职业颜色和图片显示。框架采用 uGUI 和 TextMeshPro。

设置 Data 时先解除旧订阅，再绑定新数据并刷新。启用时订阅，禁用或销毁时退订；绑定 null 时清空文本和图片。费用从运行时读取，其余卡面信息主要从模板读取。

描述目前是模板字符串拼接，没有数值占位符或根据效果参数生成描述的机制。因此效果数值变化虽然会触发 Refresh，描述里的固定数字不会自动变化。

### 7.2 UIManager 与 UIPool

`UIManager` 提供 `CreateCard(CardMono)` 和 `DeleteCard(CardUIBound)` 两个薄封装，分别借出并绑定视图、归还视图。

[UIPool](../../FX113A1/Assets/Scripts/GameSystem/UISystem/UIManager/UIPool.cs) 默认预热 10 个视图，使用队列保存空闲对象、集合记录所有权和借出状态。池空时继续创建，预热数量不是最大容量。

借出时将视图放到 contentRoot，重置缩放、旋转与位置，再激活。归还时清空 Data、禁用并移回隐藏存储节点；重复归还和外部对象归还会被忽略。

池管理的是 CardUIBound 与 GameObject 生命周期。`DeleteCard()` 不会从 Deck 删除 CardMono，也不会把卡牌转入弃牌池。

## 8. 当前运行入口与完整数据流

### 8.1 CardUIDemo 的装配

[CardUIDemo.unity](../../FX113A1/Assets/Scenes/CardUIDemo.unity) 包含 Canvas、横向卡牌容器、三个操作按钮、EventSystem，以及挂载 UIPool、UIManager、TextButton 的服务对象。Input System 通过 InputSystemUIInputModule 处理 UI 输入，项目的 activeInputHandler 为 1。

[TextButton](../../FX113A1/Assets/Scripts/GameSystem/Utils/Text/TextButton.cs) 是演示控制器：Start 时默认创建 3 张牌，最多展示 6 张；按钮可创建卡牌、把末张费用减到最低 0、回收末张视图。6 张上限来自这个控制器，与 Hand 的 10 张上限及 UIPool 的预热数量没有关联。

当前主要调用链为：

```mermaid
sequenceDiagram
    participant D as TextButton
    participant F as CardManager
    participant C as CardMono
    participant M as UIManager
    participant P as UIPool
    participant V as CardUIBound
    D->>F: CreateCard(CardSo)
    F->>C: 创建实例并复制运行时数值
    F-->>D: CardMono
    D->>M: CreateCard(CardMono)
    M->>P: Get()
    P-->>M: 借出的视图
    M->>V: Data = CardMono
    V->>C: 订阅 DataChanged
    V->>V: Refresh()
    D->>C: SetCost(新费用)
    C-->>V: DataChanged
    V->>V: Refresh()
    D->>M: DeleteCard(view)
    M->>P: ReturnToPool(view)
    P->>V: 清空 Data、退订、隐藏并回收
```

演示控制器维护的是视图列表，没有使用 BattleDeckManager、DeckManager 或回合系统。它验证的是“配置 → 实例 → UI”链路。

[TrainingStrike.asset](../../FX113A1/Assets/UI/CardDemo/TrainingStrike.asset) 配置名称为“基础打击”、费用为 2，描述包含“造成 6 点伤害”，但 `effects` 列表为空。点击或生成这张牌不会对目标造成伤害。

### 8.2 编辑器工具和构建入口

[UIMigrationDemoBuilder](../../FX113A1/Assets/Editor/UIMigrationDemoBuilder.cs) 通过 `Tools > GameSystem > Create UI Migration Demo` 生成演示场景、卡牌预制体、样例模板和字体；缺少 TMP Essentials 时会先导入。重新生成会重建演示场景与预制体，已存在的样例模板会保留。

DemoChinese 是为演示字符集生成的静态字体资产。生成工具依赖系统中的 Microsoft YaHei，新增任意中文文案前仍需检查字体覆盖范围。

[EditorBuildSettings.asset](../../FX113A1/ProjectSettings/EditorBuildSettings.asset) 当前只启用 SampleScene。CardUIDemo 可在编辑器直接打开运行，但尚未配置为独立构建的启动场景。

## 9. 现有验证范围

当前包含 14 个 EditMode 测试方法：

- [MigrationTests](../../FX113A1/Assets/Tests/EditMode/MigrationTests.cs) 共 11 个，覆盖实例数值隔离与通知、效果参数计算和重置、效果配置的 JSON 与资产保存恢复、空配置、牌堆边界与转移、洗牌成员保持、事件总线、触发上下文、双方阵容列表隔离。
- [UIMigrationTests](../../FX113A1/Assets/Tests/EditMode/UIMigrationTests.cs) 共 3 个，覆盖描述拼接、预制体绑定与费用刷新、清空绑定、视图池复用与防重复归还。

UI 测试依赖已经生成的 Card.prefab。本次工作只进行了源码、配置和引用关系分析，没有重新执行 Unity 测试或构建；测试数量与覆盖项不代表本次运行结果。

这些测试尚未覆盖真实出牌、目标选择、费用支付、伤害结算、回合推进和战斗胜利，因为对应业务链路尚未实现。

## 10. 后续开发的接入建议

以下是基于现有结构的建议，具体功能范围以 [基础战斗 Demo 开发需求](../develop/01-基础战斗Demo开发需求.md) 和对应系统设计为准。

### 10.1 先建立一场战斗的最小闭环

1. 建立战斗会话，集中持有角色、木桩、牌堆、回合状态和效果总线，明确创建与结束时的生命周期。
2. 定义角色运行时状态和可选目标类型，替换 EffectContext 中依赖调用方自行解释的 object 参数。
3. 明确效果参数类型，先实现一张能实际造成伤害的卡牌，再补其他效果和 Buff。
4. 建立统一出牌入口：校验时机、卡牌归属、目标与费用，成功后扣费、结算效果、处理去向和胜负，失败时保持原状态。
5. 实现回合开始、行动、回合结束的推进，再由流程发布 TriggerTurn 事件；按已确定的规则处理抽牌和能量。

### 10.2 将牌堆工具升级为规则入口

在来源移除前先校验目标是否允许接收，统一处理手牌位、弃牌分区、保留池限制和失败结果；通过牌堆变化通知驱动 UI。避免各按钮直接组合底层 Add/Delete，导致同一规则存在多种执行路径。

### 10.3 保持展示与规则职责清晰

复用现有 CardUIBound 和 UIPool，但由战斗控制器向规则入口提交操作，再依据结果刷新视图。将 TextButton 保留为独立演示，或后续移到明确的 Demo 目录。若继续拆分程序集，先处理 CardSystem 对 BattleSystem 时机枚举的依赖。

基础闭环完成后，再扩展三关流程、跨战斗构筑、奖励和天赋。每接通一条业务链路，就更新本文的实现边界与对应测试范围。
