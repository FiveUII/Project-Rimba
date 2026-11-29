using System;
using UnityEngine;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Tracks combat style bonuses, environmental kills, elapsed time, and final Stage Clear rank.
    /// </summary>
    public static class StyleTracker
    {
        public static event Action<string, int> OnStylePopup;

        public static float StartTime { get; private set; }
        public static int StyleScore { get; private set; }
        public static int EnemiesDefeated { get; private set; }
        public static int ParryCount { get; private set; }
        public static int MomentumStrikeCount { get; private set; }
        public static int EnvKillCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetRun()
        {
            StartTime = Time.unscaledTime;
            StyleScore = 0;
            EnemiesDefeated = 0;
            ParryCount = 0;
            MomentumStrikeCount = 0;
            EnvKillCount = 0;
        }

        public static void RecordStyle(string label, int points, string category = "")
        {
            StyleScore += Mathf.Max(0, points);
            switch (category)
            {
                case "parry":
                    ParryCount++;
                    break;
                case "momentum":
                    MomentumStrikeCount++;
                    break;
                case "env":
                    EnvKillCount++;
                    break;
            }
            OnStylePopup?.Invoke(label, points);
        }

        public static void RecordEnemyDefeated()
        {
            EnemiesDefeated++;
        }

        public static string BuildStageClearSummary(int hp, int maxHp)
        {
            float elapsed = Mathf.Max(0f, Time.unscaledTime - StartTime);
            int mins = (int)(elapsed / 60f);
            int secs = (int)(elapsed % 60f);

            string rank;
            if ((StyleScore >= 900 && hp >= maxHp - 1) || StyleScore >= 1200) rank = "S";
            else if (StyleScore >= 500) rank = "A";
            else if (StyleScore >= 200) rank = "B";
            else rank = "C";

            return $"STAGE CLEAR!  •  RANK {rank}\nWaktu {mins:00}:{secs:00}  |  KO {EnemiesDefeated}  |  Style {StyleScore}";
        }
    }
}
