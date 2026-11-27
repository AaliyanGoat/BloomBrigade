using TMPro;
using UnityEngine;

// Small number above a wasp showing how many hits it still needs. Hidden for 1-hit wasps,
// so the player can see at a glance which wasps are tough (Guards, Soldiers, Giants).
public class WaspHealthLabel : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;

    // Face the camera once; the label is a child of the wasp, so it moves with it.
    private void Awake()
    {
        if (Camera.main != null) label.transform.rotation = Camera.main.transform.rotation;
    }

    // Called by Wasp when it launches and every time it is hit.
    public void Show(int health)
    {
        label.gameObject.SetActive(health > 1);
        label.text = health.ToString();
    }
}
