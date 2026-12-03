using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using GameSystem.CardSystem.Effect.impact;
namespace GameSystem
{
    public class TalentSO : ScriptableObject
    {
        [SerializeField]public List<Effect> effects;

    }
}
