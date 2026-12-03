// Cámara que orbita alrededor de un punto. Mouse: botón derecho gira, botón central (o Shift + izquierdo)
// desplaza, rueda acerca. Teclado: WASD/flechas desplazan, Q/E giran. Clic izquierdo selecciona a una persona.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Casilla.Sim3D
{
    public enum ModoTecho { Auto, Visible, Oculto }

    public class CamaraOrbital : MonoBehaviour
    {
        public Escenario esc;
        public ModoTecho Techo = ModoTecho.Auto;
        public Transform Seguir;
        public event Action<Persona> AlSeleccionar;

        Vector3 pivote = new(6, 0, 0), pivoteObj;
        float yaw = -25, pitch = 32, dist = 62, yawObj, pitchObj, distObj;
        float sacudida, sacudidaHasta;
        Camera cam;
        bool techoVisible = true;

        public struct Vista { public string nombre; public Vector3 pivote; public float yaw, pitch, dist; }
        public static readonly Vista[] Vistas =
        {
            new() { nombre = "Exterior", pivote = new Vector3(8, 0, -2), yaw = -28, pitch = 30, dist = 64 },
            new() { nombre = "Salón", pivote = new Vector3(2, 0.5f, 11.5f), yaw = 0, pitch = 50, dist = 23 },
            new() { nombre = "Calle", pivote = new Vector3(4, 1.5f, -12), yaw = 12, pitch = 13, dist = 30 },
            new() { nombre = "Aérea", pivote = new Vector3(10, 0, 0), yaw = 0, pitch = 72, dist = 115 },
        };

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 600;
            pivoteObj = pivote; yawObj = yaw; pitchObj = pitch; distObj = dist;
            IrAVista(1, true);
        }

        public void IrAVista(int i, bool inmediato = false)
        {
            var v = Vistas[Mathf.Clamp(i, 0, Vistas.Length - 1)];
            Seguir = null;
            pivoteObj = v.pivote; yawObj = v.yaw; pitchObj = v.pitch; distObj = v.dist;
            if (inmediato) { pivote = pivoteObj; yaw = yawObj; pitch = pitchObj; dist = distObj; }
        }

        public void Sacudir(float intensidad, float segundos)
        {
            sacudida = Mathf.Max(sacudida, intensidad);
            sacudidaHasta = Time.time + segundos;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            bool sobreUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                if (mouse.rightButton.isPressed)
                {
                    yawObj += delta.x * 0.25f;
                    pitchObj = Mathf.Clamp(pitchObj - delta.y * 0.2f, 5, 88);
                }
                bool pan = mouse.middleButton.isPressed || (mouse.leftButton.isPressed && kb != null && kb.leftShiftKey.isPressed && !sobreUI);
                if (pan)
                {
                    Seguir = null;
                    var der = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                    var ade = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    pivoteObj -= (der * delta.x + ade * delta.y) * dist * 0.0018f;
                }
                if (!sobreUI)
                {
                    float rueda = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(rueda) > 0.01f) distObj = Mathf.Clamp(distObj * (rueda > 0 ? 0.88f : 1.13f), 4, 220);
                    if (mouse.leftButton.wasPressedThisFrame && (kb == null || !kb.leftShiftKey.isPressed)) Seleccionar(mouse.position.ReadValue());
                }
            }
            if (kb != null)
            {
                var mov = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mov.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mov.y -= 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mov.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mov.x += 1;
                if (mov != Vector2.zero)
                {
                    Seguir = null;
                    var rot = Quaternion.Euler(0, yaw, 0);
                    pivoteObj += (rot * new Vector3(mov.x, 0, mov.y)) * dt * dist * 0.8f;
                }
                if (kb.qKey.isPressed) yawObj -= 70 * dt;
                if (kb.eKey.isPressed) yawObj += 70 * dt;
            }
            pivoteObj.x = Mathf.Clamp(pivoteObj.x, -90, 90);
            pivoteObj.z = Mathf.Clamp(pivoteObj.z, -70, 60);
            if (Seguir != null) pivoteObj = Seguir.position + Vector3.up * 1.0f;

            float k = 1 - Mathf.Exp(-dt * 7);
            pivote = Vector3.Lerp(pivote, pivoteObj, k);
            yaw = Mathf.LerpAngle(yaw, yawObj, k);
            pitch = Mathf.Lerp(pitch, pitchObj, k);
            dist = Mathf.Lerp(dist, distObj, k);

            var q = Quaternion.Euler(pitch, yaw, 0);
            var pos = pivote + q * new Vector3(0, 0, -dist);
            pos.y = Mathf.Max(pos.y, 0.6f);
            if (Time.time < sacudidaHasta)
            {
                float a = sacudida * Mathf.Clamp01((sacudidaHasta - Time.time) / 1.5f);
                float t = Time.time * 25;
                pos += new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, Mathf.PerlinNoise(t, t) - 0.5f) * a * 2;
            }
            else sacudida = 0;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pivote - pos));
            ActualizarTecho(pos);
        }

        void ActualizarTecho(Vector3 pos)
        {
            bool visible = Techo switch
            {
                ModoTecho.Visible => true,
                ModoTecho.Oculto => false,
                _ => pos.y < 4.5f,
            };
            if (visible == techoVisible) return;
            techoVisible = visible;
            foreach (var t in esc.Techos) t.SetActive(visible);
        }

        void Seleccionar(Vector2 pantalla)
        {
            var rayo = cam.ScreenPointToRay(pantalla);
            if (Physics.Raycast(rayo, out var hit, 400) && hit.collider.TryGetComponent<Persona>(out var p))
                AlSeleccionar?.Invoke(p);
            else
                AlSeleccionar?.Invoke(null);
        }
    }
}
