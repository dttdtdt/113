using UnityEngine;

namespace GameSystem.CharacterSystem.Character.Entity
{
    public class CharacterDataAttribute
    {
        public int Base { get; private set; }
        public int Current { get; private set; }

        public CharacterDataAttribute(int baseValue)
        {
            Base = baseValue;
            Current = baseValue;
        }

        public void SetCurrent(int value)
        {
            Current = value;
        }
        public void ResetCurrent()
        {
            Current = Base;
        }
        public void SetBase(int value)
        {
            Base = value;
        }
    }
}
