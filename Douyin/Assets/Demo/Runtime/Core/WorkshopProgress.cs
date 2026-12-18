using System;
using UnityEngine;

namespace NightShift
{
    [Serializable]
    public sealed class WorkshopProgress
    {
        internal const int MaxRank = 5;
        private static readonly int[] UpgradeCosts = { 3, 5, 7, 11 };

        public int Parts;
        public int PaidStages;
        public int BonusPaidStages;
        public int[] WeaponRanks = { 1, 1, 1, 1 };

        // 30 first clears give 108 parts vs. 104 for all four weapons.
        internal static int StageReward(int stage) => stage % 5 == 0 ? 6 : 3;
        internal static int BonusReward(int stage) => stage % 5 == 0 ? 5 : 3;

        internal int Rank(ModuleKind weapon) => WeaponRanks[(int)weapon];

        internal int Cost(ModuleKind weapon)
        {
            int rank = Rank(weapon);
            return rank < MaxRank ? UpgradeCosts[rank - 1] : 0;
        }

        internal bool Upgrade(ModuleKind weapon, int expectedRank)
        {
            if (Rank(weapon) != expectedRank) return false;
            int cost = Cost(weapon);
            if (cost == 0 || Parts < cost) return false;

            Parts -= cost;
            WeaponRanks[(int)weapon]++;
            return true;
        }

        internal int Earn(int stage)
        {
            if (stage < 1 || stage > ShiftRoute.Stops.Length) return 0;
            int bit = 1 << (stage - 1);
            if ((PaidStages & bit) != 0) return 0;

            int earned = StageReward(stage);
            PaidStages |= bit;
            Parts += earned;
            return earned;
        }

        internal int EarnBonus(int stage)
        {
            if (stage < 1 || stage > ShiftRoute.Stops.Length) return 0;
            int bit = 1 << (stage - 1);
            if ((BonusPaidStages & bit) != 0) return 0;

            int earned = BonusReward(stage);
            BonusPaidStages |= bit;
            Parts += earned;
            return earned;
        }

        internal bool HasBonusPaid(int stage)
        {
            if (stage < 1 || stage > ShiftRoute.Stops.Length) return false;
            return (BonusPaidStages & (1 << (stage - 1))) != 0;
        }

        // Only used on pre-workshop data during load. Routine validation is never a grant.
        internal void ImportClears(int completedStages)
        {
            for (int stage = 1; stage <= Mathf.Min(completedStages, ShiftRoute.Stops.Length); stage++)
                Earn(stage);
        }

        internal void Validate()
        {
            Parts = Mathf.Max(0, Parts);
            int mask = (1 << ShiftRoute.Stops.Length) - 1;
            PaidStages &= mask;
            BonusPaidStages &= mask;
            if (WeaponRanks == null || WeaponRanks.Length != 4) Array.Resize(ref WeaponRanks, 4);
            for (int i = 0; i < WeaponRanks.Length; i++)
                WeaponRanks[i] = Mathf.Clamp(WeaponRanks[i], 1, MaxRank);
        }
    }
}
