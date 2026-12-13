using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Light))]
public class DayNightCycle : MonoBehaviour
{
    [SerializeField, Min(1f)] private float secondsPerDay = 120f;
    [SerializeField, Range(0f, 24f)] private float startHour = 12f;
    [SerializeField] private float dayIntensity = 2f;
    [SerializeField] private Color dayAmbient = new Color(0.55f, 0.58f, 0.65f);
    [SerializeField] private Color nightAmbient = new Color(0.04f, 0.05f, 0.10f);

    private Light sun;
    private float hour;
    private float yaw;

    public float CurrentHour => hour;

    private void Start()
    {
        sun = GetComponent<Light>();
        hour = startHour;
        yaw = transform.eulerAngles.y;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        ApplyLighting();
    }

    private void Update()
    {
        hour = Mathf.Repeat(hour + 24f * Time.deltaTime / secondsPerDay, 24f);
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        float angle = hour * 15f - 90f;
        float daylight = Mathf.Clamp01(Mathf.Sin(angle * Mathf.Deg2Rad));

        transform.rotation = Quaternion.Euler(angle, yaw, 0f);
        sun.intensity = dayIntensity * daylight;
        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, daylight);
    }
}