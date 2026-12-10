using System.Collections.Generic;
using UnityEngine;

// Places the flowers, thorn gates, rocks and honey drop listed in a LevelData asset.
// Runs once when the scene starts, so Instantiate here is fine (not during play).
public class LevelLoader : MonoBehaviour
{
    [SerializeField] private FlowerGate flowerPrefab;
    [SerializeField] private ThornGate thornPrefab;
    [SerializeField] private GameObject rockPrefab;
    [SerializeField] private HoneyDrop honeyDropPrefab;
    [SerializeField] private HoneyStream honeyStreamPrefab;
    [SerializeField] private HollowLog logPrefab;
    [SerializeField] private BeeSpawner beeSpawner;     // flowers ask it for bonus bees
    [SerializeField] private HoneyCounter honeyCounter; // the honey drop pays into it
    [SerializeField] private Material dividerMaterial;  // same wood as the lane walls
    [SerializeField] private GameObject mushroomModel;  // bounce mushroom look (Quaternius mushroom)

    private bool night;   // night levels: every flower carries a soft light

    private readonly List<FlowerGate> flowers = new List<FlowerGate>();
    private readonly List<ThornGate> thorns = new List<ThornGate>();
    private readonly List<SlideMover> movers = new List<SlideMover>();
    private readonly List<HollowLog> logs = new List<HollowLog>();
    private HoneyDrop honeyDrop;

    // Creates every object the level asks for, as children of this object.
    public void Build(LevelData level)
    {
        night = level.night;
        LaneDividers.Set(level.dividers);
        foreach (Vector3 p in level.bumpers) BuildBumper(p);
        foreach (DividerSetup d in level.dividers) BuildDivider(d);

        foreach (FlowerSetup setup in level.flowers) AddFlower(setup, 0f);
        foreach (ThornSetup setup in level.thorns) AddThorn(setup, 0f);
        if (level.twoStages)
        {
            // Stage 2 sits further up the lane; it is visible from the start, like in Mob Control.
            foreach (FlowerSetup setup in level.stage2Flowers) AddFlower(setup, level.stage2Distance);
            foreach (ThornSetup setup in level.stage2Thorns) AddThorn(setup, level.stage2Distance);
        }

        foreach (HoneySetup setup in level.honeyStreams)
            Instantiate(honeyStreamPrefab, setup.center, Quaternion.identity, transform).Setup(setup.size);

        foreach (LogSetup setup in level.logs)
        {
            HollowLog log = Instantiate(logPrefab, setup.entrance, Quaternion.identity, transform);
            log.Setup(setup.exit, setup.swapEvery);
            logs.Add(log);
            AddMover(log.gameObject, setup.slideRange, setup.slideSpeed);
        }

        foreach (Vector3 rockPosition in level.rocks)
            Instantiate(rockPrefab, rockPosition, Quaternion.identity, transform);

        if (level.hasHoneyDrop)
        {
            honeyDrop = Instantiate(honeyDropPrefab, level.honeyDropPosition, Quaternion.identity, transform);
            honeyDrop.Setup(honeyCounter);
        }
    }

    private void AddFlower(FlowerSetup setup, float zOffset)
    {
        Vector3 position = setup.position + Vector3.forward * zOffset;
        FlowerGate flower = Instantiate(flowerPrefab, position, Quaternion.identity, transform);
        if (LaneDividers.PathsAt(position.z) >= 3) flower.transform.localScale = new Vector3(0.8f, 1f, 1f);   // fit a narrow path
        flower.Setup(setup, beeSpawner);
        flowers.Add(flower);
        if (night)
        {
            var glow = new GameObject("NightGlow").AddComponent<Light>();
            glow.transform.SetParent(flower.transform, false);
            glow.transform.localPosition = Vector3.up * 1.2f;
            glow.type = LightType.Point; glow.range = 4.5f; glow.intensity = 3f;
            glow.color = setup.type == GateType.Multiply && setup.value >= 3 ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.5f, 0.8f);
        }
        AddMover(flower.gameObject, setup.slideRange, setup.slideSpeed);
    }

    // A giant bounce mushroom: the model plus a trigger on the Zone layer (bees touch it, nothing else matters).
    private void BuildBumper(Vector3 position)
    {
        var root = new GameObject("Mushroom");
        root.transform.SetParent(transform, false);
        root.transform.position = position;
        root.layer = LayerMask.NameToLayer("Zone");
        var col = root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.8f; col.center = Vector3.up * 0.5f;
        Transform model = null;
        if (mushroomModel != null)
        {
            model = Instantiate(mushroomModel, root.transform).transform;
            model.localPosition = Vector3.zero;
            model.localScale = Vector3.one * 2.4f;
        }
        var bumper = root.AddComponent<Bumper>();
        bumper.SetModel(model);
    }

    private void AddThorn(ThornSetup setup, float zOffset)
    {
        ThornGate thorn = Instantiate(thornPrefab, setup.position + Vector3.forward * zOffset, Quaternion.identity, transform);
        thorns.Add(thorn);
        AddMover(thorn.gameObject, setup.slideRange, setup.slideSpeed);
    }

    // One wooden wall per path border, with a round post at the front end. Bees that fly into
    // the front post are stopped (Obstacle layer), so the player must aim into a path.
    private void BuildDivider(DividerSetup d)
    {
        int obstacle = LayerMask.NameToLayer("Obstacle");
        float length = d.zEnd - d.zStart;
        foreach (float x in LaneDividers.WallsFor(d.paths))
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Divider";
            wall.transform.SetParent(transform, false);
            wall.transform.position = new Vector3(x, 0.4f, d.zStart + length / 2f);
            wall.transform.localScale = new Vector3(0.3f, 0.8f, length);
            wall.layer = obstacle;
            wall.GetComponent<Collider>().isTrigger = true;
            if (dividerMaterial != null) wall.GetComponent<Renderer>().sharedMaterial = dividerMaterial;

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "DividerPost";
            post.transform.SetParent(transform, false);
            post.transform.position = new Vector3(x, 0.55f, d.zStart);
            post.transform.localScale = new Vector3(0.5f, 0.55f, 0.5f);
            post.layer = obstacle;
            Object.Destroy(post.GetComponent<Collider>());
            post.AddComponent<SphereCollider>().isTrigger = true;
            if (dividerMaterial != null) post.GetComponent<Renderer>().sharedMaterial = dividerMaterial;
        }
    }

    // Gives an object a SlideMover if the level says it should slide.
    private void AddMover(GameObject target, float range, float speed)
    {
        if (range <= 0f) return;
        SlideMover mover = target.AddComponent<SlideMover>();
        mover.Setup(range, speed);
        movers.Add(mover);
    }

    // Reopens every flower, resets thorns and sliding objects, and puts the honey drop back.
    public void ResetForNewRun()
    {
        foreach (FlowerGate flower in flowers) flower.ResetForNewRun();
        foreach (ThornGate thorn in thorns) thorn.ResetForNewRun();
        foreach (SlideMover mover in movers) mover.ResetForNewRun();
        foreach (HollowLog log in logs) log.ResetForNewRun();
        if (honeyDrop != null) honeyDrop.ResetForNewRun();
    }
}
