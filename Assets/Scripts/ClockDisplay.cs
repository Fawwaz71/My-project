using TMPro;
using UnityEngine;

// Shows the DayNightCycle hour as HH:MM on a TextMeshPro text in front of the wall clock.
// The model's own digits are painted in its emission texture, so they are turned off at runtime.
[RequireComponent(typeof(TMP_Text))]
public class ClockDisplay : MonoBehaviour
{
    [SerializeField] private DayNightCycle dayNight;
    [SerializeField] private Renderer bakedDigits;

    private TMP_Text label;
    private int shownMinute = -1;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        if (bakedDigits != null)
            HideBakedDigits();
    }

    private void Update()
    {
        if (dayNight == null) return;

        int minuteOfDay = (int)(dayNight.CurrentHour * 60f) % (24 * 60);
        if (minuteOfDay == shownMinute) return;

        shownMinute = minuteOfDay;
        label.text = $"{minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
    }

    private void HideBakedDigits()
    {
        foreach (Material mat in bakedDigits.materials)
        {
            if (mat.HasProperty("emissiveFactor")) mat.SetColor("emissiveFactor", Color.black);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
        }
    }
}
