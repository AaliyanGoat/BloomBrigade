using System.Collections;
using UnityEngine;

// The finishing shot: when a run ends, time slows down and the camera rig glides in on the base
// that was destroyed (the nest on a win, the hive on a loss), holds, then eases back.
// The camera itself is a child of this rig, so CameraShake can still shake it locally.
public class FinishCamera : MonoBehaviour
{
    [SerializeField] private Transform nest;
    [SerializeField] private Transform hive;
    [SerializeField] private Vector3 offset = new Vector3(0f, 7f, -9f);   // where the camera sits, relative to the target
    [SerializeField] private float moveTime = 0.7f;                       // real seconds to fly in
    [SerializeField] private float holdTime = 1.3f;                       // real seconds to watch
    [SerializeField] private float slowMotion = 0.3f;                     // timeScale while watching

    private Vector3 homePosition;
    private Quaternion homeRotation;

    // Remember the normal camera spot and listen to the game state.
    private void Start()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        GameManager.Instance.OnStateChanged += HandleState;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleState;
    }

    // Won / Lost: play the shot. Ready (a restart): snap straight back.
    private void HandleState(GameState state)
    {
        StopAllCoroutines();
        if (state == GameState.Won) StartCoroutine(Focus(nest.position));
        else if (state == GameState.Lost) StartCoroutine(Focus(hive.position));
        else if (state == GameState.Ready) { transform.SetPositionAndRotation(homePosition, homeRotation); Time.timeScale = 1f; }
    }

    // Slow time, fly in, hold, then fly back to where the camera was (on March levels that is
    // far up the lane, not the start) and restore normal speed. Uses real time throughout.
    private IEnumerator Focus(Vector3 target)
    {
        Time.timeScale = slowMotion;
        Vector3 fromPosition = transform.position;
        Quaternion fromRotation = transform.rotation;
        Vector3 closePosition = target + offset;
        Quaternion closeRotation = Quaternion.LookRotation(target - closePosition);
        yield return Move(fromPosition, fromRotation, closePosition, closeRotation);
        yield return new WaitForSecondsRealtime(holdTime);
        Time.timeScale = 1f;
        yield return Move(closePosition, closeRotation, fromPosition, fromRotation);
    }

    private IEnumerator Move(Vector3 fromPos, Quaternion fromRot, Vector3 toPos, Quaternion toRot)
    {
        for (float t = 0f; t < moveTime; t += Time.unscaledDeltaTime)
        {
            float e = Mathf.SmoothStep(0f, 1f, t / moveTime);
            transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, e), Quaternion.Slerp(fromRot, toRot, e));
            yield return null;
        }
        transform.SetPositionAndRotation(toPos, toRot);
    }

    // Total real time of the shot, so the result panel can wait for it.
    public float Duration => moveTime * 2f + holdTime;
}
