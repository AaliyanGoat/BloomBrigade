using System;
using UnityEngine;

// Owning, buying and equipping skins. The classic skins are always owned.
// Everything goes through the save file and is saved straight away.
public static class Skins
{
    public static event Action OnChanged;   // skin views and the Skins screen redraw

    private static GameCatalog Catalog => GameCatalog.Instance;

    public static bool Owns(SkinData s) => s.isDefault || s.price <= 0 || SaveSystem.Data.ownedSkins.Contains(s.id);
    public static bool IsEquipped(SkinData s) => (s.type == SkinType.Bee ? SaveSystem.Data.beeSkin : SaveSystem.Data.hiveSkin) == s.id;
    public static bool CanBuy(SkinData s) => !Owns(s) && PlayerStats.Honey >= s.price;

    public static SkinData CurrentBee => Find(SaveSystem.Data.beeSkin, SkinType.Bee);
    public static SkinData CurrentHive => Find(SaveSystem.Data.hiveSkin, SkinType.Hive);

    // The equipped skin of a type; if the id is unknown, the default one.
    private static SkinData Find(string id, SkinType type)
    {
        SkinData fallback = null;
        foreach (SkinData s in Catalog.skins)
        {
            if (s.type != type) continue;
            if (s.id == id) return s;
            if (s.isDefault) fallback = s;
        }
        return fallback;
    }

    // Pay honey and equip it at once. Returns false if it is owned already or too expensive.
    public static bool Buy(SkinData s)
    {
        if (!CanBuy(s)) return false;
        SaveSystem.Data.honey -= s.price;
        SaveSystem.Data.ownedSkins.Add(s.id);
        Equip(s);   // saves
        return true;
    }

    public static void Equip(SkinData s)
    {
        if (!Owns(s)) return;
        if (s.type == SkinType.Bee) SaveSystem.Data.beeSkin = s.id; else SaveSystem.Data.hiveSkin = s.id;
        SaveSystem.Save();
        OnChanged?.Invoke();
    }

    // Recolour renderers with a skin using a MaterialPropertyBlock (the shared materials are untouched).
    // A textured part gets the skin's greyscale texture; every part gets the skin colour.
    public static void Apply(SkinData skin, Renderer[] renderers, MaterialPropertyBlock block)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (skin == null || skin.isDefault) { r.SetPropertyBlock(null); continue; }
            r.GetPropertyBlock(block);
            Material m = r.sharedMaterial;
            bool textured = m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
            if (textured && skin.greyTexture != null) block.SetTexture("_BaseMap", skin.greyTexture);
            block.SetColor("_BaseColor", skin.tint);
            block.SetFloat("_Metallic", skin.metallic);
            block.SetFloat("_Smoothness", skin.smoothness);
            r.SetPropertyBlock(block);
        }
    }
}