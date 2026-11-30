# CardSystem 结构与依赖分析

> 分析日期：2026-11-29。代码基线：`db159de`。
> 本文用于小型重构前的结构梳理，描述当前实现，不代表目标设计或已经完成的战斗功能。
> 本次仅进行静态源码、引用关系与现有测试阅读，未启动 Unity、运行测试或修改业务代码。

## 1. 范围与结论

本文细化 [GameSystem 框架分析](./01-GameSystem框架分析.md) 中的 CardSystem 部分：内部关系细化到类型、数据归属和调用链，外部依赖归纳到系统层级。

当前 CardSystem 共 27 个 C# 文件，分为三个部分：

- **Card，11 个文件**：配置、运行时卡牌、数值修正和变化通知。
- **Deck，8 个文件**：牌堆容器、通用移牌操作，以及战斗和局外场景的牌堆组合。
- **Effect，8 个文件**：效果配置、条件、上下文、触发器、事件分发和处理器注册入口。

目前已经接通的是“创建卡牌 → 修改运行时数值 → 通知 UI 刷新”。Deck 有可以独立调用的容器和移牌能力，Effect 有可以手动装配的事件回调能力，但二者尚未连接成完整的出牌结算流程。

主要源码位于 [CardSystem](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/)。CardSystem、BattleSystem、UISystem 和 Utils 共用 [GameSystem.asmdef](../../FX113A1/Assets/Scripts/GameSystem/GameSystem.asmdef)，当前系统边界由目录和命名空间表达，尚无独立程序集限制跨系统访问。

## 2. 内部目录与依赖总览

```text
CardSystem/
├─ Card/
│  ├─ So/                  CardSo、CardEffectEntry
│  ├─ Entity/              CardDataRuntime、CardAttributeData
│  ├─ Mono/                CardMono
│  ├─ Manager/             CardManager
│  └─ Enum/                CardType、CardOccupation、Rarity、OutOrIn、CardEffect
├─ Deck/
│  ├─ DeckData/            Deck、Hand、DrawDeck、DiscardPile、SharePool
│  └─ Manager/             DeckManager、BattleDeckManager、OutDeckManage
└─ Effect/
   ├─ impact/              Effect、BuffSo
   ├─ Condition/SO/        Condition
   ├─ Trigger/             Trigger、Manager/TriggerManager
   ├─ EffectNameBound/     NameBound
   ├─ EffectContext.cs
   └─ EventBus.cs
```

以下箭头表示“创建、持有或使用”，不代表所有对象已自动接通运行。

```mermaid
flowchart TD
    Factory[CardManager] --> Instance[CardMono]
    Instance --> Template[CardSo]
    Instance --> Runtime[CardDataRuntime]
    Runtime --> Template
    Runtime --> Attribute[CardAttributeData]
    Template --> Entry[CardEffectEntry]
    Entry --> Definition[Effect]
    Runtime --> Definition
    Instance --> Definition
    Definition --> Condition[Condition]
    Definition --> Kind[CardEffect 枚举]
    Registry[NameBound] --> Kind
    Registry --> Context[EffectContext]
    Bus[EventBus] --> Trigger[Trigger]
    Trigger --> Context
    Manager[DeckManager] --> Deck[Deck 及其派生容器]
    Deck --> Instance
```

三个部分的关键边界是：

- Deck 保存 CardMono 引用，不拥有卡牌数值计算或效果执行职责。
- Card 用 Effect 资产标识效果参数，但不执行效果。
- Effect 的定义和注册表使用 Card/Enum 下的 CardEffect，Card 又引用 Effect 类型，因此两个目录之间存在双向类型依赖。当前共用程序集，不是程序集循环引用。
- TriggerManager 为空，尚未承担配置到运行时触发器的装配。

## 3. Card：配置、实例与数值

### 3.1 配置层

[CardSo](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/So/CardSo.cs) 是 ScriptableObject，保存名称、图片、类型、职业、稀有度、基础费用、描述、效果条目，以及 `battleOrManage`、`temp`、`cardClass` 等标记。

