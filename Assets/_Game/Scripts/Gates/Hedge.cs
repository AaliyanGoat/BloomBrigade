using TMPro;
using UnityEngine;

// March levels: a wall of tall grass across the lane. Every bee that flies into it cuts 1 off its health
// (and is used up). At 0 the grass is cut down with a burst of leaves and the hive can walk on.
public class Hedge : MonoBehaviour, IBeeZone
{
    [SerializeField] private TextMeshPro label;
    [SerializeField] private ScalePunch punch;       // the grass shakes when hit
    [SerializeField] private Collider trigger;
    [SerializeField] private Color leafColor = new Color(0.35f, 0.75f, 0.25f);

    private int maxHealth;
    private int health;

    public bool IsStanding => health > 0;

    // Called by MarchController with the value from the LevelData.
    public void Setup(int startHealth)
    {
        maxHealth = startHealth;
        ResetForNewRun();
    }

    // Bees have no physics: the crowd loop in BeeSpawner calls BeeEnter / BeeExit (see BeeZone).
    public Collider ZoneShape => trigger;
    private void OnEnable() => BeeZones.Register(this);
    private void OnDisable() => BeeZones.Unregister(this);
    public void BeeExit(Bee bee) { }

    public void BeeEnter(Bee bee)
    {
        if (health <= 0 || bee.IsDead) return;
        bee.Despawn();
        health--;
        label.text = health.ToString();
        punch.Punch();
        if (health <= 0) Cut();
    }

    // Down it goes: hide the grass and the number, leaf burst, no more blocking.
    private void Cut()
    {
        trigger.enabled = false;
        punch.gameObject.SetActive(false);
        label.gameObject.SetActive(false);
        FeedbackManager.Instance.HedgeCut(transform.position, leafColor);
    }

    // Restart: the grass grows back.
    public void ResetForNewRun()
    {
        health = maxHealth;
        label.text = health.ToString();
        trigger.enabled = true;
        punch.gameObject.SetActive(true);
        label.gameObject.SetActive(true);
    }
}
