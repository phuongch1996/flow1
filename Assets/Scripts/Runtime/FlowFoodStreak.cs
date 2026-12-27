using System;
using UnityEngine;

namespace FLow
{
    public sealed partial class FlowGame
    {
        private const string FoodKey = "FLow.FoodStreak.v1";
        private const string FoodStreakTutorialKey = "FLow.Tutorial.FoodStreak";
        private int FoodLevel => Schedule.foodStreakEvent.levelShow;
        private int FoodDuration => Schedule.foodStreakEvent.durationHours * 3600;
        internal static readonly int[] FoodFactors = { 1, 5, 10, 25, 100 };
        private static readonly int[] FoodBasePoints = { 1, 3, 5 };
        internal bool FoodStreakTutorialSeen => PlayerPrefs.GetInt(FoodStreakTutorialKey, 0) != 0;
        internal string FoodStreakWarnClip => FoodFactor >= 5 ? "x" + FoodFactor : null;
        internal void MarkFoodStreakTutorialSeen()
        {
            PlayerPrefs.SetInt(FoodStreakTutorialKey, 1);
            PlayerPrefs.Save();
        }

        internal sealed class FoodMilestone
        {
            public readonly int Cost;
            public readonly Prize[] Rewards;

            public FoodMilestone(int cost, params Prize[] rewards)
            {
                Cost = cost;
                Rewards = rewards;
            }
        }

        // Each price is for the next milestone, not a cumulative score.
        internal static readonly FoodMilestone[] FoodMilestones =
        {
            new FoodMilestone(1, new Prize(3,15)),
            new FoodMilestone(10, new Prize(1,100)),
            new FoodMilestone(20, new Prize(3,15)),
            new FoodMilestone(50, new Prize(17,10)),
            new FoodMilestone(100, new Prize(3,30)),
            new FoodMilestone(200, new Prize(1,150)),
            new FoodMilestone(300, new Prize(3,30)),
            new FoodMilestone(400, new Prize(17,15)),
            new FoodMilestone(500, new Prize(1,250)),
            new FoodMilestone(1000, new Prize(8,1), new Prize(9,1)),
            new FoodMilestone(600, new Prize(8,1)),
            new FoodMilestone(700, new Prize(3,45)),
            new FoodMilestone(800, new Prize(9,1)),
            new FoodMilestone(900, new Prize(17,20)),
            new FoodMilestone(1200, new Prize(9,1), new Prize(11,1)),
            new FoodMilestone(700, new Prize(3,60)),
            new FoodMilestone(800, new Prize(11,1)),
            new FoodMilestone(900, new Prize(10,1)),
            new FoodMilestone(1000, new Prize(17,25)),
            new FoodMilestone(1500, new Prize(11,1), new Prize(10,1)),
            new FoodMilestone(1100, new Prize(1,1000)),
            new FoodMilestone(1200, new Prize(3,120)),
            new FoodMilestone(1300, new Prize(17,60)),
            new FoodMilestone(1400, new Prize(1,2000)),
            new FoodMilestone(2500, new Prize(1,5000), new Prize(10,5))
        };

        [Serializable]
        private sealed class FoodSeason
        {
            public long end;
            public int wins, score;
        }

        private FoodSeason food;
        internal bool FoodUnlocked => highestLevel >= FoodLevel && (Rules.showPreviewEvents ||
            Schedule.foodStreakEvent.liveOpsEnable && EventNow>=Schedule.foodStreakEvent.Start);
        internal long FoodRemaining => Math.Max(0, (food?.end ?? 0) - UtcSeconds);
        internal int FoodScore => food?.score ?? 0;
        internal int FoodWins => food?.wins ?? 0;
        internal int FoodFactor => FoodFactors[Math.Min(FoodWins, FoodFactors.Length - 1)];
        internal int FoodStage { get; private set; }
        internal int FoodProgress { get; private set; }
        internal bool FoodComplete => FoodStage == FoodMilestones.Length;
        internal bool LeavingBreaksStreak => playing && levelNumber >= FoodLevel && !success && !lossSettled &&
            (completed || lastTrayArrivalFrame >= 0) && FoodWins > 0 && !FoodComplete;

        // Snapshot the last win so a timer rollover cannot change its receipt.
        internal int FoodEarned { get; private set; }
        internal int FoodWinGold { get; private set; }
        internal int FoodFirstReward { get; private set; }
        internal int FoodRewardEnd { get; private set; }
        internal int FoodWinFactor { get; private set; }

        private void LoadFoodStreak()
        {
            string json = PlayerPrefs.GetString(FoodKey);
            if (!string.IsNullOrEmpty(json)) food = JsonUtility.FromJson<FoodSeason>(json);
            RefreshFoodStreak();
            if (food == null) return;
            food.wins = Mathf.Max(0,food.wins);
            food.score = Mathf.Max(0,food.score);
            ResolveFoodStage();
        }

        private void SaveFoodStreak() => PlayerPrefs.SetString(FoodKey,JsonUtility.ToJson(food));

        internal void RefreshFoodStreak()
        {
            if (!FoodUnlocked || FoodRemaining > 0) return;
            long start = Schedule.foodStreakEvent.Start;
            // FoodStreakExecution.ComputeSeasonWindow (RID 12896): first open extends by one cycle when <= 2/3 remains.
            long end = ClimbEnd(UtcSeconds, start, FoodDuration, food == null);
            food = new FoodSeason { end = end };
            FoodStage = FoodProgress = 0;
            SaveFoodStreak();
            PlayerPrefs.Save();
        }

        private void ResolveFoodStage()
        {
            FoodStage = 0;
            FoodProgress = FoodScore;
            while (!FoodComplete && FoodProgress >= FoodMilestones[FoodStage].Cost)
                FoodProgress -= FoodMilestones[FoodStage++].Cost;
        }

        private void RecordFoodStreakWin()
        {
            FoodWinGold = FoodEarned = FoodFirstReward = FoodRewardEnd = 0;
            if (!FoodUnlocked || levelNumber < FoodLevel) return;
            RefreshFoodStreak();
            if (FoodComplete) return;
            FoodWinFactor = FoodFactor;
            FoodEarned = FoodBasePoints[Mathf.Clamp(Difficulty,0,FoodBasePoints.Length-1)] * FoodWinFactor;
            FoodFirstReward = FoodStage;
            food.wins++;
            food.score += FoodEarned;
            ResolveFoodStage();
            FoodRewardEnd = FoodStage;
            int before = gold;
            for (int i = FoodFirstReward; i < FoodRewardEnd; i++)
                GrantPrizes(FoodMilestones[i].Rewards);
            FoodWinGold = gold - before;
            // FinishWin flushes both inventory and progress before displaying rewards.
            SaveFoodStreak();
        }

        private void BreakFoodStreak()
        {
            if (levelNumber < FoodLevel || FoodWins == 0 || FoodComplete) return;
            food.wins = 0;
            SaveFoodStreak();
            PlayerPrefs.Save();
        }
    }
}
