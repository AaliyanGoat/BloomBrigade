using System.Collections.Generic;
using TMPro;
using UnityEngine;

// March levels: the counter floating above a wasp camp ("12"), counting down as its wasps die.
// The hive stops in front of a camp until IsCleared.
public class CampMarker : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;

    private readonly List<Wasp> wasps = new List<Wasp>();
    private int remaining;

    public bool IsCleared => remaining <= 0;
    public float Z => transform.position.z;

    // Called by MarchController after the camp's wasps have been spawned.
    public void Track(List<Wasp> campWasps)
    {
        wasps.Clear();
        wasps.AddRange(campWasps);
        remaining = wasps.Count;
        label.gameObject.SetActive(true);
        label.text = remaining.ToString();
    }

    // Count the wasps still alive. A pooled wasp that died is either inactive or flagged dead.
    private void Update()
    {
        if (remaining <= 0) return;
        int alive = 0;
        foreach (Wasp w in wasps) if (w.gameObject.activeSelf && !w.IsDead) alive++;
        if (alive == remaining) return;
        remaining = alive;
        label.text = remaining.ToString();
        if (remaining <= 0) label.gameObject.SetActive(false);
    }
}