[CardEffectEntry](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/So/CardEffectEntry.cs) 是可序列化条目，保存一个 Effect 资产引用和一组 `float` 参数。CardSo 使用条目列表满足 Unity 序列化要求，`GetEffects()` 再转换为 `Dictionary<Effect, List<float>>`。

转换时会复制参数列表，跳过无效条目；重复使用同一个 Effect 引用时，后面的参数覆盖前面的参数。因此当前结构不能通过重复条目表达同一个 Effect 资产的多次独立执行。

配置中的分类枚举分别是：

- `CardType`：Normal、Ability、Curse。
- `CardOccupation`：Warrior、Ranger、Caster、Priest。
- `Rarity`：Common、Uncommon、Rare、Epic、Legendary。
- `OutOrIn`：Both、Out、In、Neither。
- `CardEffect`：DrawCard、RestoreCost、Damage、Defense、RestoreHp；它主要被效果定义和注册表使用。

配置标记和枚举的存在不代表相应业务规则已经实现。

### 3.2 创建入口与实例

[CardManager](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Manager/CardManager.cs) 是静态工厂，`CreateCard(CardSo)` 只调用 `new CardMono(template)`，没有全局实例列表、缓存、实例 ID 或销毁管理。

[CardMono](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Mono/CardMono.cs) 是普通 C# 类，不继承 MonoBehaviour。它持有共享 CardSo 和独立 CardDataRuntime，承担单张卡牌的修改入口与变化通知职责。

```text
CardManager.CreateCard(template)
    → new CardMono(template)
        → 保存 template 引用
        → new CardDataRuntime(template)
            → 复制初始费用
            → 为每个 Effect 建立独立 CardAttributeData
```

实例之间不共享可变费用和效果参数，但共享 CardSo 与 Effect 资产引用。效果参数按 **Effect 资产对象**查询，不是按 CardEffect 枚举查询。

### 3.3 运行时数据与计算

[CardDataRuntime](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Entity/CardDataRuntime.cs) 保存费用和 `Dictionary<Effect, CardAttributeData>`，提供费用读写、效果查询、全部效果重置与重算。

[CardAttributeData](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Entity/CardAttributeData.cs) 保存四组列表：

- `baseValue`：实例当前记录的基础值。
- `currentValue`：重算后的当前值。
- `AMall`：加算累计，初始为 0。
- `MDall`：乘算累计，初始为 1，多次修正相乘。

```text
currentValue[i] = (baseValue[i] + AMall[i]) × MDall[i]
```

CardAttributeData 的修改与重算分开；直接修改后需要调用 `SetAllCurrent()`。CardMono 对应方法则会完成“修改 → 重算 → 通知”。`GetCurrent()` 返回副本，修改返回列表不会写回实例。

`SetEffectBase()` 修改的是实例基础值。之后 Reset 只清除加算和乘算，恢复到这个基础值，不重新读取 CardSo。`ResetAllEffects()` 不恢复费用。

### 3.4 通知链与数据边界

```text
调用方 → CardMono.AddEffectBonus / MultiplyEffectBonus / SetEffectBase
    → Runtime.TryGetEffect
    → 修改 CardAttributeData
    → SetAllCurrent
    → DataChanged
    → 订阅者刷新

调用方 → CardMono.SetCost / ModifyCost
    → Runtime.SetCost
    → DataChanged
```

当前边界需要在重构时明确：

- `GetCardData()` 返回可变 Runtime，`TryGetEffect()` 返回可变 CardAttributeData；绕过 CardMono 修改不会发布 DataChanged。
- CardSo 具有公开 setter。修改共享模板不会主动通知所有实例，已复制的费用和参数也不会自动同步。
- 数值修改通知只表示卡牌数据变化，不表示抽牌、出牌或牌堆成员变化。
- CardMono 的费用接口没有非负约束，Demo 中的下限由调用方处理。
- UI 描述读取模板文本，当前不会按运行时效果参数自动生成描述。

## 4. Deck：容器与流转操作

