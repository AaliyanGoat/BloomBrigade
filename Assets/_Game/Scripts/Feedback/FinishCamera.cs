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
    [Header("Level intro: the camera swoops from the nest down to the hive")]
    [SerializeField] private Vector3 introOffset = new Vector3(0f, 9f, -7f); // start spot, relative to the nest
    [SerializeField] private float introHold = 0.5f;                      // look at the nest first
    [SerializeField] private float introTime = 1.6f;                      // then glide home

    public static bool IntroPlaying { get; private set; }   // MarchController waits while this is true

    private Vector3 homePosition;
    private Quaternion homeRotation;

    // Remember the normal camera spot and listen to the game state.
    private void Start()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        GameManager.Instance.OnStateChanged += HandleState;
        StartCoroutine(Intro());   // once per level load (a Restart does not replay it)
    }

    // Show the whole lane: start above the nest, hold a moment, then glide down to the normal view.
    // A tap starts the level at once (GameManager goes to Playing and HandleState snaps the camera home).
    private IEnumerator Intro()
    {
        IntroPlaying = true;
        yield return null;   // let the level and the March lane finish building first
        Vector3 start = nest.position + introOffset;
        Quaternion startRot = Quaternion.LookRotation(nest.position + Vector3.back * 6f - start);
        transform.SetPositionAndRotation(start, startRot);
        for (float t = 0f; t < introHold; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < introTime; t += Time.unscaledDeltaTime)
        {
            float e = Mathf.SmoothStep(0f, 1f, t / introTime);
            transform.SetPositionAndRotation(Vector3.Lerp(start, homePosition, e), Quaternion.Slerp(startRot, homeRotation, e));
            yield return null;
        }
        transform.SetPositionAndRotation(homePosition, homeRotation);
        IntroPlaying = false;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleState;
    }

    // Won / Lost: play the shot. Ready (a restart): snap straight back.
    private void HandleState(GameState state)
    {
        if (state == GameState.Ready && IntroPlaying) return;   // the level just loaded: let the intro play
        StopAllCoroutines();
        if (IntroPlaying) { IntroPlaying = false; transform.SetPositionAndRotation(homePosition, homeRotation); }   // tapped during the intro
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
