using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One skin in the Skins screen: picture, name and a button that buys, equips or shows "Equipped".
public class SkinCard : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI buttonLabel;
    [SerializeField] private Image frame;                 // gold frame on the equipped skin
    [SerializeField] private Color equippedColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color normalColor = Color.white;

    private SkinData skin;
    private float punch;

    public void Bind(SkinData data)
    {
        skin = data;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(Press);
        Refresh();
    }

    public void Refresh()
    {
        if (skin == null) return;
        icon.sprite = skin.icon;
        nameText.text = skin.displayName;
        bool owned = Skins.Owns(skin), equipped = Skins.IsEquipped(skin);
        buttonLabel.text = equipped ? "Equipped" : owned ? "Equip" : $"{skin.price} honey";
        button.interactable = !equipped && (owned || Skins.CanBuy(skin));
        frame.color = equipped ? equippedColor : normalColor;
    }

    // Buy (if needed) and equip. A pop and a sound either way.
    private void Press()
    {
        bool ok = Skins.Owns(skin) ? EquipOwned() : Skins.Buy(skin);
        if (AudioManager.Instance != null) { if (ok) AudioManager.Instance.PlayBuy(); else AudioManager.Instance.PlayError(); }
        if (ok) punch = 1f;
    }

    private bool EquipOwned() { Skins.Equip(skin); return true; }

    private void Update()
    {
        if (punch <= 0f) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 4f);
        transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(punch * Mathf.PI));
    }
}
