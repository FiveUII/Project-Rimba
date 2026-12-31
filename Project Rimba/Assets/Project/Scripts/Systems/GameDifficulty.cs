using System;
using UnityEngine;

namespace ProjectRimba.Systems
{
    public enum DifficultyLevel
    {
        Santai = 0,
        Normal = 1,
        Ganas = 2
    }

    public static class GameDifficulty
    {
        private const string PrefKey = "ProjectRimba_Difficulty";
        private static bool _loaded;
        private static DifficultyLevel _current = DifficultyLevel.Normal;

        public static event Action<DifficultyLevel> OnChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
        }

        public static DifficultyLevel Current
        {
            get
            {
                if (!_loaded)
                {
                    int raw = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)DifficultyLevel.Normal), 0, 2);
                    _current = (DifficultyLevel)raw;
                    _loaded = true;
                }
                return _current;
            }
        }

        public static void Set(DifficultyLevel level)
        {
            _current = (DifficultyLevel)Mathf.Clamp((int)level, 0, 2);
            _loaded = true;
            PlayerPrefs.SetInt(PrefKey, (int)_current);
            PlayerPrefs.Save();
            OnChanged?.Invoke(_current);
        }

        public static DifficultyLevel CycleNext()
        {
            var next = (DifficultyLevel)(((int)Current + 1) % 3);
            Set(next);
            return next;
        }

        public static string DisplayName => Current switch
        {
            DifficultyLevel.Santai => "SANTAI",
            DifficultyLevel.Ganas => "GANAS",
            _ => "NORMAL"
        };

        public static Color BadgeColor => Current switch
        {
            DifficultyLevel.Santai => new Color(0.36f, 0.88f, 0.48f, 1f),
            DifficultyLevel.Ganas => new Color(1.00f, 0.38f, 0.26f, 1f),
            _ => new Color(1.00f, 0.89f, 0.59f, 1f)
        };

        public static int PlayerMaxHp => Current switch
        {
            DifficultyLevel.Ganas => 4,
            _ => 5
        };

        public static float PlayerInvincibilityDuration => Current switch
        {
            DifficultyLevel.Santai => 1.55f,
            DifficultyLevel.Ganas => 0.85f,
            _ => 1.20f
        };

        public static float BurnTickInterval => Current switch
        {
            DifficultyLevel.Santai => 5.5f,
            DifficultyLevel.Ganas => 2.8f,
            _ => 4.0f
        };

        public static float HealHoldDuration => Current switch
        {
            DifficultyLevel.Santai => 1.1f,
            DifficultyLevel.Ganas => 1.8f,
            _ => 1.5f
        };

        public static float HealCost => Current switch
        {
            DifficultyLevel.Santai => 30f,
            DifficultyLevel.Ganas => 50f,
            _ => 40f
        };

        public static float ChainsawRushDamage => Current switch
        {
            DifficultyLevel.Santai => 1f,
            _ => 2f
        };

        public static float EnemyHpMultiplier => Current switch
        {
            DifficultyLevel.Santai => 0.80f,
            DifficultyLevel.Ganas => 1.30f,
            _ => 1.00f
        };

        public static float EnemySpeedMultiplier => Current switch
        {
            DifficultyLevel.Santai => 0.85f,
            DifficultyLevel.Ganas => 1.15f,
            _ => 1.00f
        };

        public static float EnemyCooldownMultiplier => Current switch
        {
            DifficultyLevel.Santai => 1.25f,
            DifficultyLevel.Ganas => 0.80f,
            _ => 1.00f
        };

        public static float FireWallSpeedMultiplier => Current switch
        {
            DifficultyLevel.Santai => 0.82f,
            DifficultyLevel.Ganas => 1.15f,
            _ => 1.00f
        };

        public static float StyleScoreMultiplier => Current switch
        {
            DifficultyLevel.Santai => 0.85f,
            DifficultyLevel.Ganas => 1.25f,
            _ => 1.00f
        };
    }
}
