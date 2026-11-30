using GameSystem.CharacterSystem.Character.Entity;
using GameSystem.CharacterSystem.Character.Enum;
using GameSystem.CharacterSystem.Character.SO;
using System.Collections.Generic;
using GameSystem.CharacterSystem.Character.Component.Model;
using UnityEngine;

namespace GameSystem.CharacterSystem.Character.Mono
{
    public class CharacterMono : MonoBehaviour
    {
        private CharacterRuntimeData runtimeData;//玩家数据

        private Dictionary<CharacterEnum, int> Occupation = new Dictionary<CharacterEnum, int>();//职业，分配点数

        private Model model;//模型组件，包含模型帧动画


        public void SetRuntimeData(CharacterRuntimeData data)
        {
            runtimeData = data;
        }

        public CharacterRuntimeData GetRuntimeData() => runtimeData;

        public int GetValue(CharacterAttributeType type) => runtimeData.GetValue(type);

        public int GetBaseValue(CharacterAttributeType type) => runtimeData.GetBaseValue(type);



        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            if (runtimeData == null && runtimeData.Config != null)
            {
                runtimeData = new CharacterRuntimeData(runtimeData.Config);
                Occupation.Add(runtimeData.Config.GetCharacterType(),1);
                model.SetCardModel(runtimeData.Config.GetCardFrames().GetCardModel());
            }
        }

        // Update is called once per frame
        void Update()
        {
        
        }
    }
}
