using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Level Select: one button per level. Locked levels are greyed out; won levels show their best stars.
public class LevelSelectScreen : MonoBehaviour
{
    [SerializeField] private Button[] levelButtons;      // in level order
    [SerializeField] private TextMeshProUGUI[] labels;   // "1  Meadow" or "Locked"
    [SerializeField] private TextMeshProUGUI[] starLabels;
    [SerializeField] private Color lockedColor = new Color(0.6f, 0.6f, 0.6f);
    [SerializeField] private Color openColor = Color.white;
    [SerializeField] private Color nextColor = new Color(1f, 0.82f, 0.3f);   // glow on the level to play next

    private int nextLevel = -1;   // first unlocked level with no stars yet (-1 = all done)

    // Each button loads its own level.
    private void Awake()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int index = i;   // copy, so each lambda keeps its own number
            levelButtons[i].onClick.AddListener(() => SceneLoader.LoadLevel(index));
        }
    }

    // Refresh every time the screen opens (a level may have just been unlocked).
    private void OnEnable()
    {
        var levels = GameCatalog.Instance.levels;
        nextLevel = -1;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool unlocked = i < SaveSystem.Data.unlockedLevel && i < levels.Count;
            levelButtons[i].interactable = unlocked;
            levelButtons[i].image.color = unlocked ? openColor : lockedColor;
            labels[i].text = unlocked ? $"{i + 1}  {levels[i].levelName}" : $"{i + 1}  Locked";
            starLabels[i].text = Stars(SaveSystem.GetStars(i));
            if (unlocked && nextLevel < 0 && SaveSystem.GetStars(i) == 0) nextLevel = i;
        }
    }

    // The next level to play slowly glows, so the player knows where to tap.
    private void Update()
    {
        if (nextLevel < 0) return;
        float glow = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
        levelButtons[nextLevel].image.color = Color.Lerp(openColor, nextColor, glow);
    }

    // 2 -> "Stars 2/3" (the font has no star symbol)
    private static string Stars(int count) => $"Stars {count}/3";
}
