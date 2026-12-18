using Unity.Cinemachine;
using UnityEngine;

// Feedback: camera shake with Cinemachine Impulse (course topic: camera).
// Shake() fires an impulse from the CinemachineImpulseSource on this camera; the
// CinemachineExternalImpulseListener on the same camera moves it with the signal and
// puts it back afterwards, so the fixed camera always returns to exactly where it was.
[RequireComponent(typeof(CinemachineImpulseSource))]
[RequireComponent(typeof(CinemachineExternalImpulseListener))]
public class CameraShake : MonoBehaviour
{
    [SerializeField] private float defaultDuration = 0.4f;
    [SerializeField] private float defaultMagnitude = 0.3f;
    [SerializeField] private CinemachineImpulseDefinition.ImpulseShapes shape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
    [SerializeField] private float strengthScale = 1f;   // impulse force per unit of the old shake strength

    private CinemachineImpulseSource source;

    // Set the impulse up once: same strength everywhere (Uniform), the chosen shape.
    private void Awake()
    {
        source = GetComponent<CinemachineImpulseSource>();
        source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        source.ImpulseDefinition.ImpulseShape = shape;
    }

    // Shake with the Inspector values.
    public void Shake()
    {
        Shake(defaultDuration, defaultMagnitude);
    }

    // Shake for "seconds" with a strength of about "strength" units, in a random direction.
    public void Shake(float seconds, float strength)
    {
        if (source == null) return;
        source.ImpulseDefinition.ImpulseDuration = seconds;
        source.GenerateImpulseWithVelocity(Random.onUnitSphere * (strength * strengthScale));
    }
}
