using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace Nithin.Core
{
public enum DeathReason
{
    Player,
    TimeOut
}
    public static class GameEvents
    {
        public static Action<PlayerSaveData> OnPlayerSaveDataLoaded;
        public static Action<int> OnPlayerScoreUpdated;
        public static Action<int> OnPlayerCurrencyUpdated;

        public static void OnPlayerDataLoaded(PlayerSaveData playerSaveData)
        {
            OnPlayerSaveDataLoaded?.Invoke(playerSaveData);
            Debug.Log($"---score:{playerSaveData.score}");
        }

        public static void OnScoreUpdated(int score)
        {
            OnPlayerScoreUpdated?.Invoke(score);
        }

        public static void OnCurrencyUpdated(int currency)
        {
            OnPlayerCurrencyUpdated?.Invoke(currency);
        }
    }
}