using UnityEngine;

// Small "alive" motion for a model: bobs up and down and sways side to side with sine waves.
// Used on wasp models (hover bob) and flower heads (sway in the wind). It only moves the local
// position and rotation of this transform, so put it on a child that nothing else moves.
public class IdleBob : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.12f;   // metres up and down
    [SerializeField] private float bobSpeed = 4f;       // radians per second
    [SerializeField] private float swayAngle = 0f;      // degrees side to side (0 = no sway)
    [SerializeField] private float swaySpeed = 1.5f;
    [SerializeField] private Vector3 swayAxis = Vector3.forward;

    private Vector3 restPosition;
    private Quaternion restRotation;
    private float phase;

    // Remember the rest pose and pick a random phase so a crowd does not move in step.
    private void Awake()
    {
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        phase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        float t = Time.time;
        transform.localPosition = restPosition + Vector3.up * (Mathf.Sin(t * bobSpeed + phase) * bobHeight);
        if (swayAngle != 0f)
            transform.localRotation = restRotation * Quaternion.AngleAxis(Mathf.Sin(t * swaySpeed + phase) * swayAngle, swayAxis);
    }
}
