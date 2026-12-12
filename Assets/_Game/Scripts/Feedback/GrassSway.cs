using System.Collections.Generic;
using UnityEngine;

// Makes the grass and wildflowers beside the lane sway gently, each clump a little out of step with
// its neighbours, and bend hard in the direction of a wind gust (Wind levels). One script moves all
// of them, which is far cheaper than a script on every clump.
public class GrassSway : MonoBehaviour
{
    [SerializeField] private Transform decorRoot;          // the Decor object (and its copies up the lane)
    [SerializeField] private float swayDegrees = 6f;
    [SerializeField] private float swaySpeed = 1.6f;
    [SerializeField] private float windDegreesPerUnit = 9f;   // extra lean per unit of wind

    private readonly List<Transform> plants = new List<Transform>();
    private readonly List<Quaternion> rest = new List<Quaternion>();
    private readonly List<float> phase = new List<float>();
    private float wind;
    private bool collected;

    // Collect once, on the first frame (after GameManager has built the level: March and two-stage
    // levels copy the decor up the lane in their Start).
    private void Collect()
    {
        collected = true;
        Transform parent = decorRoot.parent;
        foreach (Transform t in parent.GetComponentsInChildren<Transform>())
        {
            string n = t.name;
            if (!(n.StartsWith("Grass_") || n.StartsWith("Flower_") || n.StartsWith("Clover_") || n.StartsWith("Plant_"))) continue;
            plants.Add(t);
            rest.Add(t.rotation);
            phase.Add(t.position.x * 0.7f + t.position.z * 0.35f);   // waves roll across the field
        }
    }

    private void Update()
    {
        if (!collected) Collect();
        float time = Time.time * swaySpeed;
        wind = Mathf.Lerp(wind, WindGusts.X, 3f * Time.deltaTime);
        for (int i = 0; i < plants.Count; i++)
        {
            float lean = Mathf.Sin(time + phase[i]) * swayDegrees - wind * windDegreesPerUnit;
            plants[i].rotation = Quaternion.AngleAxis(lean, Vector3.forward) * rest[i];
        }
    }
}
