# CardSystem 重构评估与改进计划

> 更新日期：2026-11-30。
> 重构前基线见 [CardSystem 结构与依赖分析](./02-CardSystem结构与依赖分析.md)。当前状态包含工作区内尚未提交的改动。

## 1. 当前结论

本轮重构改善了卡牌实例、效果配置、数值计算和变化通知的职责划分。现有结构可以继续使用，后续按执行链、生命周期与牌堆规则逐步完善。

原评估中的第 1 项“确定执行入口如何取得运行时数值”已经完成：CardInstance 已提供 UseCard，独立即时效果和扳机效果能取得各自的运行数据，并经 EffectContext 进入执行或注册入口。

这一完成状态限定于入口、数据传递和注册调用。具体伤害、抽牌、生成卡牌、施加 Buff 的业务结算仍为占位实现；费用支付、出牌校验、使用后流转及回合系统的实际事件发布也尚未接入。

原六项改进的当前状态：

1. 执行入口与运行时数值传递：**已完成**。
2. 将默认数值读取从 CardInstance 中移出去：**已完成**。
3. 触发器与 Buff 的运行状态：**卡牌扳机部分已实现，回合接线待完成，Buff 暂缓**。
4. 按来源移除临时数值修正：**暂缓，等待修正来源设计完成**。
5. 收紧共享配置集合：**已完成，只读接口、序列化编辑与保存重载验证通过**。
6. 整理 Deck 业务规则：**待处理，作为独立一轮改进**。

## 2. 相比重构前的改善

### 2.1 卡牌实例职责统一

重构前的 CardMono、CardDataRuntime 和 CardAttributeData 分别承担实例包装、数据保存与列表数值计算。现在由 [CardInstance](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Entity/CardInstance.cs) 统一提供配置读取、运行时数值访问、修改和变化通知。

工厂、牌堆、UI 和演示入口已迁移到 CardInstance。partial 文件分别组织配置展示信息、费用、即时效果、扳机效果和执行入口，调用方可以直接读取 CardName、Cost 等属性。

创建入口已按职责更名为 [CardFactory](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Factory/CardFactory.cs)，目录与命名空间同步归入 Card/Factory。效果模板命名空间已与 EffectTemplate 目录统一，并为旧命名空间的具体效果和 BuffSo 添加 MovedFrom 迁移标记。无调用方的空 EventBus 已移除。

具体即时效果统一放在 Effect/EffectTemplate/InstantEffects，数值对象放在 Effect/Attributes，TriggerManager 与 EffectTriggerInstance 同置于 Effect/Trigger。目录调整同步迁移命名空间和调用引用，并保留移动文件及目录的 Unity GUID。

partial 是同一个类的源码组织方式；CardInstance 仍需限制在卡牌自身数据与效果执行组织职责内，避免继续承担整个战斗流程。

### 2.2 效果配置语义明确

即时效果通过具体类型保存对应配置，例如 DamageEffect 保存伤害默认值，ApplyBuffEffect 保存 BuffSo 与层数，GenerateCardEffect 保存 CardSo、数量和目标牌堆种类。

TriggeredEffect 组合触发条件与一个即时效果。BuffSo 保存施加时即时效果和扳机效果配置，不再充当 IEffect 的执行对象。

CardEffect 枚举继续作为类型标识，由具体即时效果固定返回，避免枚举与实际类型被配置成不同含义。

### 2.3 运行数值归属明确

配置保留默认值，CardInstance 为每张卡建立独立计算器：

```text
CardSo
    → CardInstance
        ├─ 费用计算器
        ├─ InstantEffect → 单个 EffectAttributeData
        └─ TriggeredEffect → 命名三元组
            ├─ durationTurns
            ├─ intervalTurns
            └─ instantEffectAmount
```

扳机内部即时效果的数值属于这条扳机记录，不重复放入独立即时效果表。无需新增 TriggerAttributeData 包装类，也无需为每种效果增加独立的 Runtime 类。

### 2.4 变化通知覆盖直接数值修改

