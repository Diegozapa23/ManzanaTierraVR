using UnityEngine;
using UnityEngine.XR;

namespace ManzanaTierra
{
    /// <summary>Sigue la pose de la HMD con el módulo XR clásico (sin Input Actions).</summary>
    /// <remarks>
    /// Clase en su propio archivo para que Unity pueda serializarla correctamente en la escena.
    /// La cámara es hija del XR Rig; escribimos posición/rotación locales.
    /// </remarks>
    [DefaultExecutionOrder(-100)]
    public class HmdPoseDriver : MonoBehaviour
    {
        public Transform head;
        private InputDevice _hmd;

        private void Update()
        {
            if (!_hmd.isValid) _hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!_hmd.isValid) return;

            if (_hmd.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos) &&
                _hmd.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
            {
                head.localPosition = pos;
                head.localRotation = rot;
            }
        }
    }
}
