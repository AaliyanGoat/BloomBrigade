using UnityEngine;

public enum SkinType { Bee, Hive }

// One cosmetic skin, bought with honey in the Skins screen. It only changes colours, never stats.
// Bee skins recolour the bee's body and head; hive skins recolour the hive cannon (not its flowers).
// Textured parts get a greyscale copy of their texture painted in the skin colour, so stripes stay dark.
[CreateAssetMenu(fileName = "Skin", menuName = "Bloom Brigade/Skin")]
public class SkinData : ScriptableObject
{
    public string id = "bee_classic";         // key in the save file
    public string displayName = "Classic";
    public SkinType type = SkinType.Bee;
    public int price = 0;                     // 0 = owned from the start
    public bool isDefault;                    // the classic look: no tint at all
    public Color tint = Color.white;          // the skin colour
    public Texture2D greyTexture;             // greyscale copy of the model's texture (bee body / hive)
    [Range(0f, 1f)] public float metallic = 0f;
    [Range(0f, 1f)] public float smoothness = 0.3f;
    public Sprite icon;                       // picture on the skin card
}
