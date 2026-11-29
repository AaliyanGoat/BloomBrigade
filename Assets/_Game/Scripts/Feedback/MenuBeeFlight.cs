using UnityEngine;

// Menu backdrop: a bee flies lazy loops around where it was placed instead of hanging still.
// The path is a Lissajous curve (different sine speeds on each axis), so it never looks repeated.
// The bee turns toward where it flies, but stays partly facing the camera so its face is visible.
public class MenuBeeFlight : MonoBehaviour
{
    [SerializeField] private Vector3 range = new Vector3(1.2f, 0.5f, 0.7f);   // how far from home on each axis
    [SerializeField] private Vector3 speed = new Vector3(0.45f, 0.9f, 0.6f);  // radians per second per axis
    [SerializeField] private float faceCamera = 0.55f;                         // 0 = face the path, 1 = face the camera

    private Vector3 home, last;
    private Quaternion homeRotation;
    private float phase;
    private Transform cam;

    private void Awake()
    {
        home = transform.position;
        homeRotation = transform.rotation;
        phase = Random.value * 10f;
        last = home;
        cam = Camera.main != null ? Camera.main.transform : null;
    }

    private void Update()
    {
        float t = Time.time + phase;
        Vector3 p = home + new Vector3(Mathf.Sin(t * speed.x) * range.x, Mathf.Sin(t * speed.y) * range.y, Mathf.Cos(t * speed.z) * range.z);
        Vector3 move = p - last;
        transform.position = p;
        last = p;
        if (move.sqrMagnitude < 1e-8f) return;

        Quaternion along = Quaternion.LookRotation(new Vector3(move.x, 0f, move.z).normalized + Vector3.up * 0.0001f);
        Quaternion toCam = cam != null ? Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.position - p, Vector3.up)) : homeRotation;
        Quaternion want = Quaternion.Slerp(along, toCam, faceCamera);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, 3f * Time.deltaTime);
    }
}
