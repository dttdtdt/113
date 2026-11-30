using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameSystem.CardSystem.Effect.EffectTemplate
{
    [CreateAssetMenu(fileName = "Buff", menuName = "GameSystem/Buff")]
    [MovedFrom("GameSystem.CardSystem.Effect.impact")]
    public class BuffSo : ScriptableObject
    {
        [SerializeField] private string buffName;
        [SerializeField] private Texture2D icon;
        [SerializeField] private bool stackable;
        [SerializeField] private int maxStack;

        [SerializeReference] private List<InstantEffect> onApplyEffects = new();
        [SerializeField] private List<TriggeredEffect> triggeredEffects = new();

        public string BuffName => buffName;

        public Texture2D Icon => icon;

        public bool Stackable => stackable;

        public int MaxStack => maxStack;

        // 配置集合仅供读取，运行期间不修改共享模板的效果结构。
        public IReadOnlyList<InstantEffect> OnApplyEffects => onApplyEffects?.AsReadOnly()
            ?? (IReadOnlyList<InstantEffect>)Array.Empty<InstantEffect>();

        public IReadOnlyList<TriggeredEffect> TriggeredEffects => triggeredEffects?.AsReadOnly()
            ?? (IReadOnlyList<TriggeredEffect>)Array.Empty<TriggeredEffect>();
    }
}
