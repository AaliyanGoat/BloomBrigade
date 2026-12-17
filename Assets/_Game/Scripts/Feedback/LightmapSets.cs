using System.Collections.Generic;
using UnityEngine;

// The scenery's baked light for each time of day (Morning, Noon, Sunset, Night). Every bake uses the
// same scene and settings, so the objects sit in the same places in every lightmap; only the light
// differs. When a level starts, GameManager picks the set for that level's time of day.
public class LightmapSets : MonoBehaviour
{
    [System.Serializable]
    public class Set
    {
        public string timeOfDay;
        public Texture2D[] lightmaps;
    }

    [SerializeField] private List<Set> sets = new List<Set>();

    public void Store(string timeOfDay, Texture2D[] lightmaps)
    {
        sets.RemoveAll(s => s.timeOfDay == timeOfDay);
        sets.Add(new Set { timeOfDay = timeOfDay, lightmaps = lightmaps });
    }

    public void Apply(TimeOfDay tod)
    {
        if (tod == null) return;
        Set set = sets.Find(s => s.timeOfDay == tod.name);
        if (set == null || set.lightmaps == null || set.lightmaps.Length == 0) return;
        var data = new LightmapData[set.lightmaps.Length];
        for (int i = 0; i < data.Length; i++) data[i] = new LightmapData { lightmapColor = set.lightmaps[i] };
        LightmapSettings.lightmaps = data;
    }
}
