using System;

namespace SuperTower.Runtime.Characters
{
    [Serializable]
    public struct CharacterStats
    {
        public static readonly CharacterStats Zero = new CharacterStats(0, 0, 0);

        public int Hp;
        public int Atk;
        public int Spd;
        public int CritRate;
        public int CritDamage;
        public int Accuracy;
        public int Resistance;

        public CharacterStats(int hp, int atk, int spd)
            : this(hp, atk, spd, 0, 0, 0, 0)
        {
        }

        public CharacterStats(int hp, int atk, int spd, int critRate, int critDamage, int accuracy, int resistance)
        {
            Hp = hp;
            Atk = atk;
            Spd = spd;
            CritRate = critRate;
            CritDamage = critDamage;
            Accuracy = accuracy;
            Resistance = resistance;
        }

        public static CharacterStats operator +(CharacterStats left, CharacterStats right)
        {
            return new CharacterStats(
                left.Hp + right.Hp,
                left.Atk + right.Atk,
                left.Spd + right.Spd,
                left.CritRate + right.CritRate,
                left.CritDamage + right.CritDamage,
                left.Accuracy + right.Accuracy,
                left.Resistance + right.Resistance);
        }
    }

    [Serializable]
    public struct CharacterAptitudes
    {
        public float Hp;
        public float Atk;
        public float Spd;
        public float CritRate;
        public float CritDamage;
        public float Accuracy;
        public float Resistance;

        public CharacterAptitudes(float hp, float atk, float spd)
            : this(hp, atk, spd, 0f, 0f, 0f, 0f)
        {
        }

        public CharacterAptitudes(float hp, float atk, float spd, float critRate, float critDamage, float accuracy, float resistance)
        {
            Hp = hp;
            Atk = atk;
            Spd = spd;
            CritRate = critRate;
            CritDamage = critDamage;
            Accuracy = accuracy;
            Resistance = resistance;
        }
    }

}
