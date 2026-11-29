using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nithin.Core
{
    /// <summary>
    /// Initializes Unity Gaming Services Analytics and records gameplay events.
    /// </summary>
    public class AnalyticsManager : MonoBehaviour
    {
        public static AnalyticsManager Instance { get; private set; }

        [Header("Debug")]
        [SerializeField] private bool flushImmediatelyOnEvent;

        private readonly Queue<(string eventName, Dictionary<string, object> parameters)> _pendingEvents = new();
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerSaveDataLoaded += HandlePlayerSaveDataLoaded;
            GameEvents.OnPlayerScoreUpdated += TrackScoreUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerSaveDataLoaded -= HandlePlayerSaveDataLoaded;
            GameEvents.OnPlayerScoreUpdated -= TrackScoreUpdated;
        }

        private async void Start()
        {
            await InitializeAnalyticsAsync();
        }

        /// <summary>
        /// Initializes Unity Services, starts Analytics data collection, and flushes any queued events.
        /// </summary>
        public async Task InitializeAnalyticsAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    await UnityServices.InitializeAsync();
                }

                AnalyticsService.Instance.StartDataCollection();
                _isInitialized = true;

                Debug.Log($"[AnalyticsManager] Initialized. SessionID: {AnalyticsService.Instance.SessionID}, UserID: {AnalyticsService.Instance.GetAnalyticsUserID()}");

                FlushPendingEvents();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AnalyticsManager] Failed to initialize Unity Analytics: {ex.Message}");
            }
        }

        private void HandlePlayerSaveDataLoaded(PlayerSaveData saveData)
        {
            TrackSessionStarted(SceneManager.GetActiveScene().name, saveData != null ? saveData.score : 0);
        }

        public void TrackSessionStarted(string sceneName, int initialScore)
        {
            TrackCustomEvent("session_started", new Dictionary<string, object>
            {
                { "scene_name", string.IsNullOrEmpty(sceneName) ? "Unknown" : sceneName },
                { "initial_score", initialScore }
            });
        }

        public void TrackEnemyDestroyed(string enemyName, DeathReason deathReason, int scoreValue)
        {
            TrackCustomEvent("enemy_destroyed", new Dictionary<string, object>
            {
                { "enemy_name", string.IsNullOrEmpty(enemyName) ? "Enemy" : enemyName },
                { "death_reason", deathReason.ToString() },
                { "score_value", scoreValue }
            });
        }

        public void TrackScoreUpdated(int score)
        {
            TrackCustomEvent("score_updated", new Dictionary<string, object>
            {
                { "score", score }
            });
        }

        public void TrackShopPurchase(string itemName, int price, int remainingAmount, bool success)
        {
            TrackCustomEvent("shop_purchase", new Dictionary<string, object>
            {
                { "item_name", string.IsNullOrEmpty(itemName) ? "UnknownItem" : itemName },
                { "price", price },
                { "remaining_amount", remainingAmount },
                { "success", success }
            });
        }

        public void TrackCustomEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            if (string.IsNullOrWhiteSpace(eventName))
            {
                return;
            }

            if (!_isInitialized)
            {
                _pendingEvents.Enqueue((eventName, parameters));
                return;
            }

            RecordAndMaybeFlush(eventName, parameters);
        }

        /// <summary>
        /// Triggers a batch of representative gameplay events and flushes them immediately.
        /// </summary>
        [ContextMenu("Send Sample Analytics Events")]
        public void SendSampleEvents()
        {
            TrackSessionStarted(SceneManager.GetActiveScene().name, 0);
            TrackEnemyDestroyed("Enemy_Prefab_1", DeathReason.Player, 2);
            TrackScoreUpdated(10);
            TrackShopPurchase("Item_1", 50, 150, true);
            Flush();
        }

        public void Flush()
        {
            if (!_isInitialized)
            {
                return;
            }

            AnalyticsService.Instance.Flush();
            Debug.Log("[AnalyticsManager] Flushed analytics events.");
        }

        private void FlushPendingEvents()
        {
            while (_pendingEvents.Count > 0)
            {
                var (eventName, parameters) = _pendingEvents.Dequeue();
                RecordAndMaybeFlush(eventName, parameters, flushImmediately: false);
            }

            AnalyticsService.Instance.Flush();
        }

        private void RecordAndMaybeFlush(string eventName, Dictionary<string, object> parameters, bool? flushImmediately = null)
        {
            if (parameters != null && parameters.Count > 0)
            {
                AnalyticsService.Instance.CustomData(eventName, parameters);
            }
            else
            {
                AnalyticsService.Instance.CustomData(eventName);
            }

            Debug.Log($"[AnalyticsManager] Recorded event '{eventName}'.");

            if (flushImmediately ?? flushImmediatelyOnEvent)
            {
                AnalyticsService.Instance.Flush();
            }
        }
    }
}
