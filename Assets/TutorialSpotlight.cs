using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class TutorialSpotlight : MonoBehaviour, ICanvasRaycastFilter
{
    [Header("Target")]
    public RectTransform targetUI;     // highlight this UI element
    public Transform targetWorld;      // optional: highlight world object (center only)
    public Camera worldCamera;         // camera that renders world object

    [Header("Sizing (UI target)")]
    public Vector2 paddingPixels = new Vector2(20f, 20f); // extra space around target (pixels)

    [Header("Fallback size (when targetWorld is used)")]
    public Vector2 worldHalfSizeUV = new Vector2(0.15f, 0.08f); // normalized half-size (0..1)

    [Header("Visual")]
    [Range(0.001f, 0.2f)] public float softness = 0.02f;

    [Header("Input")]
    public bool blockInputOutsideHole = true;

    Material mat;
    Image img;

    static readonly int HoleCenterId   = Shader.PropertyToID("_HoleCenter");
    static readonly int HoleHalfSizeId = Shader.PropertyToID("_HoleHalfSize");
    static readonly int SoftnessId     = Shader.PropertyToID("_Softness");

    void Awake()
    {
        img = GetComponent<Image>();

        // Ensure we have a unique material instance for this overlay.
        mat = Instantiate(img.material);
        img.material = mat;

        if (worldCamera == null) worldCamera = Camera.main;
    }

    void Update()
    {
        if (mat == null) return;

        Vector2 screenPos;
        Vector2 halfSizeUV;

        if (targetUI != null)
        {
            // UI: compute center + size in screen pixels
            Vector3[] corners = new Vector3[4];
            targetUI.GetWorldCorners(corners);

            Vector3 centerWorld = (corners[0] + corners[2]) * 0.5f;
            screenPos = RectTransformUtility.WorldToScreenPoint(null, centerWorld); // Overlay canvas => camera null

            float widthPx  = Mathf.Abs(corners[2].x - corners[0].x) + paddingPixels.x * 2f;
            float heightPx = Mathf.Abs(corners[2].y - corners[0].y) + paddingPixels.y * 2f;

            halfSizeUV = new Vector2(
                (widthPx * 0.5f) / Screen.width,
                (heightPx * 0.5f) / Screen.height
            );
        }
        else if (targetWorld != null)
        {
            if (worldCamera == null) return;

            screenPos = worldCamera.WorldToScreenPoint(targetWorld.position);
            halfSizeUV = worldHalfSizeUV;
        }
        else
        {
            return;
        }

        Vector2 uv = new Vector2(screenPos.x / Screen.width, screenPos.y / Screen.height);

        mat.SetVector(HoleCenterId, new Vector4(uv.x, uv.y, 0, 0));
        mat.SetVector(HoleHalfSizeId, new Vector4(halfSizeUV.x, halfSizeUV.y, 0, 0));
        mat.SetFloat(SoftnessId, softness);
    }

    // Return true = this Image blocks the raycast at this location
    // Return false = raycast passes through to UI behind
    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (!blockInputOutsideHole)
            return true; // overlay blocks everywhere (normal Image behavior)

        if (mat == null)
            return true; // safest: block everything

        // Pointer -> normalized UV
        Vector2 uv = new Vector2(sp.x / Screen.width, sp.y / Screen.height);

        Vector4 c4 = mat.GetVector(HoleCenterId);
        Vector4 s4 = mat.GetVector(HoleHalfSizeId);

        Vector2 center = new Vector2(c4.x, c4.y);
        Vector2 halfSize = new Vector2(s4.x, s4.y);

        // Match shader aspect correction
        float aspect = (float)Screen.width / Screen.height;

        Vector2 d = uv - center;
        d.x *= aspect;
        halfSize.x *= aspect;

        bool inside =
            Mathf.Abs(d.x) <= halfSize.x &&
            Mathf.Abs(d.y) <= halfSize.y;

        // inside hole => don't block; outside => block
        return !inside;
    }
}