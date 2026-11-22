using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift
{
    [DisallowMultipleComponent]
    public sealed class SunAngleObjectShift : MonoBehaviour
    {
        [SerializeField, Tooltip("读取直射光的本地 Rotation Y。")]
        private Light directionalLight;
        [SerializeField, Tooltip("勾选后，在正常角度范围内虚化，在范围外恢复原材质。")]
        private bool invertFadeCondition;
        [SerializeField, Range(0f, 1f), Tooltip("虚化后的不透明度，0 为完全透明，1 为完全不透明。")]
        private float fadedOpacity = 0.25f;
        [SerializeField, Tooltip("虚化状态的颜色。")]
        private Color shiftedColor = new Color(1f, 0.45f, 0.12f, 1f);

        private Renderer[] renderers;
        private Material[][] originalMaterials;
        private Material[][] fadedMaterials;
        private BoxCollider[] boxColliders;
        private bool[] originalTriggerStates;
        private bool faded;
        private Color appliedColor;
        private float appliedOpacity;

        private void OnEnable()
        {
            boxColliders = GetComponentsInChildren<BoxCollider>(true);
            originalTriggerStates = new bool[boxColliders.Length];
            for (int i = 0; i < boxColliders.Length; i++)
                originalTriggerStates[i] = boxColliders[i].isTrigger;

            renderers = GetComponentsInChildren<Renderer>(true);
            originalMaterials = new Material[renderers.Length][];
            fadedMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                originalMaterials[i] = renderers[i].sharedMaterials;
                fadedMaterials[i] = new Material[originalMaterials[i].Length];
                for (int slot = 0; slot < originalMaterials[i].Length; slot++)
                {
                    Material source = originalMaterials[i][slot];
                    if (!source)
                        continue;

                    var material = new Material(source);
                    material.name = source.name + " (Sun Fade)";
                    material.hideFlags = HideFlags.HideAndDontSave;
                    // URP Lit uses these states together to enable alpha blending.
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.SetFloat("_AlphaClip", 0f);
                    material.SetFloat("_AlphaToMask", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.DisableKeyword("_ALPHAMODULATE_ON");
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.renderQueue = (int)RenderQueue.Transparent;
                    material.SetShaderPassEnabled("DepthOnly", false);
                    material.SetShaderPassEnabled("DepthNormals", false);
                    material.SetShaderPassEnabled("DepthNormalsOnly", false);
                    fadedMaterials[i][slot] = material;
                }
            }

            faded = false;
            ApplyState();
        }

        private void LateUpdate()
        {
            ApplyState();
        }

        private void ApplyState()
        {
            // -360..-180 degrees is equivalent to the positive 0..180 half-turn.
            float angle = directionalLight
                ? Mathf.Repeat(directionalLight.transform.localEulerAngles.y, 360f)
                : 0f;
            bool outsideNormalRange = angle > 180.001f && angle < 359.999f;
            bool shouldFade = directionalLight && directionalLight.type == LightType.Directional &&
                              (invertFadeCondition ? !outsideNormalRange : outsideNormalRange);
            if (faded == shouldFade &&
                (!shouldFade || (appliedColor == shiftedColor && appliedOpacity == fadedOpacity)))
                return;

            faded = shouldFade;
            appliedColor = shiftedColor;
            appliedOpacity = fadedOpacity;
            for (int i = 0; i < boxColliders.Length; i++)
            {
                if (boxColliders[i])
                    boxColliders[i].isTrigger = shouldFade || originalTriggerStates[i];
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i])
                    continue;

                if (shouldFade)
                {
                    foreach (Material material in fadedMaterials[i])
                    {
                        if (!material)
                            continue;

                        Color tint = shiftedColor;
                        tint.a *= fadedOpacity;
                        if (material.HasProperty("_BaseColor"))
                            material.SetColor("_BaseColor", tint);
                        if (material.HasProperty("_Color"))
                            material.SetColor("_Color", tint);
                    }
                }

                renderers[i].sharedMaterials = shouldFade ? fadedMaterials[i] : originalMaterials[i];
            }
        }

        private void OnDisable()
        {
            if (renderers == null)
                return;

            for (int i = 0; i < boxColliders.Length; i++)
            {
                if (boxColliders[i])
                    boxColliders[i].isTrigger = originalTriggerStates[i];
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] && faded)
                    renderers[i].sharedMaterials = originalMaterials[i];

                foreach (Material material in fadedMaterials[i])
                {
                    if (!material)
                        continue;
                    if (Application.isPlaying)
                        Destroy(material);
                    else
                        DestroyImmediate(material);
                }
            }
            renderers = null;
        }
    }
}
