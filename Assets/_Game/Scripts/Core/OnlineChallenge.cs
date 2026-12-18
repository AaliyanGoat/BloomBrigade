using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// Online feature: today's Daily Challenge is read from a small JSON file on GitHub with UnityWebRequest
// (a REST GET). The file says which levels can be the challenge and how much bonus honey a win pays,
// so both can be changed live, without a new build. With no internet the game works as normal and
// the menu shows a friendly "offline" message instead.
public static class OnlineChallenge
{
    public const string Url = "https://raw.githubusercontent.com/AaliyanGoat/BloomBrigade/main/Online/daily_challenge.json";
    private const int TimeoutSeconds = 8;

    public enum Status { NotStarted, Loading, Ready, Offline }

    [Serializable] private class Entry { public int level; }
    [Serializable] private class Feed { public int version; public int bonusHoney; public string message; public Entry[] challenges; }

    public static Status State { get; private set; } = Status.NotStarted;
    public static int LevelNumber { get; private set; }     // 1-based, as shown to the player
    public static int BonusHoney { get; private set; }
    public static string Message { get; private set; } = "";
    public static event Action OnChanged;

    private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");
    public static bool DoneToday => SaveSystem.Data.lastChallengeDay == Today;

    // Start the download once per launch (the menu calls this; later calls do nothing).
    public static IEnumerator Fetch()
    {
        if (State == Status.Loading || State == Status.Ready) yield break;
        State = Status.Loading;
        OnChanged?.Invoke();

        using (UnityWebRequest req = UnityWebRequest.Get(Url))
        {
            req.timeout = TimeoutSeconds;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success) { GoOffline(req.error); yield break; }
            Feed feed = null;
            try { feed = JsonUtility.FromJson<Feed>(req.downloadHandler.text); }
            catch (Exception e) { GoOffline(e.Message); yield break; }
            if (feed == null || feed.challenges == null || feed.challenges.Length == 0) { GoOffline("empty feed"); yield break; }

            // The same challenge for everyone on the same (UTC) day: day number modulo the list length.
            int day = (int)(DateTime.UtcNow.Date - new DateTime(2026, 1, 1)).TotalDays;
            int levelCount = GameCatalog.Instance.levels.Count;
            LevelNumber = Mathf.Clamp(feed.challenges[Mod(day, feed.challenges.Length)].level, 1, levelCount);
            BonusHoney = Mathf.Max(0, feed.bonusHoney);
            Message = feed.message ?? "";
            State = Status.Ready;
            OnChanged?.Invoke();
        }
    }

    private static int Mod(int a, int n) => ((a % n) + n) % n;

    private static void GoOffline(string why)
    {
        Debug.Log("Daily challenge offline: " + why);
        State = Status.Offline;
        OnChanged?.Invoke();
    }

    // Called when a level is won. Pays the bonus once per day if it was today's challenge level.
    public static int TryClaim(int levelIndex)
    {
        if (State != Status.Ready || DoneToday || levelIndex + 1 != LevelNumber || BonusHoney <= 0) return 0;
        SaveSystem.Data.lastChallengeDay = Today;
        PlayerStats.AddHoney(BonusHoney);   // also saves
        OnChanged?.Invoke();
        return BonusHoney;
    }
}
