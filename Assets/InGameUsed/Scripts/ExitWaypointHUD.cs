using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Shows a screen-space "EXIT" waypoint marker pointing toward the train station exit
/// whenever DayManager.IsExitOpen is true (quota met or escape phase).
/// </summary>
public class ExitWaypointHUD : MonoBehaviour
{
    [Header("Targets (auto-found if empty)")]
    public DayManager dayManager;
    public Transform exitTarget;
    public Camera targetCamera;

    [Header("Layout")]
    public float markerHeightOffset = 3f;
    public float edgePadding = 60f;

    [Header("Visuals")]
    public TMP_FontAsset fontAsset;
    public string exitLabel = "EXIT";
    public Vector2 markerSize = new Vector2(96f, 54f);
    public Color quotaMetColor = new Color(0.18f, 0.85f, 0.35f, 0.95f);
    public Color escapeColor = new Color(0.95f, 0.22f, 0.22f, 0.95f);
    public Color textColor = Color.white;

    private RectTransform containerRect;
    private Canvas parentCanvas;
    private RectTransform markerRect;
    private Image markerBg;
    private TextMeshProUGUI markerText;

    private void Awake()
    {
        containerRect = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        BuildMarker();
    }

    private void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (dayManager == null) dayManager = FindFirstObjectByType<DayManager>();

        if (exitTarget == null && dayManager != null && dayManager.exitMarker != null)
            exitTarget = dayManager.exitMarker.transform;

        if (exitTarget == null)
        {
            var ez = FindFirstObjectByType<ExitZone>(FindObjectsInactive.Include);
            if (ez != null) exitTarget = ez.transform;
        }
    }

    private void BuildMarker()
    {
        var go = new GameObject("ExitMarker", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);

        markerRect = go.GetComponent<RectTransform>();
        markerRect.anchorMin = markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = markerSize;

        markerBg = go.GetComponent<Image>();
        markerBg.raycastTarget = false;

        var txtGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(go.transform, false);
        var trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(4f, 2f);
        trt.offsetMax = new Vector2(-4f, -2f);

        markerText = txtGO.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) markerText.font = fontAsset;
        markerText.fontSize = 18f;
        markerText.fontStyle = FontStyles.Bold;
        markerText.alignment = TextAlignmentOptions.Center;
        markerText.color = textColor;
        markerText.raycastTarget = false;

        go.SetActive(false);
    }

    private void LateUpdate()
    {
        if (markerRect == null) return;
        if (targetCamera == null) targetCamera = Camera.main;

        bool show = dayManager != null
                 && exitTarget != null
                 && targetCamera != null
                 && dayManager.IsExitOpen
                 && !GameData.GamePause
                 && GameData.playerLives > 0;

        if (!show)
        {
            if (markerRect.gameObject.activeSelf)
                markerRect.gameObject.SetActive(false);
            return;
        }

        if (!markerRect.gameObject.activeSelf)
            markerRect.gameObject.SetActive(true);

        Vector3 worldPos = exitTarget.position + Vector3.up * markerHeightOffset;
        float dist = Vector3.Distance(targetCamera.transform.position, worldPos);

        float sw = Screen.width;
        float sh = Screen.height;
        Vector3 sp = targetCamera.WorldToScreenPoint(worldPos);
        bool behind = sp.z < 0f;
        if (behind)
        {
            sp.x = sw - sp.x;
            sp.y = sh - sp.y;
        }

        bool offScreen = behind || sp.x < edgePadding || sp.x > sw - edgePadding || sp.y < edgePadding || sp.y > sh - edgePadding;
        if (offScreen)
        {
            Vector2 center = new Vector2(sw * 0.5f, sh * 0.5f);
            Vector2 dir = new Vector2(sp.x, sp.y) - center;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;

            float halfW = Mathf.Max(1f, sw * 0.5f - edgePadding);
            float halfH = Mathf.Max(1f, sh * 0.5f - edgePadding);
            float scale = Mathf.Max(Mathf.Abs(dir.x) / halfW, Mathf.Abs(dir.y) / halfH);
            Vector2 clamped = center + dir / Mathf.Max(1f, scale);
            sp.x = clamped.x;
            sp.y = clamped.y;
        }

        Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? parentCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(containerRect, new Vector2(sp.x, sp.y), uiCam, out Vector2 localPt))
            markerRect.anchoredPosition = localPt;

        markerBg.color = dayManager.IsEscaping ? escapeColor : quotaMetColor;
        markerText.text = $"{exitLabel}\n{Mathf.RoundToInt(dist)}m";
    }
}