### 4.1 牌堆类型

[Deck](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Deck/DeckData/Deck.cs) 是普通 C# 容器基类，保存 `List<CardMono>`。类带 Serializable，但实例列表标记为 NonSerialized，不作为 Inspector 中的持久化卡牌配置。

它提供添加、按索引删除、从末尾抽取、数量、只读成员视图和 Fisher–Yates 洗牌。空堆或无效索引返回 null，添加 null 被忽略。洗牌使用共享 System.Random，没有显式种子入口。

派生关系如下：

```text
Deck
├─ Hand
│  └─ maxHandHold 默认 10；CheckHandHold 超限时移除并返回末张牌
├─ DrawDeck
│  └─ 空派生类，作为抽牌堆类型标记
├─ DiscardPile
│  └─ locked / recycled 列表尚未接入；实际增删仍使用基类 cardList
└─ SharePool
   └─ 空派生类，作为共享池类型标记
```

Hand 的容量检查需要调用方主动执行，不会在添加或移牌时自动发生，也不决定溢出卡牌的去向。

### 4.2 管理器的继承与组合

[DeckManager](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Deck/Manager/DeckManager.cs) 继承 MonoBehaviour，包装添加、删除、抽取和按索引移牌操作。

```text
DeckManager
├─ BattleDeckManager
│  ├─ Hand
│  ├─ BattleDrawDeck : DrawDeck
│  ├─ DiscardPile
│  └─ SharePool
└─ OutDeckManage
   ├─ Hand
   ├─ ManageDrawDeck : DrawDeck
   └─ BattleDrawDeck : DrawDeck
```

两个派生管理器主要保存并暴露容器，没有战斗初始化、回合抽牌、探索行动或战斗结束结算逻辑。二者分别持有的 BattleDrawDeck 没有自动同步关系。

### 4.3 单次移牌的实际行为

```text
DrawCardFromDeck(目标 deck1, 来源 deck2)
    → TakeCardFromDeck(deck1, deck2, 来源.Count - 1)
    → 拒绝空引用或同一牌堆之间的转移
    → 来源.DeleteCard(index)
    → 若取得卡牌：目标.AddToDeck(原实例)
    → 如果目标不是 Hand：目标.Shuffle()
```

这里隐含了“向非手牌容器成功移牌后洗牌”的规则；直接调用 AddCard 没有相同洗牌行为。

移牌保留卡牌身份和数值修正，不创建新实例、不重置数据、不执行效果。Deck 没有唯一归属约束，同一实例可被直接加入多个牌堆；也没有成员变化事件供 UI 自动增删视图。

### 4.4 与业务生命周期的边界

当前没有将牌堆操作接入演示中的卡牌创建、显示和回收流程。UI 视图回收不等于卡牌从手牌移到弃牌堆。

出牌校验、费用支付、手牌容量规则、弃牌分区、共享池流转限制和使用后去向尚未编排。抽牌池与弃牌堆之间也没有自动流转实现。

后续行为应遵循 [卡牌设计总览](../card-system/00-设计总览.md) 及对应生命周期文档，不能将其他卡牌游戏常见的“抽牌堆空后自动洗回弃牌”等行为直接作为本项目需求。

## 5. Effect：定义、装配与分发

### 5.1 配置关系

```text
CardSo / CardEffectEntry
    → Effect
        ├─ Condition
        │  ├─ duration（默认 -1）
        │  └─ TriggerTurn
        ├─ CardEffect
        └─ 另一个 Effect 引用

BuffSo 继承 Effect
    └─ 名称、图标、可叠加标记、最大层数
```

[Effect](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/impact/Effect.cs) 只提供配置读取，没有执行方法；内部另一个 Effect 引用尚无递归或串联执行实现。

Condition 目前只有持续时间与触发时机，没有条件判断和持续时间推进。BuffSo 也只是配置扩展，没有挂载到角色的运行时状态、当前层数和移除逻辑。

### 5.2 运行时对象

