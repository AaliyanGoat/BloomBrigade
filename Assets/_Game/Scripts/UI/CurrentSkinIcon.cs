using UnityEngine;
using UnityEngine.UI;

// Shows the picture of the equipped bee (or hive) skin, e.g. on the Skins button. Updates when the
// player equips another skin.
[RequireComponent(typeof(Image))]
public class CurrentSkinIcon : MonoBehaviour
{
    [SerializeField] private SkinType type = SkinType.Bee;

    private Image image;

    private void Awake() { image = GetComponent<Image>(); }
    private void OnEnable() { Skins.OnChanged += Refresh; Refresh(); }
    private void OnDisable() { Skins.OnChanged -= Refresh; }

    private void Refresh()
    {
        SkinData skin = type == SkinType.Bee ? Skins.CurrentBee : Skins.CurrentHive;
        if (skin != null && skin.icon != null) image.sprite = skin.icon;
    }
}
