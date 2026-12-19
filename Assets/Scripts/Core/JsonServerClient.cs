using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Nithin.Core
{
    public class JsonServerClient : MonoBehaviour
    {
        [Header("Server Settings")]
        [SerializeField] private string _baseUrl = "http://127.0.0.1:3000";
        [SerializeField] private int _timeoutSeconds = 10;

        [Header("Quick Inspector Test")]
        [SerializeField] private string _testKey = "player1";

        private string BuildUrl(string key)
        {
            string trimmedBase = _baseUrl.TrimEnd('/');
            string safeKey = Uri.EscapeDataString(key);
            return $"{trimmedBase}/json/{safeKey}";
        }

        public Coroutine SendJson(string key, string json, Action<bool, string> onComplete = null)
        {
            return StartCoroutine(SendJsonCoroutine(key, json, onComplete));
        }

        public Coroutine SendData<T>(string key, T data, Action<bool, string> onComplete = null)
        {
            string json = JsonUtility.ToJson(data);
            return SendJson(key, json, onComplete);
        }

        public Coroutine FetchJson(string key, Action<bool, string, string> onComplete)
        {
            return StartCoroutine(FetchJsonCoroutine(key, onComplete));
        }

        public Coroutine FetchData<T>(string key, Action<bool, T, string> onComplete)
        {
            return FetchJson(key, (success, json, error) =>
            {
                if (!success)
                {
                    onComplete?.Invoke(false, default, error);
                    return;
                }

                try
                {
                    T data = JsonUtility.FromJson<T>(json);
                    onComplete?.Invoke(true, data, null);
                }
                catch (Exception ex)
                {
                    onComplete?.Invoke(false, default, $"JSON parse error: {ex.Message}");
                }
            });
        }

        public Coroutine DeleteJson(string key, Action<bool, string> onComplete = null)
        {
            return StartCoroutine(DeleteJsonCoroutine(key, onComplete));
        }

        public Coroutine ListKeys(Action<bool, string, string> onComplete)
        {
            return StartCoroutine(ListKeysCoroutine(onComplete));
        }

        private IEnumerator SendJsonCoroutine(string key, string json, Action<bool, string> onComplete)
        {
            string url = BuildUrl(key);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = _timeoutSeconds;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log($"[JsonServerClient] Saved '{key}' successfully.");
                    onComplete?.Invoke(true, null);
                }
                else
                {
                    string error = $"HTTP {request.responseCode}: {request.error} {request.downloadHandler.text}";
                    Debug.LogError($"[JsonServerClient] Failed to save '{key}': {error}");
                    onComplete?.Invoke(false, error);
                }
            }
        }

        private IEnumerator FetchJsonCoroutine(string key, Action<bool, string, string> onComplete)
        {
            string url = BuildUrl(key);

            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = _timeoutSeconds;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string json = request.downloadHandler.text;
                    Debug.Log($"[JsonServerClient] Fetched '{key}' successfully.");
                    onComplete?.Invoke(true, json, null);
                }
                else
                {
                    string error = $"HTTP {request.responseCode}: {request.error} {request.downloadHandler.text}";
                    Debug.LogWarning($"[JsonServerClient] Failed to fetch '{key}': {error}");
                    onComplete?.Invoke(false, null, error);
                }
            }
        }

        private IEnumerator DeleteJsonCoroutine(string key, Action<bool, string> onComplete)
        {
            string url = BuildUrl(key);

            using (var request = UnityWebRequest.Delete(url))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = _timeoutSeconds;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log($"[JsonServerClient] Deleted '{key}' successfully.");
                    onComplete?.Invoke(true, null);
                }
                else
                {
                    string error = $"HTTP {request.responseCode}: {request.error} {request.downloadHandler.text}";
                    Debug.LogError($"[JsonServerClient] Failed to delete '{key}': {error}");
                    onComplete?.Invoke(false, error);
                }
            }
        }

        private IEnumerator ListKeysCoroutine(Action<bool, string, string> onComplete)
        {
            string url = $"{_baseUrl.TrimEnd('/')}/json";

            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = _timeoutSeconds;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(true, request.downloadHandler.text, null);
                }
                else
                {
                    string error = $"HTTP {request.responseCode}: {request.error} {request.downloadHandler.text}";
                    Debug.LogError($"[JsonServerClient] Failed to list keys: {error}");
                    onComplete?.Invoke(false, null, error);
                }
            }
        }

        [ContextMenu("Test Send Sample PlayerSaveData")]
        private void TestSendSample()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[JsonServerClient] Enter Play Mode to run network tests.");
                return;
            }

            var sample = new PlayerSaveData
            {
                score = 120,
                health = 100,
                currencyAmount = 50
            };

            SendData(_testKey, sample);
        }

        [ContextMenu("Test Fetch Sample PlayerSaveData")]
        private void TestFetchSample()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[JsonServerClient] Enter Play Mode to run network tests.");
                return;
            }

            FetchData<PlayerSaveData>(_testKey, (success, data, error) =>
            {
                if (success && data != null)
                {
                    Debug.Log($"[JsonServerClient] Loaded -> score={data.score}, health={data.health}, currency={data.currencyAmount}");
                }
            });
        }
    }
}
