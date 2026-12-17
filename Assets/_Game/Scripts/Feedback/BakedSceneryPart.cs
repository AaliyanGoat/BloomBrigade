using UnityEngine;
using UnityEngine.Rendering;

// On every baked scenery object (tree, grass, flower, bush, rock). Its lighting comes from a lightmap
// (URP Baked Lit: one texture read per pixel instead of real-time lighting maths), which is what makes
// the scenery cheap to draw on phones. Baked objects stop casting real-time shadows, so a "Shadow"
// child casts exactly the shadow the object cast before (onto the ground, bees and wasps).
// litMaterials keeps the original real-time materials (used for the shadow and to bake again).
public class BakedSceneryPart : MonoBehaviour
{
    public Material[] litMaterials;
    public MeshRenderer shadowTwin;
    public ShadowCastingMode castShadows = ShadowCastingMode.On;

    [System.NonSerialized] public Material[] bakedCache;   // used by performance tests that switch to live lighting
    [System.NonSerialized] public int savedIndex = -1;

    private void Awake()
    {
        // The object itself only draws its colour; its shadow comes from the twin.
        var r = GetComponent<MeshRenderer>();
        if (r == null) return;
        savedIndex = r.lightmapIndex;
        if (shadowTwin != null) r.shadowCastingMode = ShadowCastingMode.Off;
    }
}
