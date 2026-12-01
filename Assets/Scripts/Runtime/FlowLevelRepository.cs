using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace FLow
{
    public static class FlowLevelRepository
    {
        public const int MaxLevel = FlowReplayQueue.CustomLevelCount;

        // On desktop, StreamingAssets is a directory; on Android, it lives in the APK/JAR.
        // UnityWebRequest supports both. Offline play does not require any server.
        public static IEnumerator Load(int number, Action<LevelDefinition> complete, Action<string> error)
        {
            number = Mathf.Clamp(number, 1, MaxLevel);
            var filename = "A_level_" + number.ToString("000") + ".json";
            var path = Path.Combine(Application.streamingAssetsPath, "Levels", filename);
            string json;

            if (path.Contains("://") || path.Contains("jar:"))
            {
                using (var request = UnityWebRequest.Get(path))
                {
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        error?.Invoke("Cannot load " + filename + ": " + request.error);
                        yield break;
                    }
                    json = request.downloadHandler.text;
                }
            }
            else
            {
                if (!File.Exists(path))
                {
                    error?.Invoke("Missing file: " + path);
                    yield break;
                }
                try { json = File.ReadAllText(path); }
                catch (Exception e)
                {
                    error?.Invoke(e.Message);
                    yield break;
                }
            }

            LevelDefinition level;
            try { level = JsonUtility.FromJson<LevelDefinition>(json); }
            catch (Exception e)
            {
                error?.Invoke("Malformed JSON " + filename + ": " + e.Message);
                yield break;
            }
            if (level == null || level.topGrid == null || level.queueGrid == null || level.tray == null)
            {
                error?.Invoke("Level is missing topGrid / queueGrid / tray: " + filename);
                yield break;
            }
            complete?.Invoke(level);
        }
    }
}
