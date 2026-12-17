using System;
using System.Collections.Generic;

// Mission progress: gameplay reports what happened (Add / Best), this updates every mission of that
// type, and tells listeners when one is finished. Progress lives in the save file. It is written to
// disk when a mission completes, when honey is claimed, and at the end of every run.
public static class Missions
{
    public static event Action<MissionData> OnCompleted;   // the game shows a "Mission complete!" banner

    private static GameCatalog Catalog => GameCatalog.Instance;

    // Find (or create) the saved progress for a mission.
    public static MissionProgress Progress(MissionData m)
    {
        List<MissionProgress> list = SaveSystem.Data.missions;
        foreach (MissionProgress p in list)
            if (p.id == m.id) return p;
        var created = new MissionProgress { id = m.id };
        list.Add(created);
        return created;
    }

    public static bool IsComplete(MissionData m) => Progress(m).progress >= m.target;
    public static bool CanClaim(MissionData m) => IsComplete(m) && !Progress(m).claimed;

    // How many finished missions are waiting to be claimed (for the red badge on the menu button).
    public static int ClaimableCount
    {
        get
        {
            int n = 0;
            foreach (MissionData m in Catalog.missions) if (CanClaim(m)) n++;
            return n;
        }
    }

    // Counting missions: kills, wins, honey... add the amount.
    public static void Add(MissionType type, int amount)
    {
        if (amount <= 0 || GraphicsBenchmark.Running) return;   // the graphics test never counts toward missions
        foreach (MissionData m in Catalog.missions)
            if (m.type == type) SetProgress(m, Progress(m).progress + amount);
    }

    // "Best ever" missions, like the highest combo: keep the biggest value.
    public static void Best(MissionType type, int value)
    {
        foreach (MissionData m in Catalog.missions)
            if (m.type == type && value > Progress(m).progress) SetProgress(m, value);
    }

    private static void SetProgress(MissionData m, int value)
    {
        MissionProgress p = Progress(m);
        bool wasComplete = p.progress >= m.target;
        p.progress = Math.Min(value, m.target);
        if (!wasComplete && p.progress >= m.target)
        {
            SaveSystem.Save();   // a finished mission is saved straight away
            OnCompleted?.Invoke(m);
        }
    }

    // Claim the honey of a finished mission (once).
    public static bool Claim(MissionData m)
    {
        if (!CanClaim(m)) return false;
        Progress(m).claimed = true;
        PlayerStats.AddHoney(m.reward);   // also saves
        return true;
    }
}
