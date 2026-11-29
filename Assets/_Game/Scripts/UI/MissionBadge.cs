using TMPro;
using UnityEngine;

// Red circle with a number on the Missions button: how many finished missions wait to be claimed.
public class MissionBadge : MonoBehaviour
{
    [SerializeField] private GameObject badge;
    [SerializeField] private TextMeshProUGUI countText;

    private void OnEnable() { SaveSystem.OnChanged += Refresh; Refresh(); }
    private void OnDisable() { SaveSystem.OnChanged -= Refresh; }

    private void Refresh()
    {
        int n = Missions.ClaimableCount;
        badge.SetActive(n > 0);
        countText.text = n.ToString();
    }

    // A small bounce so the badge catches the eye.
    private void Update()
    {
        if (badge.activeSelf) badge.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
    }
}
