using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRimba.Systems
{
    public struct RankHistoryEntry
    {
        public string Rank;
        public int Score;
        public float ElapsedSeconds;
        public string Difficulty;
    }

    public struct StageRankResult
    {
        public string Rank;
        public int CompositeScore;
        public int TotalScore;
        public int StyleScore;
        public int TimeBonus;
        public int HpBonus;
        public int NoDeathBonus;
        public int EnemiesDefeated;
        public int Deaths;
        public int Hp;
        public int MaxHp;
        public float ElapsedSeconds;
        public bool SkipRank;
    }

    /// <summary>
    /// Tracks combat style bonuses, environmental kills, elapsed time, deaths, and final Stage Clear rank.
    /// </summary>
    public static class StyleTracker
    {
        public static event Action<string, int> OnStylePopup;
        public static event Action<string, int, string> OnStylePopupDetail;
        public static event Action<string, int, string, Vector3, bool> OnStylePopupWorld;

        public static float StartTime { get; private set; }
        public static int StyleScore { get; private set; }
        public static int EnemiesDefeated { get; private set; }
        public static int DeathCount { get; private set; }
        public static int ParryCount { get; private set; }
        public static int MomentumStrikeCount { get; private set; }
        public static int EnvKillCount { get; private set; }
        private static float _pausedAccumulated;
        private static float _pauseStartRealtime = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetRun()
        {
            StartTime = Time.unscaledTime;
            _pausedAccumulated = 0f;
            _pauseStartRealtime = -1f;
            StyleScore = 0;
            EnemiesDefeated = 0;
            DeathCount = 0;
            ParryCount = 0;
            MomentumStrikeCount = 0;
            EnvKillCount = 0;
        }

        public static void SetPaused(bool paused)
        {
            if (paused)
            {
                if (_pauseStartRealtime < 0f) _pauseStartRealtime = Time.unscaledTime;
            }
            else if (_pauseStartRealtime >= 0f)
            {
                _pausedAccumulated += Mathf.Max(0f, Time.unscaledTime - _pauseStartRealtime);
                _pauseStartRealtime = -1f;
            }
        }

        public static void RecordStyle(string label, int points, string category = "", Vector3? worldPos = null)
        {
            int scaledPoints = Mathf.Max(0, Mathf.RoundToInt(points * GameDifficulty.StyleScoreMultiplier));
            StyleScore += scaledPoints;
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
            string cat = category ?? string.Empty;
            OnStylePopup?.Invoke(label, scaledPoints);
            OnStylePopupDetail?.Invoke(label, scaledPoints, cat);
            OnStylePopupWorld?.Invoke(label, scaledPoints, cat, worldPos.GetValueOrDefault(), worldPos.HasValue);
        }

        public static void RecordEnemyDefeated()
        {
            EnemiesDefeated++;
        }

        public static void RecordDeath()
        {
            DeathCount++;
        }

        public static void GetStageTargets(string sceneName, out float targetStyle, out float parSeconds)
        {
            switch (sceneName)
            {
                case "Stage_1_1":
                    targetStyle = 1800f;
                    parSeconds = 150f;
                    break;
                case "Stage_1_2":
                    targetStyle = 1600f;
                    parSeconds = 160f;
                    break;
                case "Stage_1_3_Boss":
                    targetStyle = 1800f;
                    parSeconds = 180f;
                    break;
                default:
                    targetStyle = 1200f;
                    parSeconds = 150f;
                    break;
            }
        }

        public static string GetLiveStyleRank(string sceneName)
        {
            GetStageTargets(sceneName, out float targetStyle, out _);
            float ratio = StyleScore / Mathf.Max(1f, targetStyle);
            if (ratio >= 1.0f) return "S";
            if (ratio >= 0.65f) return "A";
            if (ratio >= 0.35f) return "B";
            return "C";
        }

        public static int RankToTier(string rank) => rank switch
        {
            "S" => 3,
            "A" => 2,
            "B" => 1,
            _ => 0
        };

        public static Color GetRankColor(string rank) => rank switch
        {
            "S" => new Color(1f, 0.85f, 0.30f, 1f),
            "A" => new Color(1f, 0.62f, 0.22f, 1f),
            "B" => new Color(0.38f, 0.85f, 0.44f, 1f),
            _ => new Color(0.72f, 0.74f, 0.70f, 1f)
        };

        public static StageRankResult EvaluateStageResult(string sceneName, int hp, int maxHp)
        {
            float activePause = _pauseStartRealtime >= 0f ? Mathf.Max(0f, Time.unscaledTime - _pauseStartRealtime) : 0f;
            float elapsed = Mathf.Max(0f, Time.unscaledTime - StartTime - _pausedAccumulated - activePause);

            var res = new StageRankResult
            {
                StyleScore = StyleScore,
                EnemiesDefeated = EnemiesDefeated,
                Deaths = DeathCount,
                Hp = hp,
                MaxHp = maxHp,
                ElapsedSeconds = elapsed
            };

            if (sceneName == "Stage_0_Tutorial")
            {
                res.SkipRank = true;
                res.Rank = string.Empty;
                return res;
            }

            GetStageTargets(sceneName, out float targetStyle, out float parSeconds);
            int timeBonus = elapsed <= parSeconds
                ? 1000
                : Mathf.RoundToInt(Mathf.Clamp01(1f - (elapsed - parSeconds) / (parSeconds * 1.2f)) * 1000f);
            int hpBonus = Mathf.RoundToInt(Mathf.Clamp01((float)hp / Mathf.Max(1, maxHp)) * 600f);
            int noDeathBonus = DeathCount == 0 ? 1000 : (DeathCount == 1 ? 400 : 0);
            int totalScore = StyleScore + timeBonus + hpBonus + noDeathBonus;

            int sReq = Mathf.RoundToInt(targetStyle) + 2100;
            int aReq = Mathf.RoundToInt(targetStyle) + 1100;
            int bReq = Mathf.RoundToInt(targetStyle) + 100;

            res.TotalScore = totalScore;
            res.CompositeScore = totalScore;
            res.TimeBonus = timeBonus;
            res.HpBonus = hpBonus;
            res.NoDeathBonus = noDeathBonus;
            res.Rank = (totalScore >= sReq && DeathCount < 2) ? "S"
                     : (totalScore >= aReq ? "A"
                     : (totalScore >= bReq ? "B" : "C"));
            return res;
        }

        public static string BuildStageClearSummary(int hp, int maxHp)
        {
            StageRankResult res = EvaluateStageResult(SceneManager.GetActiveScene().name, hp, maxHp);
            int mins = (int)(res.ElapsedSeconds / 60f);
            int secs = (int)(res.ElapsedSeconds % 60f);

            if (res.SkipRank)
            {
                return $"TUTORIAL SELESAI!\nWaktu {mins:00}:{secs:00}";
            }

            return $"STAGE CLEAR!  |  SKOR TOTAL: {res.TotalScore}\nStyle {res.StyleScore}  +  Waktu {res.TimeBonus}  +  HP {res.HpBonus}  +  Mati {res.NoDeathBonus}\nWaktu {mins:00}:{secs:00}  |  KO {res.EnemiesDefeated}  |  HP {res.Hp}/{res.MaxHp}  |  Mati {res.Deaths}x";
        }

        private const string HistoryPrefPrefix = "ProjectRimba_RankHist_";
        private const int MaxHistoryEntries = 5;

        public static string NormalizeDifficultyKey(string difficultyName)
        {
            if (string.IsNullOrEmpty(difficultyName)) return "NORMAL";
            string upper = difficultyName.Trim().ToUpperInvariant();
            if (upper == "SANTAI" || upper == "NORMAL" || upper == "GANAS") return upper;
            return "NORMAL";
        }

        private static string GetHistoryKey(string sceneName, string difficultyName)
        {
            return HistoryPrefPrefix + sceneName + "_" + NormalizeDifficultyKey(difficultyName);
        }

        public static List<RankHistoryEntry> LoadRankHistory(string sceneName)
        {
            return LoadRankHistory(sceneName, GameDifficulty.DisplayName);
        }

        public static List<RankHistoryEntry> LoadRankHistory(string sceneName, string difficultyName)
        {
            var list = new List<RankHistoryEntry>(MaxHistoryEntries);
            if (string.IsNullOrEmpty(sceneName)) return list;
            string raw = PlayerPrefs.GetString(GetHistoryKey(sceneName, difficultyName), string.Empty);
            if (string.IsNullOrEmpty(raw)) return list;

            string[] items = raw.Split(';');
            for (int i = 0; i < items.Length; i++)
            {
                if (string.IsNullOrEmpty(items[i])) continue;
                string[] parts = items[i].Split('|');
                if (parts.Length < 4) continue;
                if (!int.TryParse(parts[1], out int score)) continue;
                if (!float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float secs)) continue;
                list.Add(new RankHistoryEntry
                {
                    Rank = parts[0],
                    Score = score,
                    ElapsedSeconds = secs,
                    Difficulty = parts[3]
                });
            }
            return list;
        }

        public static int RecordStageClearHistory(string sceneName, StageRankResult res)
        {
            if (res.SkipRank || string.IsNullOrEmpty(sceneName)) return 0;

            string diffKey = NormalizeDifficultyKey(GameDifficulty.DisplayName);
            var list = LoadRankHistory(sceneName, diffKey);
            var entry = new RankHistoryEntry
            {
                Rank = res.Rank,
                Score = res.TotalScore,
                ElapsedSeconds = res.ElapsedSeconds,
                Difficulty = diffKey
            };
            list.Add(entry);
            list.Sort((a, b) =>
            {
                int tierCmp = RankToTier(b.Rank).CompareTo(RankToTier(a.Rank));
                if (tierCmp != 0) return tierCmp;
                int scoreCmp = b.Score.CompareTo(a.Score);
                if (scoreCmp != 0) return scoreCmp;
                return a.ElapsedSeconds.CompareTo(b.ElapsedSeconds);
            });
            if (list.Count > MaxHistoryEntries) list.RemoveRange(MaxHistoryEntries, list.Count - MaxHistoryEntries);

            var sb = new System.Text.StringBuilder();
            int insertedRank = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (insertedRank == 0 && e.Rank == entry.Rank && e.Score == entry.Score && Mathf.Approximately(e.ElapsedSeconds, entry.ElapsedSeconds) && e.Difficulty == entry.Difficulty)
                {
                    insertedRank = i + 1;
                }
                if (i > 0) sb.Append(';');
                sb.Append(e.Rank).Append('|')
                  .Append(e.Score).Append('|')
                  .Append(e.ElapsedSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append('|')
                  .Append(e.Difficulty);
            }
            PlayerPrefs.SetString(GetHistoryKey(sceneName, diffKey), sb.ToString());
            PlayerPrefs.Save();
            return insertedRank;
        }

        public static string FormatRankHistory(string sceneName, int highlightRank1Based = 0, int maxRows = 5)
        {
            return FormatRankHistory(sceneName, GameDifficulty.DisplayName, highlightRank1Based, maxRows);
        }

        public static string FormatRankHistory(string sceneName, string difficultyName, int highlightRank1Based = 0, int maxRows = 5)
        {
            var list = LoadRankHistory(sceneName, difficultyName);
            if (list.Count == 0) return "BELUM ADA REKOR";
            var sb = new System.Text.StringBuilder();
            int count = Mathf.Min(list.Count, maxRows);
            for (int i = 0; i < count; i++)
            {
                var e = list[i];
                int mins = (int)(e.ElapsedSeconds / 60f);
                int secs = (int)(e.ElapsedSeconds % 60f);
                if (i > 0) sb.Append('\n');
                sb.Append($"#{i + 1}   [{e.Rank}]   {mins:00}:{secs:00}   |   {e.Score} PTS");
                if (i + 1 == highlightRank1Based) sb.Append("  < BARU");
            }
            return sb.ToString();
        }
    }
}
