using UnityEngine;
using TMPro;

/// <summary>
/// Spawns a world-space glowing sky beam and floating "$" icon above an ATM
/// whenever it is ready to rob, and hides them while on cooldown.
/// </summary>
[RequireComponent(typeof(AtmSystem))]
public class AtmBeacon : MonoBehaviour
{
    [Header("Beam")]
    public bool showBeam = true;
    public float beamRadius = 0.35f;
    public float beamHeight = 28f;
    public Color beamColor = new Color(0.15f, 1f, 0.35f, 0.28f);

    [Header("Floating $ Icon")]
    public bool showDollarIcon = true;
    public float iconHeight = 5.5f;
    public float bobAmplitude = 0.45f;
    public float bobSpeed = 2f;
    public float spinSpeed = 60f;
    public float iconFontSize = 24f;
    public Color iconColor = new Color(0.25f, 1f, 0.45f, 1f);

    private AtmSystem atm;
    private GameObject beaconRoot;
    private Transform iconTransform;
    private bool lastVisible = true;

    private void Awake()
    {
        atm = GetComponent<AtmSystem>();
        BuildVisuals();
    }

    private void OnDestroy()
    {
        if (beaconRoot != null)
            Destroy(beaconRoot);
    }

    private void Update()
    {
        if (beaconRoot == null || atm == null) return;

        bool shouldShow = atm.IsReady && GameData.playerLives > 0;
        if (shouldShow != lastVisible)
        {
            lastVisible = shouldShow;
            beaconRoot.SetActive(shouldShow);
        }

        if (!shouldShow || iconTransform == null) return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        iconTransform.position = transform.position + Vector3.up * (iconHeight + bob);
        iconTransform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void BuildVisuals()
    {
        // Keep unparented in world space so ATM's 237x scale and -90deg rotation don't distort the beacon.
        beaconRoot = new GameObject($"{name}_Beacon");
        beaconRoot.transform.position = transform.position;
        beaconRoot.transform.rotation = Quaternion.identity;

        if (showBeam)
        {
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "SkyBeam";
            Destroy(cyl.GetComponent<Collider>());
            cyl.transform.SetParent(beaconRoot.transform, false);
            cyl.transform.localPosition = Vector3.up * (beamHeight * 0.5f);
            cyl.transform.localScale = new Vector3(beamRadius * 2f, beamHeight * 0.5f, beamRadius * 2f);

            var mr = cyl.GetComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (mr != null && shader != null)
            {
                var mat = new Material(shader);
                mat.color = beamColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", beamColor);
                if (mat.HasProperty("_Surface"))
                {
                    mat.SetFloat("_Surface", 1f); // Transparent
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3000;
                }
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        if (showDollarIcon)
        {
            GameObject iconGO = new GameObject("DollarIcon", typeof(TextMeshPro));
            iconGO.transform.SetParent(beaconRoot.transform, false);
            iconTransform = iconGO.transform;
            iconTransform.position = transform.position + Vector3.up * iconHeight;

            var tmp = iconGO.GetComponent<TextMeshPro>();
            tmp.text = "$";
            tmp.fontSize = iconFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = iconColor;
        }
    }
}
