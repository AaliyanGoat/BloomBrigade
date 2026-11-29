using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One line in the Missions screen: title, goal, progress bar, reward and a Claim button.
public class MissionRow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private RectTransform progressFill;   // pivot on the left, scaled on X from 0 to 1
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private Button claimButton;
    [SerializeField] private TextMeshProUGUI claimLabel;
    [SerializeField] private CanvasGroup group;            // claimed rows fade a little
    [SerializeField] private TextMeshProUGUI rewardPop;    // "+100" that floats up when claimed

    private MissionData mission;
    private float glow;

    public void Bind(MissionData data)
    {
        mission = data;
        claimButton.onClick.RemoveAllListeners();
        claimButton.onClick.AddListener(Claim);
        rewardPop.gameObject.SetActive(false);
        Refresh();
    }

    public void Refresh()
    {
        if (mission == null) return;
        MissionProgress p = Missions.Progress(mission);
        titleText.text = mission.title;
        descriptionText.text = mission.Description;
        progressFill.localScale = new Vector3(Mathf.Clamp01((float)p.progress / mission.target), 1f, 1f);
        progressText.text = $"{p.progress} / {mission.target}";

        bool canClaim = Missions.CanClaim(mission);
        claimButton.interactable = canClaim;
        claimLabel.text = p.claimed ? "Done" : $"+{mission.reward}";
        group.alpha = p.claimed ? 0.55f : 1f;
    }

    // Finished missions gently pulse their button so the player notices them.
    private void Update()
    {
        if (mission == null || !Missions.CanClaim(mission)) { claimButton.transform.localScale = Vector3.one; return; }
        glow += Time.unscaledDeltaTime * 5f;
        claimButton.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(glow));
    }

    private void Claim()
    {
        if (!Missions.Claim(mission)) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayReward();
        Refresh();
        StartCoroutine(PopReward());
    }

    // "+100" rises from the button and fades away.
    private IEnumerator PopReward()
    {
        rewardPop.gameObject.SetActive(true);
        rewardPop.text = $"+{mission.reward} honey";
        Vector2 start = ((RectTransform)claimButton.transform).anchoredPosition;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
        {
            rewardPop.rectTransform.anchoredPosition = start + Vector2.up * (90f * t);
            rewardPop.alpha = 1f - t * t;
            rewardPop.rectTransform.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        rewardPop.gameObject.SetActive(false);
    }
}
