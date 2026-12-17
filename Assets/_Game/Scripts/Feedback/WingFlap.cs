using UnityEngine;

// Flaps two wing transforms back and forth. Cheaper than an Animator on hundreds of bees.
public class WingFlap : MonoBehaviour
{
    [SerializeField] private Transform leftWing;
    [SerializeField] private Transform rightWing;
    [SerializeField] private float flapSpeed = 30f;     // radians per second
    [SerializeField] private float flapAngle = 35f;     // degrees each side
    [SerializeField] private Vector3 flapAxis = Vector3.right;

    private Quaternion leftRest;
    private Quaternion rightRest;
    private float phase;

    // Remember the resting rotation and start each bee at a random point so they do not flap in sync.
    private void Awake()
    {
        leftRest = leftWing.localRotation;
        rightRest = rightWing.localRotation;
        phase = Random.value * Mathf.PI * 2f;
    }

    // For BeeImpostors (pictures of the bee in two wing positions).
    public Transform LeftWing => leftWing;
    public Transform RightWing => rightWing;
    public Vector3 FlapAxis => flapAxis;
    public float FlapAngle => flapAngle;
    public float FlapSpeed => flapSpeed;
    public float Phase => phase;

    // Bees switch this component off and call Tick from the crowd loop (one loop instead of 500 Updates).
    private void Update() => Tick();

    // Rotate both wings by a sine wave, mirrored.
    public void Tick()
    {
        float angle = Mathf.Sin(Time.time * flapSpeed + phase) * flapAngle;
        leftWing.localRotation = leftRest * Quaternion.AngleAxis(angle, flapAxis);
        rightWing.localRotation = rightRest * Quaternion.AngleAxis(-angle, flapAxis);
    }
}
