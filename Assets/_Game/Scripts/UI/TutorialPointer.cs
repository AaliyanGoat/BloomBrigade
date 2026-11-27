using UnityEngine;

// First-time help on Level 1: a bouncing arrow above the x2 flower that says "shoot here".
// Shown only until Level 1 has been won once, and hidden after showTime seconds of play.
public class TutorialPointer : MonoBehaviour
{
    [SerializeField] private Transform arrow;
    [SerializeField] private float height = 3f;          // above the flower
    [SerializeField] private float bounce = 0.4f;
    [SerializeField] private float bounceSpeed = 4f;
    [SerializeField] private float showTime = 10f;

    private FlowerGate target;
    private bool firstTime;

    // Only on Level 1, and only until it has been won once.
    private void Start()
    {
        firstTime = GameManager.Instance.LevelIndex == 0 && SaveSystem.GetStars(0) == 0;
        arrow.gameObject.SetActive(false);
    }

    // Bob above the flower while Ready and for the first seconds of play.
    private void Update()
    {
        if (!firstTime) return;
        if (target == null) target = FindAnyObjectByType<FlowerGate>();   // the level builds its flowers in Start
        if (target == null) return;
        GameManager game = GameManager.Instance;
        bool show = game.State == GameState.Ready || (game.State == GameState.Playing && game.ElapsedTime < showTime);
        arrow.gameObject.SetActive(show);
        if (!show) return;
        float y = height + Mathf.Abs(Mathf.Sin(Time.time * bounceSpeed)) * bounce;
        arrow.position = target.transform.position + Vector3.up * y;
    }
}
