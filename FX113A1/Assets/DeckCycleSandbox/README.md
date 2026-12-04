# 牌堆循环测试场景

更新日期：2026-12-04。此目录包含运行界面、测试中间件、示例卡牌、场景、可重跑检查和结果。移除此目录及同级 `DeckCycleSandbox.meta` 即可移除本轮测试内容。

## 亲手运行

1. 等待 Unity 编译完成，保存你正在编辑的场景。
2. 打开 `Assets/DeckCycleSandbox/Scenes/DeckCycleSandbox.unity`，进入 Play Mode。
3. 将 Game 视图设置为 16:9，建议 1600×900 或 1920×1080。使用 Game 页签；不需要从正式游戏入口进入，也不需要配置 CardCatalog 或 RunManager。
4. 初始四个牌堆为空。场景自带 Strike、Guard、Spark 三种独立模板；也可以在根对象 DeckCycleSandbox 的 Templates 列表追加自己的 CardSo。
5. 上方所有带 `>` 的按钮都是循环选择按钮，点击切换选项；不是下拉框。数字输入框从左到右分别为生成索引、生成数量、来源索引、目标索引。

本界面使用项目现有 uGUI 和 Input System。按钮标签使用英文，下面给出操作对应关系。

## 生成卡牌

第一行依次设置模板、目标牌堆、插入方式、索引、数量，点击 **Generate**。

- Top：插入末尾，也就是牌顶。
- Bottom：插入索引 0，也就是牌底。
- Random：从当前合法插入位置中随机选择。
- Index：使用生成索引，合法范围为 0 到当前牌数，包含两端。
- 数量允许 1～1000。每张都是通过 CardFactory 创建的独立实例。
- 批量生成逐张执行；Index 模式每次使用同一个索引，所以多张牌的相对顺序可能反转。失败时反馈实际完成数量。

示例：保持默认目标 DrawDeck、Top，数量改为 6，点击 Generate。抽牌堆应有 6 张牌。

## 跨牌堆转移

第二行依次设置来源、目标、取牌方式、插入方式、来源索引、目标索引，点击 **Transfer one**，每次移动一张。

- DrawMethod：Top / Bottom / Random / Index / SpecifiedCard。
- InsertMethod：Top / Bottom / Random / Index。
- SpecifiedCard：先点击下方牌堆中的卡牌，再将取牌方式切换到 SpecifiedCard。来源必须与该牌当前所在牌堆一致。
- 来源和目标相同、来源为空、索引非法或指定实例不在来源中时，会显示 REJECTED，牌堆应保持不变。
- 非 Index 方式忽略相应索引值，但输入框仍应保持合法整数文本。

建议手动走完：DrawDeck → HandDeck → DiscardDeck → ReserveDeck → DrawDeck。转移后卡牌的 `#编号` 不变，说明沿用同一个实例。

## 查看与洗牌

- 四列常态显示 DrawDeck、HandDeck、DiscardDeck、ReserveDeck 的所有当前卡牌；卡牌多时可滚动。
- 为核对操作，本测试直接显示真实内部顺序：从上到下是索引 0 到末尾，即牌底到牌顶。正式游戏隐藏抽牌顺序的展示规则不在本场景内模拟。
- 每张显示当前索引、测试实例编号、名称与实时费用。相同模板的多张实例具有不同 `#编号`。
- 每列的 **Shuffle** 只洗对应牌堆。数量与实例不变，其他牌堆不变。洗牌可能偶然得到原顺序，不要求每次看起来都不同。
- **Reset all** 清空所有测试牌及成员登记，重新从编号 1 开始。

## 可重复验证

- Play Mode 内点击 **Run isolated checks**：使用独立模型运行检查，项数以状态栏报告为准，不改变你当前手动操作的牌堆。
- 编辑器菜单 **Tools > Deck Cycle Sandbox > Run Play Mode verification**：保存当前修改后，打开本测试场景进入 Play Mode，运行同一套逻辑检查及 UI 按钮检查。结束后自动退出 Play Mode。
- 结果写入 `Results/PlayModeReport.txt`。如果图形环境支持，另写入 `Results/PlayMode.png`。
- **Tools > Deck Cycle Sandbox > Create or rebuild scene**：重新生成场景与缺失的示例模板，已有模板内容保留。执行前先保存当前未命名场景。它只写本测试目录。

验证覆盖：20 种取牌/插入组合、16 种生成目标/插入组合、12 个不同牌堆之间的有向转移、四种牌堆洗牌、空来源、非法索引、未选择实例、同堆拒绝、重置、实例身份和关卡集合一致性。

## 源码修改与临时适配

场景初次搭建没有修改既有业务源码。后续补齐正式 API 时，修改了 `LevelDeckInstance.cs` 与 `DeckTransferContext.cs`，测试中间件同步更新；没有改动正式场景、CardCatalog、模板资产或项目输入设置。

界面接入全部在 `Runtime/DeckCycleModel.cs`，当前不使用反射：

1. 洗牌调用 `LevelDeckInstance.TryShuffleDeck`，使四个牌堆都能单独洗牌。
2. 创建实例后调用 `LevelDeckInstance.TryInsertExtraCard(card, context)`，由正式入口同时完成入堆与额外牌登记；Context 只填写目标字段即可。
3. 跨牌堆转移直接调用 `LevelDeckInstance.TryTransferCard`，没有另写一套转移算法。
4. 所有测试牌都是本关额外牌；基础集合为空，全部集合应与四个牌堆的并集相等。每次操作后检查这一条件。

新牌入堆只读取 Context.ToDeckType、InsertMethod、ToIndex；来源字段不参与检查。取放位置解析由正式代码共用。后续 API 调整导致调用不匹配时，可直接通过编译发现，不再依赖私有字段或内部方法名称。

本测试不执行卡牌的 Effect.Execute，不测试费用支付、出牌、伤害、Buff、真实回合循环或手牌容量上限。当前具体牌堆未实现容量限制，不能把本场景的可接收结果当成最终玩法规则。

## 实际验证结果

见 [测试结果](./Results/测试结果.md) 与 [原始 Play Mode 报告](./Results/PlayModeReport.txt)。