[EffectAttributeData](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/Attributes/EffectAttributeData.cs) 修改基础值、加算、乘算或重置后发布 Changed。CardInstance 将其转为 DataChanged，UI 订阅实例刷新。

因此直接通过即时效果或扳机三元组修改计算器，也能触发卡牌通知。设置费用与批量重置会合并通知，在最终状态完成后刷新。

## 3. 第 1 项 执行入口与数值传递已完成

### 3.1 统一入口

[CardInstance.Execution.cs](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/Entity/CardInstance.Execution.cs) 提供：

```csharp
bool UseCard(object caster, IEnumerable<object> targets, TurnContext turnContext = null)
```

施法者、目标和当前回合信息由外部出牌流程传入。UseCard 内部不向 TurnManager 申请回合信息，而是复制传入的 TurnContext，作为本次用牌与注册的时间基准。

纯即时效果可以不提供 TurnContext；含扳机效果时必须提供回合信息，并且当前关卡的 TriggerManager 已初始化。

UseCard 先检查效果类型、数值绑定和注册所需数据，再按配置顺序执行。每个效果拥有独立的 EffectContext、目标列表和回合上下文副本；目标与施法者实体本身保留原引用。

### 3.2 独立即时效果

```text
UseCard
    → GetInstantAmount(effect)
    → Context.Amount
    → effect.Execute(context)
```

效果执行前读取当前运行数值，因此前序效果引起的数值变化可以影响后续效果。具体效果结算应使用 Context.Amount，而不是直接使用模板中的默认值。

### 3.3 扳机效果注册与执行

```text
UseCard
    → GetTriggerData(triggeredEffect)
    → Context.TriggerData 与回合信息
    → TriggeredEffect.Execute(context)
    → 创建 EffectTriggerInstance
    → TriggerManager.Subscribe(instance)

回合流程发布时机
    → TriggerManager.InvokeTrigger(currentTurnContext)
    → 移除到期注册
    → 判断间隔
    → 读取绑定计算器的当前值
    → 内部 InstantEffect.Execute(context)
```

[TriggeredEffect.Execute](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/EffectTemplate/TriggeredEffect.cs) 已从返回固定 true 改为真实注册调用。注册失败会返回 false，注册时不会立即执行内部即时效果。

[EffectTriggerInstance](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/Trigger/EffectTriggerInstance.cs) 保存计算器引用或其快照，不需要保存来源 CardInstance 才能取得实时数值。卡牌移动牌堆时仍保留同一实例与计算器，已经注册的实时数据读取可以继续跟随变化。

### 3.4 三项数值独立控制快照

- TriggerCondition.SnapshotDurationTurns：持续回合数是否快照。
- TriggerCondition.SnapshotIntervalTurns：触发间隔是否快照。
- TriggeredEffect.SnapshotAmount：内部即时效果量是否快照。

三个配置均为 bool，默认 false。实时模式保留原计算器引用；快照模式创建独立计算器，初始值取注册时的 CurrentValue，而非原始 BaseValue。

永久持续时间使用 -1，不创建持续时间计算器。三个开关在注册时确定绑定方式，不在每次执行时重新选择。

注册实例克隆一次 Context 和目标列表，随后在自己的同步执行过程中复用 Context。注册所需的 TriggerData 不复制到最终即时效果的 Context 中；最终执行使用已解析的 Amount 等值。

### 3.5 上下文字段

[EffectContext](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/EffectContext.cs) 保留施法者、目标和可选数据：

- Amount 为 float?，表示本次执行数值。
- Targets 保存目标列表，使用复数名称；每个效果独立复制列表，实体本身仍保留原引用。
- DurationTurns、IntervalTurns 为 int?，表示本次读取的触发规则数值。
- TurnContext 提供注册或当前触发时的回合信息。
- TriggerData 为可空命名三元组，用于注册时传递运行计算器。

null 表示未提供或不适用，0 是有效值，持续时间 -1 表示永久。每种效果只使用并校验自身需要的属性，无需额外增加即时或扳机类型判断标记。

### 3.6 返回值与责任边界

UseCard 按配置顺序执行，某项 Execute 返回 false 时停止后续效果，已经执行的效果不自动回滚。缺少回合信息、管理器或数值绑定等可预见问题会在开始执行前检查。

