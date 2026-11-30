using System.Collections.Generic;
using GameSystem.BattleSystem.Enum;
using System;
using GameSystem.GameSystem.BattleSystem.Turn;
using UnityEngine;

namespace GameSystem.CardSystem.Effect.Trigger.Manager
{
    public class TriggerManager
    {
        private static TriggerManager _instance;

        private Guid _dispatchToken = Guid.NewGuid();

        public static TriggerManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    // TODO 以后可以添加报错提示
                    Debug.LogError("TriggerManager instance is not initialized.");
                    return null;
                }
                return _instance;
            }
        }

        private readonly Dictionary<TriggerTurn, List<EffectTriggerInstance>> _handlers = new();

        public static bool TryGetInstance(out TriggerManager manager)
        {
            manager = _instance;
            return manager != null;
        }

        private TriggerManager()
        {
        }

        public bool Subscribe(EffectTriggerInstance effectTrigger)
        {
            if (!ReferenceEquals(_instance, this) || effectTrigger == null) return false;
            var trigger = effectTrigger.TriggerCondition.TriggerTurn;
            if (!_handlers.TryGetValue(trigger, out var list))
            {
                list = new List<EffectTriggerInstance>();
                _handlers[trigger] = list;
            }
            if (!list.Contains(effectTrigger)) list.Add(effectTrigger);
            return true;
        }

        public void Unsubscribe(EffectTriggerInstance effectTrigger)
        {
            if (!ReferenceEquals(_instance, this)) return;
            if (effectTrigger == null) return;
            var trigger = effectTrigger.TriggerCondition.TriggerTurn;
            if (!_handlers.TryGetValue(trigger, out var list)) return;
            list.Remove(effectTrigger);
        }

        /// <summary>
        /// 由回合流程发布当前时机；保留到期先移除、再执行的规则。
        /// </summary>
        /// <param name="currentTurnContext"></param>
        public void InvokeTrigger(TurnContext currentTurnContext)
        {
            if (currentTurnContext == null) throw new ArgumentNullException(nameof(currentTurnContext));
            if (!ReferenceEquals(_instance, this)) return;
            if (!_handlers.TryGetValue(currentTurnContext.TriggerTurn, out var list)) return;

            var token = _dispatchToken;

            // 遍历一遍，然后剔除过期的触发器
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var effectTrigger = list[i];
                if (effectTrigger.ExpiredCheck(currentTurnContext))
                {
                    Unsubscribe(effectTrigger);
                }
            }

            foreach (var effectTrigger in list.ToArray())
            {
                // 清理或切关后，停止本批次尚未执行的旧注册。
                if (token != _dispatchToken) break;
                effectTrigger.TriggerInvoke(currentTurnContext);
            }
        }

        public static void Initialize()
        {
            Clear();
            _instance = new TriggerManager();
        }

        public static void Clear()
        {
            Reset();
            _instance = null;
        }

        public static void Reset()
        {
            if (_instance == null) return;
            _instance._dispatchToken = Guid.NewGuid();
            _instance._handlers.Clear();
        }
    }
}
