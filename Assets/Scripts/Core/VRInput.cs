using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace ManzanaTierra
{
    public enum HandSource
    {
        None,
        Controller,
        Hand
    }

    /// <summary>Estado de una mano/mando. Se reutiliza cada frame (sin asignaciones).</summary>
    public sealed class HandState
    {
        public bool isTracked;
        public HandSource source = HandSource.None;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 indexTip;

        public float trigger;          // 0..1
        public float grip;             // 0..1
        public bool gripHeld;
        public bool triggerHeld;
        public bool primaryHeld;       // A / X
        public bool secondaryHeld;     // B / Y
        public bool primaryDown;       // flanco de subida
        public bool secondaryDown;     // flanco de subida
        public bool pinchHeld;         // mano: pulgar + indice
        public Vector2 stick;          // joystick del mando (-1..1)

        public bool IsPinching => source == HandSource.Hand ? pinchHeld : grip > 0.65f;
    }

    /// <summary>
    /// Entrada unificada: mandos Touch (OpenXR), manos (XR Hands) y teclado en el editor.
    /// Sondea una vez por frame y expone estados reutilizados.
    /// </summary>
    public class VRInput : MonoBehaviour
    {
        public static VRInput Instance { get; private set; }

        public readonly HandState Left = new HandState();
        public readonly HandState Right = new HandState();
        /// <summary>true con visor puesto (Quest o PC por Link) aunque los mandos aun no se vean.</summary>
        public bool xrActive;
        /// <summary>true si hay un visor XR funcionando.</summary>
        public bool hmdActive;

        public Camera headCamera;

        /// <summary>Rig del jugador: las poses XR vienen en su espacio local y aqui se pasan
        /// a mundo, asi las manos siguen al jugador cuando camina o gira.</summary>
        public Transform rig;

        private readonly List<XRHandSubsystem> _handSubsystems = new List<XRHandSubsystem>(2);
        private XRHandSubsystem _hands;
        private InputDevice _leftDevice;
        private InputDevice _rightDevice;
        private float _nextDeviceSearch;
        private bool _leftPrevPrimary, _leftPrevSecondary;
        private bool _rightPrevPrimary, _rightPrevSecondary;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            bool controllers = PollControllers();
            bool hands = PollHands();
            // Con el visor conectado (p. ej. Play en el editor por Link) nunca se usa el modo PC,
            // aunque los mandos todavia no esten encendidos: si no, la vista de PC pisaria la cabeza.
            hmdActive = XRSettings.isDeviceActive;
            xrActive = controllers || hands || hmdActive;

            if (!xrActive) PollKeyboard();

            UpdateEdges(Left, ref _leftPrevPrimary, ref _leftPrevSecondary);
            UpdateEdges(Right, ref _rightPrevPrimary, ref _rightPrevSecondary);
        }

        private static void UpdateEdges(HandState h, ref bool prevPrimary, ref bool prevSecondary)
        {
            h.primaryDown = h.primaryHeld && !prevPrimary;
            h.secondaryDown = h.secondaryHeld && !prevSecondary;
            prevPrimary = h.primaryHeld;
            prevSecondary = h.secondaryHeld;
        }

        // ------------------------------------------------------------ mandos
        private bool PollControllers()
        {
            if (Time.unscaledTime >= _nextDeviceSearch)
            {
                _nextDeviceSearch = Time.unscaledTime + 1f;
                if (!_leftDevice.isValid) _leftDevice = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                if (!_rightDevice.isValid) _rightDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            }

            if (rig == null && headCamera != null) rig = headCamera.transform.parent;
            bool left = ReadController(_leftDevice, Left, rig);
            bool right = ReadController(_rightDevice, Right, rig);

            // Si un mando no esta trackeado pero la mano si, la mano toma el relevo.
            if (!left && Left.source == HandSource.Controller) Left.isTracked = false;
            if (!right && Right.source == HandSource.Controller) Right.isTracked = false;
            return left || right;
        }

        private static bool ReadController(InputDevice device, HandState h, Transform rig)
        {
            if (!device.isValid)
            {
                if (h.source == HandSource.Controller) h.isTracked = false;
                return false;
            }

            bool hasPos = device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos);
            bool hasRot = device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot);
            if (!hasPos || !hasRot)
            {
                if (h.source == HandSource.Controller) h.isTracked = false;
                return false;
            }

            if (rig != null)
            {
                pos = rig.TransformPoint(pos);
                rot = rig.rotation * rot;
            }
            h.source = HandSource.Controller;
            h.isTracked = true;
            h.position = pos;
            h.rotation = rot;
            h.indexTip = pos + rot * new Vector3(0f, -0.01f, 0.05f);

            device.TryGetFeatureValue(CommonUsages.trigger, out h.trigger);
            device.TryGetFeatureValue(CommonUsages.grip, out h.grip);
            h.triggerHeld = h.trigger > 0.55f;
            h.gripHeld = h.grip > 0.55f;
            h.pinchHeld = h.gripHeld;
            device.TryGetFeatureValue(CommonUsages.primaryButton, out h.primaryHeld);
            device.TryGetFeatureValue(CommonUsages.secondaryButton, out h.secondaryHeld);
            if (!device.TryGetFeatureValue(CommonUsages.primary2DAxis, out h.stick)) h.stick = Vector2.zero;
            return true;
        }

        // ------------------------------------------------------------- manos
        private bool PollHands()
        {
            if (_hands == null || !_hands.running)
            {
                SubsystemManager.GetSubsystems(_handSubsystems);
                _hands = _handSubsystems.Count > 0 ? _handSubsystems[0] : null;
                if (_hands != null && !_hands.running) _hands.Start();
            }
            if (_hands == null || !_hands.running) return false;

            bool left = ReadHand(_hands.leftHand, Left, rig);
            bool right = ReadHand(_hands.rightHand, Right, rig);
            return left || right;
        }

        private static bool ReadHand(XRHand hand, HandState h, Transform rig)
        {
            // El mando tiene prioridad si esta trackeado.
            if (h.source == HandSource.Controller && h.isTracked) return true;

            if (!hand.isTracked)
            {
                if (h.source == HandSource.Hand) h.isTracked = false;
                return false;
            }

            var palmJoint = hand.GetJoint(XRHandJointID.Palm);
            var indexJoint = hand.GetJoint(XRHandJointID.IndexTip);
            var thumbJoint = hand.GetJoint(XRHandJointID.ThumbTip);
            if (!palmJoint.TryGetPose(out Pose palm) || !indexJoint.TryGetPose(out Pose index) ||
                !thumbJoint.TryGetPose(out Pose thumb))
            {
                if (h.source == HandSource.Hand) h.isTracked = false;
                return false;
            }

            float pinch = Vector3.Distance(index.position, thumb.position);
            if (rig != null)
            {
                palm.position = rig.TransformPoint(palm.position);
                palm.rotation = rig.rotation * palm.rotation;
                index.position = rig.TransformPoint(index.position);
            }

            h.source = HandSource.Hand;
            h.isTracked = true;
            h.position = palm.position;
            h.rotation = palm.rotation;
            h.indexTip = index.position;
            h.stick = Vector2.zero;

            h.pinchHeld = pinch < 0.028f;
            h.trigger = h.pinchHeld ? 1f : 0f;
            h.grip = h.pinchHeld ? 1f : 0f;
            h.triggerHeld = h.pinchHeld;
            h.gripHeld = h.pinchHeld;
            h.primaryHeld = false;
            h.secondaryHeld = false;
            return true;
        }

        // ----------------------------------------------------------- teclado
        private void PollKeyboard()
        {
            Camera cam = headCamera != null ? headCamera : Camera.main;
            if (cam == null) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            // Manos simuladas delante del cuerpo, un poco abajo: se ven en la parte baja de la vista.
            // Se orientan con el giro horizontal del cuerpo (no con la inclinacion de la cabeza).
            Transform ct = cam.transform;
            Quaternion yaw = Quaternion.Euler(0f, ct.eulerAngles.y, 0f);
            Vector3 fwd = yaw * Vector3.forward, right = yaw * Vector3.right;
            Vector3 basePos = ct.position + fwd * 0.36f + Vector3.down * 0.34f;

            Right.source = HandSource.Controller;
            Right.isTracked = true;
            Right.position = basePos + right * 0.16f;
            Right.rotation = yaw;
            Right.indexTip = Right.position + Right.rotation * Vector3.forward * 0.04f;
            Right.grip = kb.gKey.isPressed ? 1f : 0f;
            Right.gripHeld = Right.grip > 0.5f;
            Right.trigger = kb.spaceKey.isPressed ? 1f : 0f;
            Right.triggerHeld = Right.trigger > 0.5f;
            Right.pinchHeld = Right.gripHeld;
            Right.primaryHeld = false;
            Right.secondaryHeld = false;

            Left.source = HandSource.Controller;
            Left.isTracked = true;
            Left.position = basePos - right * 0.16f;
            Left.rotation = yaw;
            Left.indexTip = Left.position + Left.rotation * Vector3.forward * 0.04f;
            Left.grip = 0f; Left.gripHeld = false;
            Left.trigger = 0f; Left.triggerHeld = false;
            Left.pinchHeld = false;
            Left.primaryHeld = false;
            Left.secondaryHeld = false;
            Left.stick = Vector2.zero;
        }

        public HandState Get(bool left) => left ? Left : Right;
    }

}
