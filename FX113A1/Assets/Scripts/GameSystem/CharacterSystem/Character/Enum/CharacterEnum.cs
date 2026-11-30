using UnityEngine;

namespace GameSystem.CharacterSystem.Character.Enum
{
    public enum CharacterEnum
    {
        Warrior,
        Priest,
        Caster,
        Ranger,
    }

    public enum CharacterAttributeType
    {
        Health,
        Strength,
        Durability,
        Psycho,
        Faith,
        Luck,
    }

    public enum CharacterSkillType
    {
        Active,
        Passive,
    }

    public enum CharacterStatus
    {
        idle,
        attack,
        gethurt,
        death,
    }
}
