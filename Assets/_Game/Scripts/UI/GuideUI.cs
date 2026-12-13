using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Queen Bee guide: a portrait and a speech bubble at the bottom of the screen.
// - Before every level (Ready) she says that level's hint, so new ideas are explained by a character.
// - The very first time Level 1 is played she tells the story first (tap to go on).
// - After the Wasp Empress falls the first time, she thanks the player over the results (tap to go on).
// During play she speaks through the slim banner instead (BannerUI shows her portrait), and she reacts
// once per run to the first wind gust.
// Story lines must be tapped through; while they are on screen the level cannot start (Blocking).
public class GuideUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI line;
    [SerializeField] private TextMeshProUGUI tapHint;
    [SerializeField] private GameObject dim;            // darkens the screen behind story lines
    [SerializeField] private Button advanceButton;      // the whole panel
    [SerializeField] private RectTransform portrait;    // bobs while she talks
    [SerializeField] private float lettersPerSecond = 55f;

    private static readonly string[] Story =
    {
        "Bzz! Welcome, brave keeper. I am the Queen of Bloom Hive.",
        "The Wasp Empress has sent her swarms to steal our meadow. The flowers are wilting!",
        "Send my bees up the lane, grow the swarm through the flowers, and knock down every wasp nest. Ready?"
    };
    private static readonly string[] Ending =
    {
        "You did it! The Wasp Empress has fallen and her swarms are flying home.",
        "Look - the flowers are opening again, all across the meadow.",
        "Thank you, keeper. Bloom Hive will sing about you for a hundred summers!"
    };

    private struct Line { public string text; public bool mustTap; }

    public static GuideUI Instance { get; private set; }

    // True while a story line is waiting for a tap (and for one frame after), so that tap does not start the level.
    public static bool Blocking => Instance != null && (Instance.waitingForTap || Time.frameCount <= Instance.lastAdvanceFrame + 1);

    private readonly Queue<Line> queue = new Queue<Line>();
    private bool waitingForTap;
    private int lastAdvanceFrame = -10;
    private string fullText = "";
    private float typed;
    private System.Action whenDone;
    private readonly HashSet<string> said = new HashSet<string>();

    // True the first time this key is asked for in a run, so she says each thing only once per run.
    public bool Once(string key) => said.Add(key);

    private void Awake()
    {
        Instance = this;
        advanceButton.onClick.AddListener(Advance);
        Hide();
    }

    private void Start()
    {
        GameManager.Instance.OnStateChanged += HandleState;
        HandleState(GameManager.Instance.State);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleState;
    }

    private void HandleState(GameState state)
    {
        var game = GameManager.Instance;
        if (state == GameState.Ready)
        {
            said.Clear();
            queue.Clear();
            if (game.LevelIndex == 0 && !SaveSystem.Data.storySeen)
            {
                foreach (string s in Story) queue.Enqueue(new Line { text = s, mustTap = true });
                whenDone = () => { SaveSystem.Data.storySeen = true; SaveSystem.Save(); };
            }
            if (!string.IsNullOrEmpty(game.Level.hint)) queue.Enqueue(new Line { text = game.Level.hint, mustTap = false });
            Next();
        }
        else if (state == GameState.Won && game.LevelIndex == GameCatalog.Instance.levels.Count - 1 && !SaveSystem.Data.endingSeen)
        {
            queue.Clear();
            foreach (string s in Ending) queue.Enqueue(new Line { text = s, mustTap = true });
            whenDone = () => { SaveSystem.Data.endingSeen = true; SaveSystem.Save(); };
            Invoke(nameof(Next), 1.4f);   // let the win moment land first
        }
        else Hide();
    }

    // Show the next line, or finish.
    private void Next()
    {
        if (queue.Count == 0)
        {
            Hide();
            whenDone?.Invoke(); whenDone = null;
            return;
        }
        Line l = queue.Dequeue();
        fullText = l.text; typed = 0f; line.text = "";
        waitingForTap = l.mustTap;
        tapHint.gameObject.SetActive(l.mustTap);
        dim.SetActive(l.mustTap);
        panel.SetActive(true);
        advanceButton.interactable = l.mustTap;
        advanceButton.GetComponent<Image>().raycastTarget = l.mustTap;   // the hint line lets taps through to start the level
    }

    // A tap (or Space) finishes the typing first, then moves on.
    private void Advance()
    {
        if (!waitingForTap) return;
        lastAdvanceFrame = Time.frameCount;
        if (typed < fullText.Length) { typed = fullText.Length; line.text = fullText; return; }
        waitingForTap = false;
        // The story is over once its last tap-through line is done (a level hint may still follow).
        if (queue.Count == 0 || !queue.Peek().mustTap) { whenDone?.Invoke(); whenDone = null; }
        if (queue.Count == 0) Hide();
        else Next();
    }

    private void Hide()
    {
        waitingForTap = false;
        panel.SetActive(false);
        dim.SetActive(false);
    }

    private void Update()
    {
        if (panel.activeSelf)
        {
            if (typed < fullText.Length)
            {
                typed = Mathf.Min(fullText.Length, typed + lettersPerSecond * Time.unscaledDeltaTime);
                line.text = fullText.Substring(0, (int)typed);
            }
            portrait.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f));
            if (waitingForTap && KeyboardInput.FirePressedThisFrame && Time.frameCount > lastAdvanceFrame) Advance();
        }

        // During play: a word about the first wind gust of the run.
        var game = GameManager.Instance;
        if (game != null && game.State == GameState.Playing && Mathf.Abs(WindGusts.X) > 0.8f && Once("wind"))
        {
            FeedbackManager.Instance.Banner?.ShowMessage("WIND!", "It blows my bees sideways - aim against the arrows!", false, true);
        }
    }
}
