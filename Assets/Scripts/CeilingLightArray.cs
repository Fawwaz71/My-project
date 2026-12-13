using System;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-100)]
public class CeilingLightArray : MonoBehaviour
{
    [SerializeField] private Vector3[] fixturePositions =
    {
        new Vector3(-6.037145f, 3.184807f, -8.136581f),
        new Vector3(-4.236933f, 3.184807f, -8.136581f),
        new Vector3(-2.436711f, 3.184807f, -8.136581f),
        new Vector3(-0.636499f, 3.184807f, -8.136581f),
        new Vector3(-6.037145f, 3.184807f, -5.724657f),
        new Vector3(-4.236933f, 3.184807f, -5.724657f),
        new Vector3(-2.436711f, 3.184807f, -5.724657f),
        new Vector3(-0.636499f, 3.184807f, -5.724657f),
        new Vector3(-6.037145f, 3.184807f, -3.312732f),
        new Vector3(-4.236933f, 3.184807f, -3.312732f),
        new Vector3(-2.436711f, 3.184807f, -3.312732f),
        new Vector3(-0.636499f, 3.184807f, -3.312732f),
        new Vector3(-6.037145f, 3.184807f, -0.900807f),
        new Vector3(-4.236933f, 3.184807f, -0.900807f),
        new Vector3(-2.436711f, 3.184807f, -0.900807f),
        new Vector3(-0.636499f, 3.184807f, -0.900807f)
    };

    [SerializeField, Min(1f)] private float luminousFlux = 3f;
    [SerializeField, Min(0.1f)] private float range = 4.5f;
    [SerializeField, Range(30f, 179f)] private float spotAngle = 179f;
    [SerializeField, Range(20f, 178f)] private float innerSpotAngle = 169f;
    [SerializeField, Min(0f)] private float ceilingBounceFlux = 1.5f;
    [SerializeField, Min(0.1f)] private float ceilingBounceRange = 4f;
    [SerializeField, Min(0f)] private float projectorWallRowFlux = 1f;
    [SerializeField, Min(0f)] private float projectorWallRowBounceFlux = 0.5f;

    private const int FixturesPerRow = 4;
    private const float SourceHeightOffset = 0.05f;
    private const float EmitterSurfaceOffset = 0.012326f;
    private static readonly int GltfEmissionColorId = Shader.PropertyToID("emissiveFactor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Material[] fixtureMaterialInstances;
    private Material lampEmissiveMaterial;
    private Light[] ceilingBounceLights;
    private int lampEmissionPropertyId;
    private Color lampEmissionColor;

    public Light[] Lights { get; private set; }

    private void Awake()
    {
        if (fixturePositions == null || fixturePositions.Length != 16)
        {
            Debug.LogError("CeilingLightArray requires exactly 16 fixture positions.", this);
            enabled = false;
            return;
        }

        Lights = new Light[fixturePositions.Length];
        ceilingBounceLights = new Light[fixturePositions.Length];
        for (int i = 0; i < fixturePositions.Length; i++)
        {
            bool isProjectorWallRow = i < FixturesPerRow;
            GameObject lightObject = new GameObject($"Ceiling Downlight {i + 1:00}");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = fixturePositions[i] + Vector3.up * SourceHeightOffset;
            lightObject.transform.rotation = Quaternion.LookRotation(Vector3.down);
            Light ceilingLight = lightObject.AddComponent<Light>();
            ceilingLight.type = LightType.Spot;
            ceilingLight.lightUnit = LightUnit.Lumen;
            ceilingLight.intensity = isProjectorWallRow ? projectorWallRowFlux : luminousFlux;
            ceilingLight.range = range;
            ceilingLight.spotAngle = spotAngle;
            ceilingLight.innerSpotAngle = Mathf.Min(innerSpotAngle, spotAngle);
            ceilingLight.useColorTemperature = false;
            ceilingLight.color = Color.white;
            ceilingLight.shadows = LightShadows.None;

            Lights[i] = ceilingLight;

            GameObject bounceObject = new GameObject($"Ceiling Bounce {i + 1:00}");
            bounceObject.transform.SetParent(transform, false);
            bounceObject.transform.position = fixturePositions[i] + Vector3.down * EmitterSurfaceOffset;

            Light bounceLight = bounceObject.AddComponent<Light>();
            bounceLight.type = LightType.Point;
            bounceLight.lightUnit = LightUnit.Lumen;
            bounceLight.intensity = isProjectorWallRow ? projectorWallRowBounceFlux : ceilingBounceFlux;
            bounceLight.range = ceilingBounceRange;
            bounceLight.useColorTemperature = false;
            bounceLight.color = Color.white;
            bounceLight.shadows = LightShadows.None;

            ceilingBounceLights[i] = bounceLight;
        }

        DisableCeilingShadowReception();
        CacheFixtureEmission();
    }

    private void OnDestroy()
    {
        if (fixtureMaterialInstances == null)
        {
            return;
        }

        foreach (Material material in fixtureMaterialInstances)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }
    }