费用支付、目标是否合法、是否允许出牌，以及使用后进入哪个牌堆由外部出牌流程负责。UseCard 当前只组织效果调用。

伤害、抽牌、生成卡牌和施加 Buff 的具体 Execute 仍抛出 NotImplementedException；入口不会将这些异常伪装成执行成功。第 1 项完成不等于这些结算功能已经实现。

## 4. 第 2 项 默认数值读取已完成收敛

InstantEffect 已提供只读 BaseAmount。DamageEffect、ApplyBuffEffect、DrawEffect 和 GenerateCardEffect 分别返回各自的伤害、层数、抽牌数和生成数配置，原有序列化字段及专用读取属性保留。

CardInstance.GetBaseAmount 及其具体效果类型 switch 已移除。独立即时效果通过 effect.BaseAmount 初始化计算器，扳机内部即时效果通过 effect.Effect.BaseAmount 初始化计算器。新增即时效果只需实现自身契约，卡牌实例无需增加具体类型分支。

这一数值契约仅适用于 InstantEffect，没有向 IEffect 加入统一 Value，也没有改变条件的两个独立数值。BaseAmount 仍是配置默认值，运行时修正只作用于实例计算器。

## 5. 第 3 项 卡牌扳机运行逻辑已建立

### 5.1 已确定的时间规则

- 以当前回合号减去注册回合号，计算经过的回合数。
- 间隔为 0 时，每次匹配事件都允许执行。
- 正数间隔按注册回合起点取模，注册回合差值为 0 也符合条件。
- 有限持续时间在回合差值大于等于当前持续时间时到期，先移除再分发。
- 永久持续时间不参与有限时间判断。

上述规则不使用“距上一次执行经过多久”的计数方式。实时修改间隔会改变相对于注册回合的周期；持续时间与间隔相等时，到期边界上的执行会先被移除。这是当前已确定的行为。

### 5.2 管理器生命周期

[TriggerManager](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/Trigger/TriggerManager.cs) 为普通类，通过静态入口访问当前关卡实例：

```text
关卡开始 → Initialize → 清理旧状态并创建新实例
运行期间 → TryGetInstance → 注册、退订或发布触发时机
关卡结束 → Clear → 清空注册并解除当前实例引用
```

Reset、Clear 和 Initialize 会更换 Guid 分发标识，使正在执行的旧分发批次停止。旧管理器引用不能继续处理注册、退订和分发。

普通退订保留列表快照语义：已经取得的本次分发快照继续执行，下一次分发不再包含该注册。

### 5.3 尚未接入的部分

InvokeTrigger 已作为公开入口供回合流程调用，但 TurnManager 尚未实际发布这些事件，关卡流程也仍需调用初始化与清理方法。

Buff 的拥有者、当前层数、运行数值和移除流程暂不在本轮实现范围内。后续施加 Buff 时建立独立 BuffInstance，再决定需要复用哪些扳机管理能力。

## 6. 第 4 项 按来源撤销数值修正

本项暂缓。修正来源尚未设计，待来源的标识、生命周期与移除规则明确后再确定实现方案，当前不新增来源记录或修正句柄。

EffectAttributeData 目前保存加算累计与乘算累计，支持全部 Reset，不支持删除某个来源的贡献。

当 A 提供伤害 +2、B 提供伤害乘以 1.5 时，A 到期应只移除 A 的贡献。接入有持续时间的修正时，应增加来源记录或修正句柄，移除后重算；不能依赖反向除法恢复乘算状态。

当前只有持久修改时可以继续保留累计方式；这项工作与卡牌升级无关，也不要求恢复升级参数列表。

## 7. 第 5 项 共享配置集合已收紧

[CardSo](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Card/So/CardSo.cs) 的 Effects、Description，以及 [BuffSo](../../FX113A1/Assets/Scripts/GameSystem/CardSystem/Effect/EffectTemplate/BuffSo.cs) 的 OnApplyEffects、TriggeredEffects 已对外提供 IReadOnlyList。非空列表通过 AsReadOnly 包装，不直接暴露原 List；未配置的列表返回空集合。