- `EffectContext`：保存 TriggerTurn、施法者、目标列表和参数。施法者为 object，目标为 List<object>，参数为 List<int>。
- `Trigger`：保存 TriggerType、Context 和 Action<EffectContext>；`TriggerInvoke()` 将已持有的 Context 传给回调。
- `EventBus`：普通实例类，按 TriggerTurn 保存 Trigger 列表，支持订阅、退订和发布。
- `NameBound`：静态 Dictionary<CardEffect, EffectHandler>，处理函数接收 EffectContext 并返回 bool；当前注册表为空。
- `TriggerManager`：MonoBehaviour 空类，尚未实现装配或订阅生命周期管理。

### 5.3 已实现的手动分发链

```text
调用方创建 EventBus
    → 创建 Trigger，并设置时机、上下文、回调
    → EventBus.Subscribe(trigger)
    → EventBus.Invoke(时机)
    → Trigger.TriggerInvoke()
    → Action(trigger.Context)
```

[EventBus](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/EventBus.cs) 不是全局单例。当前未发现游戏运行代码建立并驱动这条链；现有测试中有独立使用。

同一时机下重复订阅同一 Trigger 实例会去重。发布使用订阅列表快照，因此回调中增删订阅不会破坏遍历，但本次快照中尚未执行的项不会因退订自动取消。

TriggerType 可变，修改后不会自动迁移已注册的分组，需要退订再订阅。EffectContext.Trigger 与 Trigger.TriggerType 是两份独立可变数据，没有自动同步。

### 5.4 尚未接通的配置到结算链

```text
卡牌配置 / 运行时效果参数
    → 解析 Effect 与 Condition
    → 从 NameBound 查找具体处理器
    → 建立 EffectContext 与 Trigger
    → 按生命周期订阅 EventBus
    → 战斗流程发布时机
    → 执行效果并更新角色、卡牌或牌堆
    → 到期或结束时退订、清理
```

上面是缺失环节示意，不是当前已有的自动调用顺序。具体缺口包括装配实现、效果函数、目标类型、订阅生命周期，以及卡牌 float 参数到上下文 int 参数的约定。

## 6. 外部依赖：按系统划分

以下箭头表示代码消费另一系统的类型或接口。事件通知的数据流方向不等于代码依赖方向。

```mermaid
flowchart LR
    UI[UISystem] --> Card[CardSystem]
    Utils[Utils / Demo] --> Card
    Dev[编辑器工具 / 测试] --> Card
    Card --> Battle[BattleSystem：触发时机类型]
    Card --> Infra[Unity / .NET]
```

### 6.1 CardSystem 对外部的依赖

**BattleSystem：已存在类型依赖。** 效果上下文、条件、触发器和总线使用该系统的触发时机枚举。当前未调用战斗管理、场景对象或角色结算接口。

**Unity / .NET：基础设施依赖。** Unity 提供配置资产、纹理、序列化和管理组件；.NET 提供集合、委托、异常与随机数。CardSystem 源码没有直接使用 TMP、uGUI 或 InputSystem 类型。共享 GameSystem 程序集引用 UI 库，不等于 CardSystem 对这些库有直接源码依赖。

**UISystem、Utils：未发现 CardSystem 对它们的直接依赖。** CardSystem 只发布普通 Action 事件，不持有 UI 类型。

### 6.2 外部对 CardSystem 的依赖

**UISystem：展示与通知消费。** 接收运行时卡牌，读取模板、费用与分类，订阅 DataChanged 刷新视图。当前不接入牌堆变化、出牌校验或效果结算。

**Utils / Demo：演示与表现辅助。** 职业颜色映射消费卡牌职业枚举；Demo 创建卡牌、读取并修改费用，再交由 UI 展示。Utils 目录混合了通用工具与业务演示，不能整体视作无业务依赖的底层库。

**BattleSystem：尚未发现反向业务接线。** 回合管理为空，没有实际创建效果总线、发布触发时机、调用抽牌或执行效果的链路。

