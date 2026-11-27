using UnityEngine;

// The cannon kicks back a little on every shot and springs forward again.
public class CannonRecoil : MonoBehaviour
{
    [SerializeField] private float kickDistance = 0.18f;   // units backwards per shot
    [SerializeField] private float returnSpeed = 14f;

    private Vector3 home;
    private float offset;

    private void Awake() { home = transform.localPosition; }

    public void Kick() => offset = kickDistance;

    private void Update()
    {
        offset = Mathf.Lerp(offset, 0f, returnSpeed * Time.deltaTime);
        transform.localPosition = home + Vector3.back * offset;
    }
}
