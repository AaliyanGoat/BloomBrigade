using System.Collections.Generic;
using UnityEngine;

// March levels: the lane is stretched to marchLength, the nest moves to the far end, and the hive
// walks forward on its own. It stops stopDistance before any standing hedge or uncleared wasp camp,
// and only walks on once that is cleared. The camera rig follows the hive. Does nothing on normal levels.
public class MarchController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private Transform hive;          // the hive cannon
    [SerializeField] private Transform hiveZone;      // where wasps damage the hive (moves with it)
    [SerializeField] private Transform nest;
    [SerializeField] private Transform cameraRig;
    [SerializeField] private Transform laneFloor;
    [SerializeField] private Transform wallLeft;
    [SerializeField] private Transform wallRight;
    [SerializeField] private Transform meadow;
    [SerializeField] private Transform decor;         // trees and plants, copied up the lane
    [SerializeField] private WaspSpawner waspSpawner;
    [SerializeField] private Hedge hedgePrefab;
    [SerializeField] private CampMarker campPrefab;

    [Header("Tuning")]
    [SerializeField] private float marchSpeed = 2.5f;    // units per second
    [SerializeField] private float stopDistance = 12f;   // stops this far before a hedge, camp or the nest
    [SerializeField] private float decorRepeat = 44f;    // length of one copy of the decoration
    [SerializeField] private float beeRange = 24f;       // bees fly this far ahead, so the hive must march up to each obstacle

    private LevelData level;
    private bool active;    // March: the hive walks on its own
    private bool stages;    // Two-stage level: the hive moves up once, between the stages
    private float hiveStartZ, zoneStartZ, rigStartZ;
    private readonly List<Hedge> hedges = new List<Hedge>();
    private readonly List<CampMarker> camps = new List<CampMarker>();

    // Called once by GameManager. Stretches the lane and places hedges and camp counters.
    public void Build(LevelData levelData)
    {
        level = levelData;
        hiveStartZ = hive.position.z; zoneStartZ = hiveZone.position.z; rigStartZ = cameraRig.position.z;
        LaneProgress.Offset = 0f; LaneProgress.HiveZ = hiveStartZ;
        active = level.march;
        stages = level.twoStages && !level.march;
        LaneProgress.BeeRange = active ? beeRange : 0f;
        if (stages) ExtendLane(44f + level.stage2Distance);   // room for the second stage
        if (!active) return;

        float length = level.marchLength;
        ExtendLane(length);
        nest.position = new Vector3(nest.position.x, nest.position.y, length - 2f);

        foreach (HedgeSetup h in level.hedges)
        {
            Hedge hedge = Instantiate(hedgePrefab, new Vector3(0f, 0f, h.z), Quaternion.identity, transform);
            hedge.Setup(level.Harder(h.health));
            hedges.Add(hedge);
        }
        foreach (CampSetup c in level.camps)
            camps.Add(Instantiate(campPrefab, new Vector3(0f, 2.8f, c.z), Quaternion.identity, transform));
    }

    // A copy of the decor uses the same place in the baked lightmap as the original (same trees, same light).
    private static void CopyBakedLight(Transform original, Transform copy)
    {
        MeshRenderer[] from = original.GetComponentsInChildren<MeshRenderer>(true);
        MeshRenderer[] to = copy.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < from.Length && i < to.Length; i++)
        {
            to[i].lightmapIndex = from[i].lightmapIndex;
            to[i].lightmapScaleOffset = from[i].lightmapScaleOffset;
        }
    }

    // Stretch the lane, walls and meadow to "length" and copy the trees up the lane.
    private void ExtendLane(float length)
    {
        Stretch(laneFloor, length + 4f); Stretch(wallLeft, length + 4f); Stretch(wallRight, length + 4f);
        meadow.position = new Vector3(meadow.position.x, meadow.position.y, length / 2f);
        meadow.localScale = new Vector3(meadow.localScale.x, 1f, (length + 80f) / 10f);
        for (float z = decorRepeat; z < length + 10f; z += decorRepeat)
        {
            Transform copy = Instantiate(decor, decor.parent);
            copy.position = decor.position + Vector3.forward * z;
            Transform copyMeadow = copy.Find(meadow.name);
            if (copyMeadow != null) copyMeadow.gameObject.SetActive(false);   // one meadow only (no flicker)
            CopyBakedLight(decor, copy);
        }
    }

    // Two-stage levels: glide the hive (and with it the camera) up to the second stage.
    public System.Collections.IEnumerator AdvanceStage(float distance, float seconds)
    {
        float from = hive.position.z, to = hiveStartZ + distance;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            SetHiveZ(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        SetHiveZ(to);
    }

    // Lane pieces are centred on Z length/2 and as long as the lane.
    private static void Stretch(Transform piece, float length)
    {
        piece.position = new Vector3(piece.position.x, piece.position.y, length / 2f - 2f);
        piece.localScale = new Vector3(piece.localScale.x, piece.localScale.y, length);
    }

    // Restart: hive and camera back to the start, grass regrows, camps refilled.
    public void ResetForNewRun()
    {
        SetHiveZ(hiveStartZ);
        if (!active) return;
        foreach (Hedge hedge in hedges) hedge.ResetForNewRun();
        for (int i = 0; i < camps.Count; i++) camps[i].Track(waspSpawner.SpawnCamp(level.camps[i]));
    }

    // Walk forward while Playing, up to stopDistance before the next blocker.
    private void Update()
    {
        if (!active || GameManager.Instance.State != GameState.Playing) return;
        float limit = nest.position.z - stopDistance;
        foreach (Hedge h in hedges) if (h.IsStanding && h.transform.position.z > hive.position.z) limit = Mathf.Min(limit, h.transform.position.z - stopDistance);
        foreach (CampMarker c in camps) if (!c.IsCleared && c.Z > hive.position.z) limit = Mathf.Min(limit, c.Z - stopDistance);
        float next = Mathf.Min(hive.position.z + marchSpeed * Time.deltaTime, limit);
        if (next > hive.position.z) SetHiveZ(next);
    }

    // Move the hive and its hit zone together, and tell everything else how far we have come.
    private void SetHiveZ(float z)
    {
        hive.position = new Vector3(hive.position.x, hive.position.y, z);
        hiveZone.position = new Vector3(hiveZone.position.x, hiveZone.position.y, zoneStartZ + (z - hiveStartZ));
        LaneProgress.HiveZ = z;
        LaneProgress.Offset = z - hiveStartZ;
    }

    // The camera follows the hive (not during the finishing shot, which moves the rig itself).
    private void LateUpdate()
    {
        if (!active && !stages) return;
        GameState s = GameManager.Instance.State;
        if (s == GameState.Won || s == GameState.Lost || FinishCamera.IntroPlaying) return;
        cameraRig.position = new Vector3(cameraRig.position.x, cameraRig.position.y, rigStartZ + LaneProgress.Offset);
    }
}
