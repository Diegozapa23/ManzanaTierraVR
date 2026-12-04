using UnityEngine;

namespace ManzanaTierra
{
    /// <summary>Balanceo suave para objetos flotantes. Sin asignaciones.</summary>
    /// <remarks>Archivo propio para que Unity pueda serializarlo en la escena.</remarks>
    public class FloatBob : MonoBehaviour
    {
        public float amplitude = 0.008f;
        public float speed = 0.8f;
        public float spinDegreesPerSecond = 5f;

        private Vector3 _base;
        private float _phase;

        private void Start()
        {
            _base = transform.localPosition;
            _phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            float t = Time.time * speed + _phase;
            transform.localPosition = _base + Vector3.up * (Mathf.Sin(t) * amplitude);
            if (spinDegreesPerSecond != 0f)
                transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
