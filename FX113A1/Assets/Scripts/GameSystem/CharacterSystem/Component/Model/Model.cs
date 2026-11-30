using System;
using UnityEngine;
using System.Collections.Generic;

namespace GameSystem.CharacterSystem.Character.Component.Model
{
    public class Model : ScriptableObject
    {
        [SerializeField] private Sprite CardModel;

        [SerializeField] private Animator animator;

        public void SetCardModel(Sprite sprite)
        {
            CardModel = sprite;
        }

        public Sprite GetCardModel() => CardModel;

        public void PlayAnim(string animationName)
        {
            if (animator != null)
            {
                animator.Play(animationName);
            }
        }
    }
}
