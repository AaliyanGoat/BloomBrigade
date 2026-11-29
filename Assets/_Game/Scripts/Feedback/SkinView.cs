using System.Collections.Generic;
using UnityEngine;

// Shows the equipped skin on a model that is not a pooled bee: the hive cannon (all its evolution
// stages), and the bees and beehive on the menu backdrop. Redraws when the player equips a new skin.
public class SkinView : MonoBehaviour
{
    [SerializeField] private SkinType type = SkinType.Hive;
    [SerializeField] private string[] partNames;      // only renderers with these names (empty = any name)
    [SerializeField] private string[] materialNames;  // only renderers using these materials (empty = any)

    private Renderer[] parts;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        var list = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))   // inactive evolution stages too
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            bool nameOk = partNames == null || partNames.Length == 0 || System.Array.IndexOf(partNames, r.name) >= 0;
            bool matOk = materialNames == null || materialNames.Length == 0 || (r.sharedMaterial != null && System.Array.IndexOf(materialNames, r.sharedMaterial.name) >= 0);
            if (nameOk && matOk) list.Add(r);
        }
        parts = list.ToArray();
        block = new MaterialPropertyBlock();
    }

    private void OnEnable() { Skins.OnChanged += Refresh; Refresh(); }
    private void OnDisable() { Skins.OnChanged -= Refresh; }

    private void Refresh()
    {
        if (parts == null) return;
        Skins.Apply(type == SkinType.Bee ? Skins.CurrentBee : Skins.CurrentHive, parts, block);
    }
}
