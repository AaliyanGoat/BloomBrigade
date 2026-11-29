using UnityEngine;

// Menu backdrop: the camera slowly drifts and sways a little, like a hand-held shot,
// so the scene behind the buttons never looks frozen.
public class MenuCameraDrift : MonoBehaviour
{
    [SerializeField] private Vector3 drift = new Vector3(0.35f, 0.15f, 0f);   // metres
    [SerializeField] private float swayDegrees = 1.5f;
    [SerializeField] private float speed = 0.25f;

    private Vector3 home;
    private Quaternion homeRotation;

    private void Awake()
    {
        home = transform.position;
        homeRotation = transform.rotation;
    }

    private void Update()
    {
        float t = Time.unscaledTime * speed;
        transform.position = home + new Vector3(Mathf.Sin(t) * drift.x, Mathf.Sin(t * 1.7f) * drift.y, 0f);
        transform.rotation = homeRotation * Quaternion.Euler(Mathf.Sin(t * 1.3f) * swayDegrees * 0.5f, Mathf.Sin(t * 0.9f) * swayDegrees, 0f);
    }
}
