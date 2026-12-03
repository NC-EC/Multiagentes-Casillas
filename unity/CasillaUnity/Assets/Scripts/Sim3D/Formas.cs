// Fábrica de figuras simples (cubos, cilindros, esferas, cápsulas) y materiales URP con caché.
// Todo el escenario y los personajes se arman con esto: no hay modelos importados.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Casilla.Sim3D
{
    public static class Formas
    {
        static Shader lit, particulas;
        static readonly Dictionary<string, Material> cache = new();
        static Texture2D puntoSuave;

        public static Shader Lit => lit != null ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit"));
        static Shader Particulas => particulas != null ? particulas : (particulas = Shader.Find("Universal Render Pipeline/Particles/Unlit"));

        public static void LimpiarCache() => cache.Clear();

        // ------------------------------------------------------------------ colores
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        public static Color Variar(Color c, System.Random r, float cuanto = 0.08f)
        {
            float d() => (float)(r.NextDouble() * 2 - 1) * cuanto;
            return new Color(Mathf.Clamp01(c.r + d()), Mathf.Clamp01(c.g + d()), Mathf.Clamp01(c.b + d()), c.a);
        }

        // ------------------------------------------------------------------ materiales
        /// <summary>Material opaco compartido. Se reutiliza por color para no crear miles de materiales.</summary>
        public static Material Mat(Color c, float suavidad = 0.25f, float metal = 0f)
        {
            string k = $"o{ColorUtility.ToHtmlStringRGBA(c)}{suavidad:0.00}{metal:0.00}";
            if (cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Lit) { name = k, enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", suavidad);
            m.SetFloat("_Metallic", metal);
            cache[k] = m;
            return m;
        }

        /// <summary>Material propio (no compartido) para cosas que cambian en tiempo real (mojado, focos).</summary>
        public static Material MatUnico(Color c, float suavidad = 0.25f, float metal = 0f)
        {
            var m = new Material(Lit) { name = "unico" };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", suavidad);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        public static Material MatEmisivo(Color c, Color emision, bool compartido = true)
        {
            string k = $"e{ColorUtility.ToHtmlStringRGBA(c)}{ColorUtility.ToHtmlStringRGBA(emision)}";
            if (compartido && cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Lit) { name = k };
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (compartido) cache[k] = m;
            return m;
        }

        public static void PonerEmision(Material m, Color emision)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision);
        }

        public static Material MatTransparente(Color c, float suavidad = 0.9f, bool compartido = true)
        {
            string k = $"t{ColorUtility.ToHtmlStringRGBA(c)}{suavidad:0.00}";
            if (compartido && cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Lit) { name = k };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", suavidad);
            HacerTransparente(m);
            if (compartido) cache[k] = m;
            return m;
        }

        public static void HacerTransparente(Material m)
        {
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>Material para partículas (lluvia, polvo, salpicaduras) con un punto suave como textura.</summary>
        public static Material MatParticula(Color c)
        {
            var m = new Material(Particulas != null ? Particulas : Lit) { name = "particula" };
            m.SetColor("_BaseColor", c);
            m.SetTexture("_BaseMap", PuntoSuave());
            HacerTransparente(m);
            return m;
        }

        static Texture2D PuntoSuave()
        {
            if (puntoSuave != null) return puntoSuave;
            const int n = 32;
            puntoSuave = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    puntoSuave.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d * d)));
                }
            puntoSuave.Apply();
            return puntoSuave;
        }

        // ------------------------------------------------------------------ figuras
        public static Transform Vacio(string nombre, Transform padre, Vector3 posLocal = default)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            t.localPosition = posLocal;
            return t;
        }

        public static GameObject Prim(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Material m,
            Quaternion? rot = null, string nombre = null, bool sombras = true)
        {
            var go = GameObject.CreatePrimitive(tipo);
            Object.Destroy(go.GetComponent<Collider>());  // el escenario es decorativo: nada choca
            if (nombre != null) go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = escala;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Caja(Transform p, Vector3 pos, Vector3 esc, Material m, Quaternion? rot = null, string n = null, bool sombras = true)
            => Prim(PrimitiveType.Cube, p, pos, esc, m, rot, n, sombras);

        public static GameObject Cilindro(Transform p, Vector3 pos, Vector3 esc, Material m, Quaternion? rot = null, string n = null, bool sombras = true)
            => Prim(PrimitiveType.Cylinder, p, pos, esc, m, rot, n, sombras);

        public static GameObject Esfera(Transform p, Vector3 pos, Vector3 esc, Material m, Quaternion? rot = null, string n = null, bool sombras = true)
            => Prim(PrimitiveType.Sphere, p, pos, esc, m, rot, n, sombras);

        public static GameObject Capsula(Transform p, Vector3 pos, Vector3 esc, Material m, Quaternion? rot = null, string n = null, bool sombras = true)
            => Prim(PrimitiveType.Capsule, p, pos, esc, m, rot, n, sombras);

        /// <summary>Caja entre dos puntos en el piso (para bardas, líneas y banquetas).</summary>
        public static GameObject Tramo(Transform p, Vector3 a, Vector3 b, float alto, float grueso, Material m, float y0 = 0)
        {
            var d = b - a;
            d.y = 0;
            var centro = (a + b) / 2;
            centro.y = y0 + alto / 2;
            return Caja(p, centro, new Vector3(grueso, alto, d.magnitude), m, Quaternion.LookRotation(d.normalized));
        }

        /// <summary>Texto 3D (letreros). Usa la fuente por defecto de TextMeshPro.</summary>
        public static TextMeshPro Letrero(Transform p, string texto, Vector3 pos, Quaternion rot, float tam, Color color, float ancho = 6)
        {
            var go = new GameObject("Letrero");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var t = go.AddComponent<TextMeshPro>();
            t.text = texto;
            t.fontSize = tam;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(ancho, 1.5f);
            t.fontStyle = FontStyles.Bold;
            return t;
        }
    }
}
