using UnityEngine;

// A giant bounce mushroom: a bee that flies into it is kicked sideways, away from the mushroom's
// centre, so it flies off on a diagonal. Players use mushrooms to send bees into side flowers.
// The mushroom squashes and boings each time.
public class Bumper : MonoBehaviour, IBeeZone
{
    [SerializeField] private float strength = 5f;      // sideways speed given to the bee
    [SerializeField] private Transform model;          // squashed on each bounce
    [SerializeField] private float squash = 0.25f;

    private Vector3 modelScale;
    private float punch;

    private void Awake() { if (model != null) modelScale = model.localScale; }

    // LevelLoader builds mushrooms in code, so it hands over the model here.
    public void SetModel(Transform m) { model = m; if (model != null) modelScale = model.localScale; }

    // Bees have no physics: the crowd loop in BeeSpawner calls BeeEnter / BeeExit (see BeeZone).
    private Collider zoneShape;
    public Collider ZoneShape => zoneShape != null ? zoneShape : (zoneShape = BeeZones.FindShape(gameObject));
    private void OnEnable() => BeeZones.Register(this);
    private void OnDisable() => BeeZones.Unregister(this);
    public void BeeExit(Bee bee) { }

    public void BeeEnter(Bee bee)
    {
        if (bee.IsDead || bee.HasUsed(this)) return;
        bee.MarkUsed(this);   // one bounce per mushroom
        bee.Bounce(bee.transform.position.x - transform.position.x, strength);
        punch = 1f;
        FeedbackManager.Instance.MushroomBounce(transform.position);
    }

    // Squash down and spring back.
    private void Update()
    {
        if (model == null || punch <= 0f) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 4f);
        float s = Mathf.Sin(punch * Mathf.PI) * squash;
        model.localScale = new Vector3(modelScale.x * (1f + s), modelScale.y * (1f - s), modelScale.z * (1f + s));
    }
}
