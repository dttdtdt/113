using System;
using GameSystem.BattleSystem.Enum;
using GameSystem.CardSystem.Deck.Entity;
using GameSystem.CardSystem.Effect.Trigger;

namespace GameSystem.BattleSystem.Turn.Manager
{
    public class TurnManager
    {
        private static TurnManager _instance;

        public static TurnManager Instance => _instance ??
                                              throw new InvalidOperationException(
                                                  "TurnManager  尚未初始化，请先调用 Initialize。");
        private readonly LevelDeckInstance _levelDeck;
        private readonly TriggerManager _triggerManager;
        private bool _battleStarted;
        private bool _playerTurnActive;
        private bool _isTransitioning;

        public int CurrentTurnNumber { get; private set; }
        public TriggerTurn CurrentPhase { get; private set; } = TriggerTurn.Nothing;

        private TurnManager(LevelDeckInstance levelDeck)
        {
            _levelDeck = levelDeck ?? throw new ArgumentNullException(nameof(levelDeck));
            _triggerManager = TriggerManager.Instance;
        }

        public static void Initialize(LevelDeckInstance levelDeck)
        {
            _instance = new TurnManager(levelDeck);
        }

        public static void Clear()
        {
            _instance = null;
        }

        private bool IsCurrent => ReferenceEquals(_instance, this) && _triggerManager.IsCurrent;

        public void StartBattle()
        {
            EnsureAvailable();
            if (_battleStarted) throw new InvalidOperationException("战斗已经开始。");
            _battleStarted = true;
            _isTransitioning = true;
            try
            {
                if (!Publish(TriggerTurn.EnterBattle)) return;
                if (!Publish(TriggerTurn.BeforeBattle)) return;
                if (!Publish(TriggerTurn.StartBattle)) return;
            }
            finally { _isTransitioning = false; }

            if (IsCurrent) BeginPlayerTurn();
        }

        public void BeginPlayerTurn()
        {
            EnsureAvailable();
            if (!_battleStarted) throw new InvalidOperationException("请先开始战斗。");
            if (_playerTurnActive) throw new InvalidOperationException("当前玩家回合尚未结束。");

            _playerTurnActive = true;
            _isTransitioning = true;
            CurrentTurnNumber++;
            try
            {
                if (!Publish(TriggerTurn.BeforeTurn)) return;
                if (!Publish(TriggerTurn.StartTurn)) return;
                if (!Publish(TriggerTurn.BeforePlayerTurn)) return;

                // 入关及玩家回合前效果完成后，仅首次进入时实际洗牌。
                _levelDeck.ShuffleForFirstPlayerTurn();
                if (!Publish(TriggerTurn.StartPlayerTurn)) return;
                Publish(TriggerTurn.DuringPlayerTurn);
                // 补牌、输入控制及敌方阶段在后续流程中接入。
            }
            finally { _isTransitioning = false; }
        }

        public void EndPlayerTurn()
        {
            EnsureAvailable();
            if (!_playerTurnActive) throw new InvalidOperationException("当前没有正在进行的玩家回合。");
            _isTransitioning = true;
            try
            {
                if (!Publish(TriggerTurn.EndPlayerTurn)) return;
                if (!Publish(TriggerTurn.AfterPlayerTurn)) return;
                _playerTurnActive = false;
                // 当前只结束玩家阶段，不自动推进敌方阶段或下一回合。
            }
            finally { _isTransitioning = false; }
        }

        private bool Publish(TriggerTurn phase)
        {
            if (!IsCurrent) return false;
            CurrentPhase = phase;
            _triggerManager.InvokeTrigger(new TurnContext
            {
                CurrentTurnNumber = CurrentTurnNumber,
                TriggerTurn = phase,
            });
            // 触发效果中退出或切关时，停止旧流程的后续阶段。
            return IsCurrent;
        }

        private void EnsureAvailable()
        {
            if (!IsCurrent) throw new InvalidOperationException("此 TurnManager 已失效。");
            if (_isTransitioning) throw new InvalidOperationException("回合阶段正在结算，不能重复推进。");
        }
    }
}
