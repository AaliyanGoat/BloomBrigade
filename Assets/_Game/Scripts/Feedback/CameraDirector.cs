using UnityEngine;

// Makes the fixed camera feel alive: it turns a little toward the side the hive is on, and big
// moments (Queen launch, big wave, angry nest) give a short field-of-view "kick" that eases back.
// It only changes the camera's local rotation and FOV, so CameraShake (local position) and the
// rig moves (FinishCamera, March) still work on top of it.
[RequireComponent(typeof(Camera))]
public class CameraDirector : MonoBehaviour
{
    public static CameraDirector Instance { get; private set; }

    [SerializeField] private Transform hive;           // the hive cannon
    [SerializeField] private float yawPerUnit = 0.7f;  // degrees of turn per unit the hive is off-centre
    [SerializeField] private float rollPerUnit = 0.4f;
    [SerializeField] private float leanSmoothing = 4f;
    [SerializeField] private float kickRecover = 6f;   // how fast the FOV returns

    private Camera cam;
    private Quaternion restRotation;
    private float baseFov, kick, yaw, roll;

    private void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        restRotation = transform.localRotation;
        baseFov = cam.fieldOfView;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    // Positive = zoom out (wider view), negative = zoom in. In degrees of field of view.
    public void Kick(float degrees) => kick += degrees;

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        float x = hive != null ? hive.position.x : 0f;
        yaw = Mathf.Lerp(yaw, x * yawPerUnit, leanSmoothing * dt);
        roll = Mathf.Lerp(roll, -x * rollPerUnit, leanSmoothing * dt);
        transform.localRotation = restRotation * Quaternion.Euler(0f, yaw, roll);

        kick = Mathf.Lerp(kick, 0f, kickRecover * dt);
        cam.fieldOfView = baseFov + kick;
    }
}
