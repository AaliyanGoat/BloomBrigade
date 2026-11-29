using UnityEngine;
using UnityEngine.UI;

// The Skins screen: two tabs (Bees, Hives), each a grid of skin cards. The menu backdrop's bees and
// hive show the equipped skins straight away (through SkinView), so the player sees the change.
public class SkinsScreen : MonoBehaviour
{
    [SerializeField] private SkinCard[] cards;     // enough for the bigger of the two tabs
    [SerializeField] private Button beeTab;
    [SerializeField] private Button hiveTab;
    [SerializeField] private Image beeTabImage;
    [SerializeField] private Image hiveTabImage;
    [SerializeField] private Color activeTab = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color idleTab = new Color(1f, 1f, 1f, 0.6f);

    private SkinType shown = SkinType.Bee;

    private void Awake()
    {
        beeTab.onClick.AddListener(() => Show(SkinType.Bee));
        hiveTab.onClick.AddListener(() => Show(SkinType.Hive));
    }

    private void OnEnable() { Skins.OnChanged += Redraw; SaveSystem.OnChanged += Redraw; Show(shown); }
    private void OnDisable() { Skins.OnChanged -= Redraw; SaveSystem.OnChanged -= Redraw; }

    private void Show(SkinType type)
    {
        shown = type;
        beeTabImage.color = type == SkinType.Bee ? activeTab : idleTab;
        hiveTabImage.color = type == SkinType.Hive ? activeTab : idleTab;
        int i = 0;
        foreach (SkinData s in GameCatalog.Instance.skins)
        {
            if (s.type != type || i >= cards.Length) continue;
            cards[i].gameObject.SetActive(true);
            cards[i].Bind(s);
            i++;
        }
        for (; i < cards.Length; i++) cards[i].gameObject.SetActive(false);
    }

    // Honey or ownership changed: buttons must update (a skin may have become affordable).
    private void Redraw()
    {
        foreach (SkinCard c in cards) if (c.gameObject.activeSelf) c.Refresh();
    }
}
