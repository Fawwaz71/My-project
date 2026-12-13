using System;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private Light sun;
    [SerializeField, Min(1f)] private float cycleDuration = 300f;
    [SerializeField, Range(0f, 1f)] private float startingTime = 0.3f;
    [SerializeField, Min(0f)] private float dayLightIntensity = 0.2f;
    [SerializeField, Min(0f)] private float nightLightIntensity = 0.03f;
    [SerializeField, Min(0f)] private float dayAmbientIntensity = 0.1f;
    [SerializeField, Min(0f)] private float nightAmbientIntensity = 0.03f;

    private float timeOfDay;
    private bool isPaused;
    private bool synchronizeToLocalTime;

    public float TimeOfDay
    {
        get { return timeOfDay; }
    }

    public bool IsPaused
    {
        get { return isPaused; }
    }

    public bool IsSynchronizedToLocalTime
    {
        get { return synchronizeToLocalTime; }
    }

    public bool SunShadowsEnabled
    {
        get { return sun != null && sun.shadows != LightShadows.None; }
    }

    private void Awake()
    {
        if (sun == null)
        {
            sun = GetComponent<Light>();
        }

        if (sun == null)
        {
            Debug.LogError("DayNightCycle requires a directional Light.", this);
            enabled = false;
            return;
        }

        if (sun.type != LightType.Directional)
        {
            Debug.LogError("DayNightCycle can only control a directional Light.", this);
            enabled = false;
            return;
        }

        timeOfDay = startingTime;
        UpdateLighting();
    }

    private void Update()
    {
        if (synchronizeToLocalTime)
        {
            timeOfDay = GetLocalTimeOfDay();
        }
        else if (!isPaused)
        {
            timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / cycleDuration, 1f);
        }

        UpdateLighting();
    }

    public void SetTimeOfDay(float normalizedTime)
    {
        timeOfDay = Mathf.Repeat(normalizedTime, 1f);
        UpdateLighting();
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
    }

    public void SetSynchronizedToLocalTime(bool synchronize)
    {
        synchronizeToLocalTime = synchronize;
        if (synchronizeToLocalTime)
        {
            timeOfDay = GetLocalTimeOfDay();
            UpdateLighting();
        }
    }

    public void SetSunShadowsEnabled(bool shadowsEnabled)
    {
        if (sun != null)
        {
            sun.shadows = shadowsEnabled ? LightShadows.Soft : LightShadows.None;
        }
    }

    private static float GetLocalTimeOfDay()
    {
        return (float)(DateTime.Now.TimeOfDay.TotalSeconds / TimeSpan.FromDays(1).TotalSeconds);
    }

    private void UpdateLighting()
    {
        float sunAngle = timeOfDay * 360f - 90f;
        float daylight = Mathf.SmoothStep(-0.15f, 0.2f, Mathf.Sin(sunAngle * Mathf.Deg2Rad));

        sun.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);
        sun.intensity = Mathf.Lerp(nightLightIntensity, dayLightIntensity, daylight);
        sun.color = Color.Lerp(new Color(1f, 0.58f, 0.32f), Color.white, daylight);
        RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbientIntensity, dayAmbientIntensity, daylight);
    }
}
