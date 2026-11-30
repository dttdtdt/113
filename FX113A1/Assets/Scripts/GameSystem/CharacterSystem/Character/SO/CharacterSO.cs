using GameSystem.CharacterSystem.Character.Enum;
using GameSystem.CharacterSystem.Character.Component.Model;
using System;
using UnityEngine;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

namespace GameSystem.CharacterSystem.Character.SO
{
    [CreateAssetMenu(fileName = "Character", menuName = "GameSystem/Character")]
    public class CharacterSO : ScriptableObject
    {
        [SerializeField] private int Health;
        [SerializeField] private int Strength;
        [SerializeField] private int Durability;
        [SerializeField] private int Psycho;
        [SerializeField] private int Faith;
        [SerializeField] private int Luck;
        [SerializeField] private CharacterEnum CharacterType;
        [SerializeField] private Model CardFrames;


        public int GetHealth() => Health;
        public int GetStrength() => Strength;
        public int GetDurability() => Durability;
        public int GetPsycho() => Psycho;
        public int GetFaith() => Faith;
        public int GetLuck() => Luck;
        public CharacterEnum GetCharacterType() => CharacterType;
        public Model GetCardFrames() => CardFrames;
    }
}
