using UnityEngine;

namespace Bearista.Art
{
    public enum BearMood
    {
        Happy = 0,
        Impatient = 1,
        Angry = 2
    }

    /// <summary>
    /// Controls Bear_Customer's 3 facial expression states (Happy / Impatient / Angry)
    /// by swapping the base texture on the shared UV layout.
    /// Compatible with URP (_BaseMap), HDRP (_BaseColorMap), and Built-in (_MainTex).
    /// </summary>
    [DisallowMultipleComponent]
    public class BearMoodController : MonoBehaviour
    {
        [Header("Expression Textures (Auto-assigned by BearistaArtAutoSetup)")]
        public Texture2D bearHappy;
        public Texture2D bearImpatient;
        public Texture2D bearAngry;

        [Header("Target Renderer (Auto-found if left empty)")]
        public Renderer targetRenderer;

        [Header("Patience Thresholds for SetPatienceNormalized (0..1)")]
        [Range(0f, 1f)] public float impatientThreshold = 0.60f;
        [Range(0f, 1f)] public float angryThreshold = 0.25f;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorMapId = Shader.PropertyToID("_BaseColorMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private MaterialPropertyBlock _mpb;
        private BearMood _currentMood = BearMood.Happy;
        private bool _initialized;

        public BearMood CurrentMood => _currentMood;

        private void Awake()
        {
            EnsureSetup();
            ApplyMood(BearMood.Happy, force: true);
        }

        private void EnsureSetup()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }
            _initialized = true;
        }

        /// <summary>
        /// Directly set the bear's expression by enum.
        /// </summary>
        public void SetMood(BearMood mood)
        {
            ApplyMood(mood, force: false);
        }

        /// <summary>
        /// Directly set the bear's expression by integer (0 = Happy, 1 = Impatient, 2 = Angry).
        /// </summary>
        public void SetMoodIndex(int moodIndex)
        {
            int clamped = Mathf.Clamp(moodIndex, 0, 2);
            ApplyMood((BearMood)clamped, force: false);
        }

        /// <summary>
        /// Drive expression automatically from a 0..1 patience ratio (matches the 3-color patience bar in TableOrder.cs).
        /// </summary>
        public void SetPatienceNormalized(float normalizedPatience)
        {
            if (normalizedPatience <= angryThreshold)
            {
                ApplyMood(BearMood.Angry, force: false);
            }
            else if (normalizedPatience <= impatientThreshold)
            {
                ApplyMood(BearMood.Impatient, force: false);
            }
            else
            {
                ApplyMood(BearMood.Happy, force: false);
            }
        }

        private void ApplyMood(BearMood mood, bool force)
        {
            if (!_initialized)
            {
                EnsureSetup();
            }
            if (!force && mood == _currentMood)
            {
                return;
            }
            _currentMood = mood;

            if (targetRenderer == null)
            {
                return;
            }

            Texture2D tex = bearHappy;
            if (mood == BearMood.Impatient && bearImpatient != null)
            {
                tex = bearImpatient;
            }
            else if (mood == BearMood.Angry && bearAngry != null)
            {
                tex = bearAngry;
            }

            if (tex == null)
            {
                return;
            }

            Material sharedMat = targetRenderer.sharedMaterial;
            targetRenderer.GetPropertyBlock(_mpb);
            if (sharedMat != null)
            {
                if (sharedMat.HasProperty(BaseMapId)) _mpb.SetTexture(BaseMapId, tex);
                if (sharedMat.HasProperty(BaseColorMapId)) _mpb.SetTexture(BaseColorMapId, tex);
                if (sharedMat.HasProperty(MainTexId)) _mpb.SetTexture(MainTexId, tex);
            }
            else
            {
                _mpb.SetTexture(BaseMapId, tex);
                _mpb.SetTexture(MainTexId, tex);
            }
            targetRenderer.SetPropertyBlock(_mpb);
        }
    }
}
