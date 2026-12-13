using Nithin.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public event Action<PlayerSaveData> LoadedData;

    private PlayerSaveData playerSaveData;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerScoreUpdated += StoreDataAndSaveGame;
        GameEvents.OnPlayerCurrencyUpdated += StoreCurrencyAndSaveData;
    }


    private void OnDisable()
    {
        GameEvents.OnPlayerScoreUpdated -= StoreDataAndSaveGame;
        GameEvents.OnPlayerCurrencyUpdated -= StoreCurrencyAndSaveData;
    }

    private void Start()
    {
        playerSaveData = SaveManager.LoadPlayerData();
        if (playerSaveData == null)
        {
            Debug.Log("No data exists, creating one");
            playerSaveData = new();

            playerSaveData.score = 0;
            playerSaveData.currencyAmount = 150;

            SaveManager.SavePlayerData(playerSaveData);
        }
        GameEvents.OnPlayerDataLoaded(playerSaveData);
        Debug.Log("Player data loaded");
    }

    private void StoreDataAndSaveGame(int score)
    {
        playerSaveData = new();
        playerSaveData.score = score;
        SaveManager.SavePlayerData(playerSaveData);
    }
    private void StoreCurrencyAndSaveData(int obj)
    {
        playerSaveData = new();
        playerSaveData.currencyAmount = obj;
        SaveManager.SavePlayerData(playerSaveData);
    }
}