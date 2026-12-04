using System;
using GameSystem.CardSystem.Deck.Entity;
using GameSystem.CardSystem.Effect.Trigger;
using GameSystem.BattleSystem.Turn.Manager;
using GameSystem.RunSystem.Enum;
using GameSystem.RunSystem.Data;

namespace GameSystem.RunSystem.Manager
{
    public class RunManager
    {
        private static RunManager _instance;

        public RunState RunState { get; private set; }
        public RunGameData RunGameData { get; }
        public LevelDeckInstance LevelDeckInstance { get; private set; }

        private RunManager()
        {
            RunState = RunState.OutBattle;
            RunGameData = new RunGameData();
        }

        public static RunManager Instance => _instance ??
                                             throw new InvalidOperationException("RunManager 尚未初始化，请先调用 Initialize。");

        public void EnterBattle()
        {
            EnsureCurrent();
            if (RunState == RunState.InBattle)
                throw new InvalidOperationException("当前已经在战斗中。");

            var levelDeck = new LevelDeckInstance(RunGameData.RunCards);
            TriggerManager.Initialize();
            TurnManager.Initialize(levelDeck);
            LevelDeckInstance = levelDeck;
            RunState = RunState.InBattle;

            // 后续本关天赋、装备等入关触发效果应在 StartBattle 前完成注册。
            TurnManager.Instance.StartBattle();
        }

        public void ExitBattle()
        {
            EnsureCurrent();
            TurnManager.Clear();
            TriggerManager.Clear();
            LevelDeckInstance = null;
            RunState = RunState.OutBattle;
        }

        private void EnsureCurrent()
        {
            if (!ReferenceEquals(_instance, this))
                throw new InvalidOperationException("此 RunManager 已失效，请使用当前 Instance。");
        }
        public static void Initialize()
        {
            Clear();
            _instance = new RunManager();
        }

        public static void Clear()
        {
            Reset();
            _instance = null;
        }

        public static void Reset()
        {
            if (_instance == null) return;
            _instance.ExitBattle();
            _instance.RunGameData.Clear();
        }
    }
}