**编辑器工具与测试：开发期依赖。** 工具创建模板与演示资源，EditMode 测试直接构造并验证卡牌、牌堆、触发器及 UI 绑定；这些接线不等同于游戏运行流程已经接通。

当前未发现已落地的角色属性、伤害、资源、存档、关卡或独立输入系统与 CardSystem 的业务接线。Caster/Target 使用 object 是预留表达，不构成对某个角色系统的显式类型依赖。

## 7. 当前实际接通的跨系统流程

```text
Demo 创建卡牌
    → CardManager.CreateCard(CardSo)
    → CardMono + 独立 Runtime
    → UI 创建视图、绑定 CardMono、订阅 DataChanged

Demo 修改费用
    → CardMono.SetCost
    → Runtime.SetCost
    → DataChanged
    → UI.Refresh

Demo 回收视图
    → 清空卡牌绑定、退订事件
    → 归还 UI 对象池
```

这条链验证了数据与展示的联动，没有经过 DeckManager、EventBus 或具体效果处理器。回收视图没有执行卡牌销毁、牌堆转移或战斗结算。

## 8. 小型重构的切入点

以下仅为基于现有代码的建议，尚未实施，也不扩大为完整战斗功能开发。

### 8.1 对齐命名与真实职责

CardMono 实际是普通 C# 运行时实例，可考虑与 CardInstance 术语对齐。CardManager 目前只承担工厂职责，两个 DeckManager 派生类主要承担容器组合，TriggerManager 则尚无职责实现；应避免从名称推断已有功能。

### 8.2 收敛数值修改与通知入口

明确 CardMono 与 Runtime 谁负责公开写入，避免外部直接修改后漏发通知或漏做重算。现有读取能力与共享模板的修改约束也应同时明确。

### 8.3 明确容器操作与流转规则的分工

DeckManager 当前把通用移牌和“目标非手牌则洗牌”绑定，容量检查却独立在 Hand。重构前先明确移牌、洗牌、容量与溢出分别由谁负责；调整接口时不要无意改变现有行为。

### 8.4 明确效果类型与时机的归属

CardEffect 虽位于 Card/Enum，但主要服务 Effect；Card 与 Effect 因此形成双向目录依赖。可先明确语义归属，再决定是否移动。

TriggerTurn 位于 BattleSystem，目前依赖规模很小。只有需要跨战斗复用或拆分程序集时，再评估共享契约归属，不必为了形式上的解耦立即新增抽象。

### 8.5 把后续功能缺口与结构整理分开

效果装配、具体效果执行、参数精度、目标类型、费用支付与使用后流转属于后续接通功能的工作，不应因目录和类已经存在就假定它们已经实现。

## 9. 文档对照与后续验证

[CardSystem 开发 v0.1](../CardSystem开发v0.1.md) 中的 CardDefinition、CardInstance 等是规划术语，当前实现仍使用 CardSo、CardMono。

[CardSystem 开发 v0.2](../CardSystem开发v0.2.md) 中的 HandManager、HandCardView、选择、取消和确认使用链尚未在 Assets 源码中出现；其中“调用已有打牌逻辑”的前提仍需补齐。

业务规则以 [卡牌设计总览](../card-system/00-设计总览.md) 及其共通、战斗、探索生命周期文档为准。实现现状与设计要求分别维护。

现有测试可作为后续重构的回归基础：

- [MigrationTests](../../FX113A1/Assets/Tests/EditMode/MigrationTests.cs)：覆盖实例数值独立性与通知、效果参数计算与重置、配置序列化、牌堆操作、事件分发和触发上下文等。
- [UIMigrationTests](../../FX113A1/Assets/Tests/EditMode/UIMigrationTests.cs)：覆盖描述拼接、绑定刷新、清空绑定和对象池复用。

重点保持 UI 读取与 DataChanged、Demo 创建与费用修改、移牌的实例身份，以及战斗触发时机类型的兼容性。更名或移动 Unity 配置和组件时，还需检查资源引用与序列化字段迁移。

本次未重新运行上述测试，本文中的覆盖描述不是本次测试通过结果。