    public void SetEmittersEnabled(bool isEnabled)
    {
        if (lampEmissiveMaterial != null)
        {
            lampEmissiveMaterial.SetColor(lampEmissionPropertyId, isEnabled ? lampEmissionColor : Color.black);
        }
    }

    public void SetCeilingBounceLightsEnabled(bool isEnabled)
    {
        if (ceilingBounceLights == null)
        {
            return;
        }

        foreach (Light bounceLight in ceilingBounceLights)
        {
            if (bounceLight != null)
            {
                bounceLight.enabled = isEnabled;
            }
        }
    }

    private void DisableCeilingShadowReception()
    {
        GameObject modelRoot = GameObject.Find("baked");
        if (modelRoot == null)
        {
            Debug.LogWarning("Could not find the imported baked model to disable ceiling shadows.", this);
            return;
        }

        Transform ceiling = modelRoot.transform.Find("Plane.003");
        if (ceiling == null)
        {
            Debug.LogWarning("Could not find the Plane.003 ceiling mesh in the imported model.", this);
            return;
        }

        Renderer ceilingRenderer = ceiling.GetComponent<Renderer>();
        if (ceilingRenderer == null)
        {
            Debug.LogWarning("The Plane.003 ceiling mesh has no Renderer.", this);
            return;
        }

        ceilingRenderer.receiveShadows = false;
    }

    private void CacheFixtureEmission()
    {
        GameObject modelRoot = GameObject.Find("baked");
        if (modelRoot == null)
        {
            Debug.LogWarning("Could not find the imported baked model to control lamp emission.", this);
            return;
        }

        Transform fixture = modelRoot.transform.Find("Cylinder.001");
        if (fixture == null)
        {
            Debug.LogWarning("Could not find the Cylinder.001 lamp mesh in the imported model.", this);
            return;
        }

        Renderer fixtureRenderer = fixture.GetComponent<Renderer>();
        if (fixtureRenderer == null)
        {
            Debug.LogWarning("The Cylinder.001 lamp mesh has no Renderer.", this);
            return;
        }

        fixtureMaterialInstances = fixtureRenderer.materials;
        foreach (Material material in fixtureMaterialInstances)
        {
            if (!string.Equals(material.name, "light", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(material.name, "light (Instance)", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (material.HasProperty(GltfEmissionColorId))
            {
                lampEmissionPropertyId = GltfEmissionColorId;
            }
            else if (material.HasProperty(EmissionColorId))
            {
                lampEmissionPropertyId = EmissionColorId;
            }
            else
            {
                Debug.LogWarning("The lamp material does not expose an emission color.", material);
                return;
            }

            lampEmissiveMaterial = material;
            lampEmissionColor = material.GetColor(lampEmissionPropertyId);
            return;
        }

        Debug.LogWarning("Could not find the emissive light material on Cylinder.001.", this);
    }

    private void OnDrawGizmosSelected()
    {
        if (fixturePositions == null)
        {
            return;
        }

        Gizmos.color = new Color(1f, 0.8f, 0.35f);
        foreach (Vector3 fixturePosition in fixturePositions)
        {
            Gizmos.DrawWireSphere(fixturePosition, 0.12f);
        }
    }
}
