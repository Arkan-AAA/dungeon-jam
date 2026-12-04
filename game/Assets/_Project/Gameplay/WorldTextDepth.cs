using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// TextMesh по умолчанию рисуется материалом шрифта (GUI/Text Shader) без проверки глубины,
    /// поэтому надписи видны сквозь стены. Здесь материал меняется на DeepBelow/WorldText
    /// с тем же атласом шрифта. Атлас динамический — при его перестройке материал обновляется.
    /// </summary>
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public class WorldTextDepth : MonoBehaviour
    {
        [SerializeField] private Shader shader;

        private TextMesh text;
        private MeshRenderer meshRenderer;
        private Material material;

        private void Awake()
        {
            text = GetComponent<TextMesh>();
            meshRenderer = GetComponent<MeshRenderer>();
            if (shader == null) shader = Shader.Find("DeepBelow/WorldText");
            if (shader == null || text.font == null) return;
            material = new Material(shader) { name = "WorldText (runtime)" };
            Apply();
            meshRenderer.sharedMaterial = material;
            Font.textureRebuilt += OnFontRebuilt;
        }

        private void OnDestroy()
        {
            Font.textureRebuilt -= OnFontRebuilt;
            if (material != null) Destroy(material);
        }

        private void OnFontRebuilt(Font font)
        {
            if (text != null && font == text.font) Apply();
        }

        private void Apply()
        {
            if (material == null || text.font == null || text.font.material == null) return;
            material.mainTexture = text.font.material.mainTexture;
        }
    }
}
