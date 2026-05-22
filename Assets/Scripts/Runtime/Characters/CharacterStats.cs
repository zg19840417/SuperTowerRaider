using System;

namespace SuperTower.Runtime.Characters
{
    [Serializable]
    public struct CharacterStats
    {
        public static readonly CharacterStats Zero = new CharacterStats(0, 0, 0);

        public int Hp;
        public int Atk;
        public int Def;
        public int Spd;
        public int CritRate;
        public int CritDamage;
        public int Accuracy;
        public int Resistance;
        public int ElementAdvantage;

        public CharacterStats(int hp, int atk, int spd)
            : this(hp, atk, 0, spd, 0, 0, 0, 0)
        {
        }

        public CharacterStats(int hp, int atk, int spd, int critRate, int critDamage, int accuracy, int resistance)
            : this(hp, atk, 0, spd, critRate, critDamage, accuracy, resistance)
        {
        }

        public CharacterStats(int hp, int atk, int def, int spd, int critRate, int critDamage, int accuracy, int resistance)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
            Spd = spd;
            CritRate = critRate;
            CritDamage = critDamage;
            Accuracy = accuracy;
            Resistance = resistance;
            ElementAdvantage = 0;
        }

        public static CharacterStats operator +(CharacterStats left, CharacterStats right)
        {
            return new CharacterStats(
                left.Hp + right.Hp,
                left.Atk + right.Atk,
                left.Def + right.Def,
                left.Spd + right.Spd,
                left.CritRate + right.CritRate,
                left.CritDamage + right.CritDamage,
                left.Accuracy + right.Accuracy,
                left.Resistance + right.Resistance)
            {
                ElementAdvantage = left.ElementAdvantage + right.ElementAdvantage,
            };
        }
    }

    [Serializable]
    public struct CharacterAptitudes
    {
        public float Hp;
        public float Atk;
        public float Def;
        public float Spd;
        public float CritRate;
        public float CritDamage;
        public float Accuracy;
        public float Resistance;

        public CharacterAptitudes(float hp, float atk, float spd)
            : this(hp, atk, 0f, spd, 0f, 0f, 0f, 0f)
        {
        }

        public CharacterAptitudes(float hp, float atk, float spd, float critRate, float critDamage, float accuracy, float resistance)
            : this(hp, atk, 0f, spd, critRate, critDamage, accuracy, resistance)
        {
        }

        public CharacterAptitudes(float hp, float atk, float def, float spd, float critRate, float critDamage, float accuracy, float resistance)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
            Spd = spd;
            CritRate = critRate;
            CritDamage = critDamage;
            Accuracy = accuracy;
            Resistance = resistance;
        }
    }

}
