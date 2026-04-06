using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class TutorialRaycastBlocker : MonoBehaviour, ICanvasRaycastFilter
{
    [Tooltip("Use the same material instance used by the spotlight overlay Image.")]
    public Material spotlightMaterial;

    // Cache properties for speed
    static readonly int HoleCenterId   = Shader.PropertyToID("_HoleCenter");
    static readonly int HoleHalfSizeId = Shader.PropertyToID("_HoleHalfSize");

    void Awake()
    {
        // If not assigned, try grabbing from the Image (must be the instantiated material)
        if (spotlightMaterial == null)
        {
            var img = GetComponent<Image>();
            spotlightMaterial = img.material;
        }
    }

    // Return true = this Graphic is a raycast target (blocks input)
    // Return false = let raycasts pass through to UI behind it
    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        if (spotlightMaterial == null)
            return true; // safest: block everything

        // Pointer position -> normalized screen UV (0..1)
        Vector2 uv = new Vector2(sp.x / Screen.width, sp.y / Screen.height);

        Vector4 c4 = spotlightMaterial.GetVector(HoleCenterId);
        Vector4 s4 = spotlightMaterial.GetVector(HoleHalfSizeId);

        Vector2 center = new Vector2(c4.x, c4.y);
        Vector2 halfSize = new Vector2(s4.x, s4.y);

        // Match the shader's aspect correction (d.x *= aspect; halfSize.x *= aspect)
        float aspect = (float)Screen.width / Screen.height;

        Vector2 d = uv - center;
        d.x *= aspect;
        halfSize.x *= aspect;

        bool inside =
            Mathf.Abs(d.x) <= halfSize.x &&
            Mathf.Abs(d.y) <= halfSize.y;

        // If inside the hole: DON'T block (return false).
        // If outside: block (return true).
        return !inside;
    }
}