using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Transição suave de entrada/saída para janelas e modais (fade + scale/slide lerp).
    /// Toca automaticamente os sons de abertura/fecho do Sound Kit quando configurados.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UIKitWindowTransition : MonoBehaviour
    {
        public float duration = 0.22f;
        public float closedScale = 0.965f;
        public Vector2 closedOffset = new Vector2(0f, -10f);
        public bool startOpen = true;
        public bool playAudio = false;
        public UIKitSoundId openSound = UIKitSoundId.WindowOpen;
        public UIKitSoundId closeSound = UIKitSoundId.WindowClose;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _openAnchoredPos;
        private bool _posCaptured;
        private bool _initialized;
        private float _progress;
        private bool _targetOpen;

        public bool IsOpen => _targetOpen;

        private void Awake()
        {
            EnsureRefs();
            if (!_initialized)
            {
                _initialized = true;
                _targetOpen = startOpen;
                _progress = startOpen ? 1f : 0f;
                ApplyVisuals(_progress);
            }
        }

        private void EnsureRefs()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_rect == null) _rect = GetComponent<RectTransform>();
            if (!_posCaptured && _rect != null)
            {
                _openAnchoredPos = _rect.anchoredPosition;
                _posCaptured = true;
            }
        }

        private void Update()
        {
            float target = _targetOpen ? 1f : 0f;
            if (Mathf.Approximately(_progress, target)) return;

            float step = duration > 0.001f ? Time.unscaledDeltaTime / duration : 1f;
            _progress = Mathf.MoveTowards(_progress, target, step);
            ApplyVisuals(_progress);

            if (!_targetOpen && _progress <= 0.001f)
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyVisuals(float rawT)
        {
            EnsureRefs();
            // Ease-out cubic matching cubic-bezier(0.22, 1, 0.36, 1)
            float inv = 1f - rawT;
            float eased = 1f - inv * inv * inv;

            if (_group != null)
            {
                _group.alpha = eased;
                _group.interactable = _targetOpen && rawT > 0.5f;
                _group.blocksRaycasts = _targetOpen && rawT > 0.1f;
            }
            if (_rect != null)
            {
                float s = Mathf.Lerp(closedScale, 1f, eased);
                _rect.localScale = new Vector3(s, s, 1f);
                _rect.anchoredPosition = Vector2.Lerp(_openAnchoredPos + closedOffset, _openAnchoredPos, eased);
            }
        }

        public void Open(bool instant = false)
        {
            EnsureRefs();
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            bool wasClosed = !_targetOpen || _progress < 0.05f;
            _initialized = true;
            _targetOpen = true;
            if (instant)
            {
                _progress = 1f;
                ApplyVisuals(1f);
            }
            else if (wasClosed && playAudio)
            {
                UIKitAudioManager.PlaySafe(openSound);
            }
        }

        public void Close(bool instant = false)
        {
            EnsureRefs();
            bool wasOpen = _targetOpen && _progress > 0.05f;
            _initialized = true;
            _targetOpen = false;

            if (instant)
            {
                _progress = 0f;
                ApplyVisuals(0f);
                gameObject.SetActive(false);
            }
            else if (wasOpen && playAudio)
            {
                UIKitAudioManager.PlaySafe(closeSound);
            }
        }

        public void SetOpenImmediate(bool open)
        {
            if (open) Open(true);
            else Close(true);
        }
    }
}
