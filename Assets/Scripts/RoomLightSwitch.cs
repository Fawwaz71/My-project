using UnityEngine;

public class RoomLightSwitch : MonoBehaviour
{
    [SerializeField] private CeilingLightArray ceilingLightArray;
    [SerializeField] private Renderer indicator;
    [SerializeField] private Color onColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color offColor = new Color(0.25f, 0.25f, 0.25f);

    private bool isOn;
    private Material indicatorMaterial;

    public bool IsOn
    {
        get { return isOn; }
    }

    private void Awake()
    {
        if (ceilingLightArray == null || ceilingLightArray.Lights == null)
        {
            Debug.LogError("RoomLightSwitch requires an initialized CeilingLightArray.", this);
            enabled = false;
            return;
        }

        Light[] roomLights = ceilingLightArray.Lights;
        if (roomLights == null || roomLights.Length == 0)
        {
            Debug.LogError("CeilingLightArray did not create any room lights.", this);
            enabled = false;
            return;
        }

        isOn = true;
        foreach (Light roomLight in roomLights)
        {
            if (roomLight == null)
            {
                Debug.LogError("RoomLightSwitch has an unassigned light reference.", this);
                enabled = false;
                return;
            }

            isOn &= roomLight.enabled;
        }

        if (indicator != null)
        {
            indicatorMaterial = indicator.material;
            UpdateIndicator();
        }

        ceilingLightArray.SetEmittersEnabled(isOn);
        ceilingLightArray.SetCeilingBounceLightsEnabled(isOn);
    }

    private void OnDestroy()
    {
        if (indicatorMaterial != null)
        {
            Destroy(indicatorMaterial);
        }
    }

    public void Toggle()
    {
        if (!enabled)
        {
            return;
        }

        Light[] roomLights = ceilingLightArray.Lights;
        isOn = !isOn;
        foreach (Light roomLight in roomLights)
        {
            roomLight.enabled = isOn;
        }

        ceilingLightArray.SetCeilingBounceLightsEnabled(isOn);
        ceilingLightArray.SetEmittersEnabled(isOn);
        UpdateIndicator();
    }

    private void UpdateIndicator()
    {
        if (indicatorMaterial != null)
        {
            indicatorMaterial.color = isOn ? onColor : offColor;
        }
    }
}