原有私有 List、字段名与序列化标记保留，Inspector 仍通过原字段编辑配置。CardInstance 直接转发配置的只读集合，不再重复包装。现有业务代码没有依赖这些集合的公开增删接口，运行时脚本编译通过，既有 115 项隔离断言回归通过。

实例数值表只在构造时建立，因此运行期间仍约定不修改共享效果配置。只读集合保护集合结构，不会深度冻结效果对象，也不能阻止 Inspector 或反射直接修改私有字段。若以后支持编辑期热修改或实例效果增删，需要另行设计重建实例或同步数值表的流程；当前 UseCard 的前置检查继续拒绝缺失绑定的效果。

触发实例构造时已有必要参数检查，UseCard 也会检查漏配。Unity EditMode 已验证 SerializedObject 配置编辑，以及实际资产保存、卸载和重载后的多态类型、嵌套效果、资产引用与快照开关。Inspector 已补齐 Editor 专用类型选择器：CardSo 可选择即时或扳机效果，Buff 与扳机内部字段只允许即时类型；支持清空、撤销与重做，新增类型和编辑操作均已验证。

## 8. 第 6 项 Deck 留待独立整理

Deck 已使用 CardInstance 保存和转移同一个卡牌实例，业务规则基本沿用原型：

- 向非 Hand 容器成功移牌后隐式洗牌。
- 手牌容量没有统一接入所有生成和转移途径。
- 同一实例仍可被直接加入多个牌堆。
- 牌堆没有成员变化通知，卡牌 DataChanged 不能代替成员增删事件。

接入抽牌和生成效果时，应统一生成与转移的规则入口、接收检查、失败结果和成员通知。规则以 [战斗阶段卡牌生命周期](../card-system/02-战斗阶段卡牌生命周期.md) 为准，不添加默认的自动弃牌回收流程。

## 9. 验证与后续顺序

本轮执行入口实现后，99 项临时隔离断言验证了即时效果取值、真实扳机注册调用、全部 8 种快照组合、上下文隔离、前置失败检查和切关后的注册限制。Unity 依赖使用类型桩，具体结算通过记录用的效果子类验证调用。

第 2 项完成后，回归验证扩展为 115 项断言，新增四种默认数值映射、实例隔离，以及直接继承 InstantEffect 的新效果初始化、执行和扳机注册验证；无需修改 CardInstance 的类型分派。

此前 Assets/Scripts 下运行时源码已使用实际 Unity、uGUI 和 TMP 程序集编译通过；115 项临时隔离断言提供了前期验证。

本轮曾在 Unity 6000.3.29f1 内完成脚本编译，36 个 EditMode 用例全部通过，覆盖实例与数值、执行入口、8 种快照组合、触发管理器生命周期、只读集合、真实 SO 资产保存重载，以及编辑器类型选择和撤销重做。随后在临时项目副本中运行的 5 个 Play Mode 用例也全部通过，验证了真实 Update 驱动的即时执行、扳机注册与触发、实时与快照规则、切关与销毁清理。效果末端使用记录型测试子类，未实现实际结算。

按照用户要求，本轮新增的测试源码、临时接线、样例资产、结果文件及复测说明现已移除。上述数量仅记录历史验证结果，当前项目不保留这轮可直接重跑的测试套件。业务代码与正式效果类型选择器保留；完整战斗结算与完整构建仍未验证。

后续顺序建议：

1. 按配置需求完善漏配检查，并在新增效果类型时持续验证编辑配置。
2. 按具体玩法需求实现即时效果结算，并将回合流程接到 InvokeTrigger。
3. 生成与抽牌接入时整理 Deck 规则和成员事件。
4. Buff 逻辑明确后，再实现 BuffInstance。按来源移除修正单独暂缓，待修正来源设计完成后再安排。

继续保留 partial 分组、单值计算器、即时与扳机两张表、命名三元组和普通事件通知。当前不新增卡牌升级、逐效果 Runtime 类、TriggerAttributeData 包装类或通用字段索引。
