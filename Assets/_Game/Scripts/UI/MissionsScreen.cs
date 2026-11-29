using UnityEngine;

// The Missions screen: one row per mission in the catalog, redrawn every time it opens.
public class MissionsScreen : MonoBehaviour
{
    [SerializeField] private MissionRow[] rows;   // in catalog order

    private void OnEnable()
    {
        var missions = GameCatalog.Instance.missions;
        for (int i = 0; i < rows.Length; i++)
        {
            bool used = i < missions.Count;
            rows[i].gameObject.SetActive(used);
            if (used) rows[i].Bind(missions[i]);
        }
    }
}
