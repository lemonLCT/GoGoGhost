using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class PlayerCameraProximityFader : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
    private static readonly int BlendId = Shader.PropertyToID("_Blend");
    private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
    private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
    private static readonly int SrcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
    private static readonly int DstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
    private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
    private static readonly int AlphaClipId = Shader.PropertyToID("_AlphaClip");

    private const string TransparentSurfaceKeyword = "_SURFACE_TYPE_TRANSPARENT";
    private const string AlphaTestKeyword = "_ALPHATEST_ON";
    private const string AlphaPremultiplyKeyword = "_ALPHAPREMULTIPLY_ON";
    private const float FullyVisibleAlpha = 0.999f;

    [Header("Camera")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private bool useMainCameraWhenMissing = true;

    [Header("Fade Distance")]
    [SerializeField, Min(0.01f)] private float fadeStartDistance = 2f;
    [SerializeField, Min(0.01f)] private float fadeEndDistance = 1.2f;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.25f;
    [SerializeField, Min(0f)] private float fadeSpeed = 8f;

    [Header("Renderers")]
    [SerializeField] private bool includeChildren = true;
    [SerializeField] private bool includeInactiveRenderers = false;
    [SerializeField] private Renderer[] extraRenderers;

    private CharacterController characterController;
    private Collider targetCollider;
    private Renderer[] cachedRenderers = new Renderer[0];
    private MaterialState[] materialStates = new MaterialState[0];
    private float currentAlpha = 1f;
    private bool hasCachedMaterials;

    private struct MaterialState
    {
        public Material Material;
        public int ColorPropertyId;
        public Color OriginalColor;
        public int OriginalRenderQueue;
        public string OriginalRenderTypeTag;
        public bool HadTransparentSurfaceKeyword;
        public bool HadAlphaTestKeyword;
        public bool HadAlphaPremultiplyKeyword;
        public bool HasSurface;
        public float Surface;
        public bool HasBlend;
        public float Blend;
        public bool HasSrcBlend;
        public float SrcBlend;
        public bool HasDstBlend;
        public float DstBlend;
        public bool HasSrcBlendAlpha;
        public float SrcBlendAlpha;
        public bool HasDstBlendAlpha;
        public float DstBlendAlpha;
        public bool HasZWrite;
        public float ZWrite;
        public bool HasAlphaClip;
        public float AlphaClip;
    }

    public Transform CameraTransform
    {
        get => cameraTransform;
        set => cameraTransform = value;
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        targetCollider = GetComponent<Collider>();
        CacheRenderers();
    }

    private void OnEnable()
    {
        ResolveCameraTransform();
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
        {
            ResolveCameraTransform();
        }

        if (cameraTransform == null)
        {
            return;
        }

        float targetAlpha = CalculateTargetAlpha();
        currentAlpha = fadeSpeed <= 0f
            ? targetAlpha
            : Mathf.MoveTowards(currentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);
        ApplyAlpha(currentAlpha);
    }

    private void OnDisable()
    {
        currentAlpha = 1f;
        ApplyAlpha(currentAlpha);
    }

    private void OnTransformChildrenChanged()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        CacheRenderers();
    }

    private void OnValidate()
    {
        fadeStartDistance = Mathf.Max(0.02f, fadeStartDistance);
        fadeEndDistance = Mathf.Clamp(fadeEndDistance, 0.01f, fadeStartDistance - 0.01f);
        minAlpha = Mathf.Clamp01(minAlpha);
        fadeSpeed = Mathf.Max(0f, fadeSpeed);
    }

    private void ResolveCameraTransform()
    {
        if (cameraTransform != null || !useMainCameraWhenMissing)
        {
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraTransform = mainCamera.transform;
        }
    }

    private float CalculateTargetAlpha()
    {
        float distance = Vector3.Distance(cameraTransform.position, GetFadeFocusPosition());
        float visibleT = Mathf.InverseLerp(fadeEndDistance, fadeStartDistance, distance);
        return Mathf.Lerp(minAlpha, 1f, visibleT);
    }

    private Vector3 GetFadeFocusPosition()
    {
        if (characterController != null)
        {
            return characterController.bounds.center;
        }

        if (targetCollider != null)
        {
            return targetCollider.bounds.center;
        }

        return transform.position;
    }

    private void CacheRenderers()
    {
        float alphaBeforeRecache = currentAlpha;
        if (hasCachedMaterials)
        {
            ApplyAlpha(1f);
        }

        List<Renderer> renderers = new List<Renderer>();
        Renderer[] foundRenderers = includeChildren
            ? GetComponentsInChildren<Renderer>(includeInactiveRenderers)
            : GetComponents<Renderer>();

        for (int i = 0; i < foundRenderers.Length; i++)
        {
            AddRenderer(renderers, foundRenderers[i]);
        }

        if (extraRenderers != null)
        {
            for (int i = 0; i < extraRenderers.Length; i++)
            {
                AddRenderer(renderers, extraRenderers[i]);
            }
        }

        cachedRenderers = renderers.ToArray();

        List<MaterialState> states = new List<MaterialState>();
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer renderer = cachedRenderers[i];
            if (renderer == null)
            {
                continue;
            }

            Material[] materials = renderer.materials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                Material material = materials[materialIndex];
                int colorPropertyId = GetColorPropertyId(material);
                if (material == null || colorPropertyId < 0)
                {
                    continue;
                }

                states.Add(CreateMaterialState(material, colorPropertyId));
            }
        }

        materialStates = states.ToArray();
        hasCachedMaterials = true;
        ApplyAlpha(alphaBeforeRecache);
    }

    private static void AddRenderer(List<Renderer> renderers, Renderer renderer)
    {
        if (renderer != null && !renderers.Contains(renderer))
        {
            renderers.Add(renderer);
        }
    }

    private static int GetColorPropertyId(Material material)
    {
        if (material == null)
        {
            return -1;
        }

        if (material.HasProperty(BaseColorId))
        {
            return BaseColorId;
        }

        return material.HasProperty(ColorId) ? ColorId : -1;
    }

    private static MaterialState CreateMaterialState(Material material, int colorPropertyId)
    {
        return new MaterialState
        {
            Material = material,
            ColorPropertyId = colorPropertyId,
            OriginalColor = material.GetColor(colorPropertyId),
            OriginalRenderQueue = material.renderQueue,
            OriginalRenderTypeTag = material.GetTag("RenderType", false, string.Empty),
            HadTransparentSurfaceKeyword = material.IsKeywordEnabled(TransparentSurfaceKeyword),
            HadAlphaTestKeyword = material.IsKeywordEnabled(AlphaTestKeyword),
            HadAlphaPremultiplyKeyword = material.IsKeywordEnabled(AlphaPremultiplyKeyword),
            HasSurface = material.HasProperty(SurfaceId),
            Surface = GetFloatOrDefault(material, SurfaceId),
            HasBlend = material.HasProperty(BlendId),
            Blend = GetFloatOrDefault(material, BlendId),
            HasSrcBlend = material.HasProperty(SrcBlendId),
            SrcBlend = GetFloatOrDefault(material, SrcBlendId),
            HasDstBlend = material.HasProperty(DstBlendId),
            DstBlend = GetFloatOrDefault(material, DstBlendId),
            HasSrcBlendAlpha = material.HasProperty(SrcBlendAlphaId),
            SrcBlendAlpha = GetFloatOrDefault(material, SrcBlendAlphaId),
            HasDstBlendAlpha = material.HasProperty(DstBlendAlphaId),
            DstBlendAlpha = GetFloatOrDefault(material, DstBlendAlphaId),
            HasZWrite = material.HasProperty(ZWriteId),
            ZWrite = GetFloatOrDefault(material, ZWriteId),
            HasAlphaClip = material.HasProperty(AlphaClipId),
            AlphaClip = GetFloatOrDefault(material, AlphaClipId)
        };
    }

    private static float GetFloatOrDefault(Material material, int propertyId)
    {
        return material.HasProperty(propertyId) ? material.GetFloat(propertyId) : 0f;
    }

    private void ApplyAlpha(float alpha)
    {
        if (!hasCachedMaterials)
        {
            return;
        }

        bool shouldUseTransparentState = alpha < FullyVisibleAlpha;
        for (int i = 0; i < materialStates.Length; i++)
        {
            MaterialState state = materialStates[i];
            if (state.Material == null)
            {
                continue;
            }

            if (shouldUseTransparentState)
            {
                ConfigureTransparentMaterial(state.Material);
            }
            else
            {
                RestoreMaterialState(state);
            }

            Color color = state.OriginalColor;
            color.a = state.OriginalColor.a * alpha;
            state.Material.SetColor(state.ColorPropertyId, color);
        }
    }

    private static void ConfigureTransparentMaterial(Material material)
    {
        material.SetOverrideTag("RenderType", "Transparent");
        SetFloatIfPresent(material, SurfaceId, 1f);
        SetFloatIfPresent(material, BlendId, 0f);
        SetFloatIfPresent(material, SrcBlendId, (float)BlendMode.SrcAlpha);
        SetFloatIfPresent(material, DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
        SetFloatIfPresent(material, SrcBlendAlphaId, (float)BlendMode.One);
        SetFloatIfPresent(material, DstBlendAlphaId, (float)BlendMode.OneMinusSrcAlpha);
        SetFloatIfPresent(material, ZWriteId, 0f);
        SetFloatIfPresent(material, AlphaClipId, 0f);
        material.EnableKeyword(TransparentSurfaceKeyword);
        material.DisableKeyword(AlphaTestKeyword);
        material.DisableKeyword(AlphaPremultiplyKeyword);
        material.renderQueue = (int)RenderQueue.Transparent;
    }

    private static void RestoreMaterialState(MaterialState state)
    {
        Material material = state.Material;
        material.SetOverrideTag("RenderType", state.OriginalRenderTypeTag);
        RestoreFloatIfPresent(material, SurfaceId, state.HasSurface, state.Surface);
        RestoreFloatIfPresent(material, BlendId, state.HasBlend, state.Blend);
        RestoreFloatIfPresent(material, SrcBlendId, state.HasSrcBlend, state.SrcBlend);
        RestoreFloatIfPresent(material, DstBlendId, state.HasDstBlend, state.DstBlend);
        RestoreFloatIfPresent(material, SrcBlendAlphaId, state.HasSrcBlendAlpha, state.SrcBlendAlpha);
        RestoreFloatIfPresent(material, DstBlendAlphaId, state.HasDstBlendAlpha, state.DstBlendAlpha);
        RestoreFloatIfPresent(material, ZWriteId, state.HasZWrite, state.ZWrite);
        RestoreFloatIfPresent(material, AlphaClipId, state.HasAlphaClip, state.AlphaClip);
        SetKeyword(material, TransparentSurfaceKeyword, state.HadTransparentSurfaceKeyword);
        SetKeyword(material, AlphaTestKeyword, state.HadAlphaTestKeyword);
        SetKeyword(material, AlphaPremultiplyKeyword, state.HadAlphaPremultiplyKeyword);
        material.renderQueue = state.OriginalRenderQueue;
    }

    private static void SetFloatIfPresent(Material material, int propertyId, float value)
    {
        if (material.HasProperty(propertyId))
        {
            material.SetFloat(propertyId, value);
        }
    }

    private static void RestoreFloatIfPresent(Material material, int propertyId, bool hasProperty, float value)
    {
        if (hasProperty && material.HasProperty(propertyId))
        {
            material.SetFloat(propertyId, value);
        }
    }

    private static void SetKeyword(Material material, string keyword, bool enabled)
    {
        if (enabled)
        {
            material.EnableKeyword(keyword);
        }
        else
        {
            material.DisableKeyword(keyword);
        }
    }
}
