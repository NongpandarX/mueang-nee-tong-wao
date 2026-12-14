using UnityEngine;

/// <summary>
/// Animates living interior details (ceiling fan, lantern breathing glow)
/// and smoothly switches between Warm Afternoon (Scene 1) and Evening Dinner (Scene 6).
/// </summary>
public sealed class HouseAmbientLife : MonoBehaviour
{
    [Header("Animated Props")]
    public Transform ceilingFanTransform;
    public float fanRpm = 62f;

    [Header("Lighting Moods (Scene 1 Afternoon <-> Scene 6 Evening Dinner)")]
    public Light sunLight;
    public Light[] warmInteriorLights;
    public float[] afternoonIntensities;
    public float[] eveningIntensities;
    public GameObject[] afternoonOnlyObjects;
    public GameObject[] eveningOnlyObjects;
    public Renderer[] lanternGlowRenderers;

    public bool IsEvening { get; private set; }
    private float transitionT;
    private float targetT;
    private MaterialPropertyBlock glowBlock;

    private void Awake()
    {
        glowBlock = new MaterialPropertyBlock();
        ApplyMoodImmediate(false);
    }

    public void ToggleEveningMode()
    {
        IsEvening = !IsEvening;
        targetT = IsEvening ? 1f : 0f;
        UpdateToggleObjects();
    }

    public void ApplyMoodImmediate(bool evening)
    {
        IsEvening = evening;
        transitionT = evening ? 1f : 0f;
        targetT = transitionT;
        UpdateToggleObjects();
        ApplyLighting(transitionT, 0f);
    }

    private void UpdateToggleObjects()
    {
        if (afternoonOnlyObjects != null)
            foreach (var go in afternoonOnlyObjects)
                if (go != null) go.SetActive(!IsEvening);

        if (eveningOnlyObjects != null)
            foreach (var go in eveningOnlyObjects)
                if (go != null) go.SetActive(IsEvening);
    }

    private void Update()
    {
        if (ceilingFanTransform != null)
            ceilingFanTransform.Rotate(0f, fanRpm * 6f * Time.deltaTime, 0f, Space.Self);

        transitionT = Mathf.MoveTowards(transitionT, targetT, Time.deltaTime * 2.2f);
        ApplyLighting(transitionT, Time.time);
    }

    private void ApplyLighting(float t, float time)
    {
        if (sunLight != null)
        {
            sunLight.color = Color.Lerp(new Color(1.0f, 0.94f, 0.82f), new Color(0.24f, 0.34f, 0.62f), t);
            sunLight.intensity = Mathf.Lerp(1.85f, 0.12f, t);
            sunLight.transform.rotation = Quaternion.Slerp(
                Quaternion.Euler(34f, -38f, 0f),
                Quaternion.Euler(14f, -62f, 0f), t);
        }

        // Bright warm sunlit bounce in Afternoon <-> Rich twilight dusk + golden lantern pools in Evening
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.76f, 0.84f, 0.92f), new Color(0.08f, 0.11f, 0.22f), t);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.88f, 0.80f, 0.68f), new Color(0.22f, 0.15f, 0.11f), t);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.54f, 0.44f, 0.34f), new Color(0.11f, 0.08f, 0.05f), t);
        RenderSettings.fogColor = Color.Lerp(new Color(0.80f, 0.88f, 0.88f), new Color(0.07f, 0.10f, 0.20f), t);

        if (warmInteriorLights != null)
        {
            for (int i = 0; i < warmInteriorLights.Length; i++)
            {
                var l = warmInteriorLights[i];
                if (l == null) continue;
                float a = (afternoonIntensities != null && i < afternoonIntensities.Length) ? afternoonIntensities[i] : 1.6f;
                float e = (eveningIntensities != null && i < eveningIntensities.Length) ? eveningIntensities[i] : 4.2f;
                float flicker = 1f + Mathf.Sin(time * 3.1f + i * 1.7f) * 0.03f * Mathf.Lerp(0.10f, 1f, t);
                l.intensity = Mathf.Lerp(a, e, t) * flicker;
            }
        }

        if (lanternGlowRenderers != null && glowBlock != null)
        {
            Color em = Color.Lerp(new Color(1.0f, 0.84f, 0.50f) * 1.1f, new Color(1.0f, 0.70f, 0.24f) * 3.2f, t);
            glowBlock.SetColor("_EmissionColor", em);
            foreach (var r in lanternGlowRenderers)
                if (r != null) r.SetPropertyBlock(glowBlock);
        }
    }
}
