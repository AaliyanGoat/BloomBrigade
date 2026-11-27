using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One reward card on screen: a back side (shown while it flies in) and a front side with the reward.
// RewardCards fills it and animates it; this script only holds the parts.
public class RewardCardView : MonoBehaviour
{
    public Button button;
    public GameObject back;
    public GameObject front;
    public Image frontImage;        // card colour (green upgrade, blue/red special bee, gold honey)
    public Image icon;
    public TextMeshProUGUI badge;   // "FREE UPGRADE", "SPECIAL BEE", "HONEY"
    public TextMeshProUGUI title;
    public TextMeshProUGUI description;
    public TextMeshProUGUI levelText;

    public RectTransform Rect => (RectTransform)transform;

    // Show the reward on the front side.
    public void Fill(RewardCards.Option option)
    {
        frontImage.color = option.color;
        icon.sprite = option.icon;
        icon.enabled = option.icon != null;
        badge.text = option.badge;
        title.text = option.title;
        description.text = option.description;
        levelText.text = option.level;
    }

    // true = front visible, false = back visible.
    public void ShowFront(bool showFront)
    {
        front.SetActive(showFront);
        back.SetActive(!showFront);
    }
}
