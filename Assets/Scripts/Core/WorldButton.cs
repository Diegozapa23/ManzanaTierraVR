using TMPro;
using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>Boton fisico flotante. Se pulsa con el gatillo o tocandolo con el indice.</summary>
    public class WorldButton : MonoBehaviour
    {
        public string label;
        public TextMeshPro labelText;
        public VRInput input;
        public float pressRadius = 0.075f;
        public float pokeRadius = 0.035f;
        public System.Action OnPressed;

        private Vector3 _baseScale;
        private float _pressT;
        private float _cooldown;
        private bool _hover;
        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private bool _wasPrimary;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _renderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (input == null || GameMenu.Blocking) return;

            _cooldown -= Time.deltaTime;
            bool hover = false;
            bool press = false;

            CheckHand(input.Left, ref hover, ref press);
            CheckHand(input.Right, ref hover, ref press);

            if (hover != _hover)
            {
                _hover = hover;
                transform.localScale = _baseScale * (hover ? 1.04f : 1f);
            }

            if (press && _cooldown <= 0f)
            {
                _cooldown = 0.35f;
                _pressT = 0.12f;
                OnPressed?.Invoke();
                if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.Click);
            }

            if (_pressT > 0f)
            {
                _pressT -= Time.deltaTime;
                transform.localScale = _baseScale * 0.88f;
                if (_pressT <= 0f) transform.localScale = _baseScale * (_hover ? 1.04f : 1f);
            }

            if (_renderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock(); // se pierde si Unity recompila en Play
                _renderer.GetPropertyBlock(_mpb);
                Color c = _hover ? new Color(0.80f, 0.86f, 0.92f) : Color.white;
                _mpb.SetColor("_BaseColor", c);
                _renderer.SetPropertyBlock(_mpb);
            }
        }

        private void CheckHand(HandState h, ref bool hover, ref bool press)
        {
            if (!h.isTracked) return;

            float dPalm = Vector3.Distance(h.position, transform.position);
            float dTip = Vector3.Distance(h.indexTip, transform.position);
            if (dPalm < pressRadius || dTip < pokeRadius)
            {
                hover = true;
                if (h.source == HandSource.Hand)
                {
                    if (dTip < pokeRadius) press = true;
                }
                else
                {
                    if (h.triggerHeld && !_wasPrimary) press = true;
                }
            }
        }

        private void LateUpdate()
        {
            if (input == null) return;
            _wasPrimary = input.Right.triggerHeld || input.Left.triggerHeld;
        }

        public void SetLabel(string value)
        {
            label = value;
            if (labelText != null) labelText.text = value;
        }
    }
}
