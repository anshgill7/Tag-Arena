using System;
using UnityEngine;

namespace TagGame
{
    public enum PlayerRole { Runner, Chaser }

    public enum GameState { Home, ReadyCheck, Countdown, Playing, Paused, RoundOver, GameOver }

    public enum AbilityType { None, SpeedSurge, SnareTrap, TrackerPulse }

    public enum DifficultyLevel { Easy, Normal, Hard, Custom }

    public enum ArenaMap { NeonArena, CargoWarehouse, CyberAtrium, MegaCompound }

    public enum GameMode { Classic1v1, FreezeTag }

    [Serializable]
    public struct DifficultySettings
    {
        public DifficultyLevel level;
        public float botChaserSpeed;
        public float botRunnerSpeed;
        public float catchDistance;
        public float botReactionDelay;

        public static DifficultySettings FromPreset(DifficultyLevel level, float customSpeed = 7.6f, float customCatchDist = 1.8f)
        {
            DifficultySettings s = new DifficultySettings();
            s.level = level;

            if (level == DifficultyLevel.Easy)
            {
                s.botChaserSpeed = 6.4f;
                s.botRunnerSpeed = 6.2f;
                s.catchDistance = 1.6f;
                s.botReactionDelay = 0.18f;
            }
            else if (level == DifficultyLevel.Hard)
            {
                s.botChaserSpeed = 8.6f;
                s.botRunnerSpeed = 8.1f;
                s.catchDistance = 2.2f;
                s.botReactionDelay = 0.02f;
            }
            else if (level == DifficultyLevel.Custom)
            {
                s.botChaserSpeed = customSpeed;
                s.botRunnerSpeed = Mathf.Max(4.5f, customSpeed - 0.4f);
                s.catchDistance = customCatchDist;
                s.botReactionDelay = 0.06f;
            }
            else
            {
                s.botChaserSpeed = 7.6f;
                s.botRunnerSpeed = 7.2f;
                s.catchDistance = 1.8f;
                s.botReactionDelay = 0.06f;
            }

            return s;
        }
    }

    [Serializable]
    public struct RoundResult
    {
        public int roundNumber;
        public PlayerRole playerRole;
        public bool wasCaught;
        public float durationSeconds;
        public int coinsCollected;
        public int runnerScore;
        public int chaserScore;
        public int playerPointsEarned;
        public int botPointsEarned;
    }
}
