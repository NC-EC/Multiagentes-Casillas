// Piezas de interfaz (uGUI + TextMeshPro) armadas por código: paneles redondeados, textos, botones,
// deslizadores y gráficas. Así la escena no depende de prefabs ni de sprites importados.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Casilla.Sim3D
{
    public static class UIKit
    {
        public static readonly Color Fondo = new(0.07f, 0.08f, 0.11f, 0.86f);
        public static readonly Color Tarjeta = new(1f, 1f, 1f, 0.06f);
        public static readonly Color Linea = new(1f, 1f, 1f, 0.1f);
        public static readonly Color Texto1 = new(0.95f, 0.96f, 0.98f);
        public static readonly Color Texto2 = new(0.66f, 0.69f, 0.75f);
        public static readonly Color Acento = Formas.Hex("#E2368A");
        public static readonly Color FondoBoton = new(1f, 1f, 1f, 0.09f);

        static Sprite redondo, circulo;

        /// <summary>Sprite de rectángulo redondeado con bordes de 9 partes (se genera una vez).</summary>
        public static Sprite Redondo
        {
            get
            {
                if (redondo != null) return redondo;
                const int n = 48, r = 14;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                    }
                tex.Apply();
                redondo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return redondo;
            }
        }

        public static Sprite Circulo
        {
            get
            {
                if (circulo != null) return circulo;
                const int n = 32;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d)));
                    }
                tex.Apply();
                circulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return circulo;
            }
        }

        // ------------------------------------------------------------------ básicos
        public static RectTransform Nodo(string nombre, Transform padre)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Ancla un RectTransform: ancla y pivote iguales, posición y tamaño en pixeles de referencia (1920x1080).</summary>
        public static RectTransform Ubicar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
            return rt;
        }

        public static RectTransform Estirar(RectTransform rt, float izq = 0, float der = 0, float arr = 0, float aba = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(izq, aba);
            rt.offsetMax = new Vector2(-der, -arr);
            return rt;
        }

        public static Image Panel(Transform padre, Color color, string nombre = "Panel", bool redondeado = true)
        {
            var rt = Nodo(nombre, padre);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (redondeado) { img.sprite = Redondo; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.4f; }
            return img;
        }

        public static TextMeshProUGUI Texto(Transform padre, string texto, float tam, Color color,
            TextAlignmentOptions alin = TextAlignmentOptions.Left, FontStyles estilo = FontStyles.Normal)
        {
            var rt = Nodo("Texto", padre);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = texto;
            t.fontSize = tam;
            t.color = color;
            t.alignment = alin;
            t.fontStyle = estilo;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>El texto se reduce (hasta 9 pt) si no cabe en su caja.</summary>
        public static void AutoTam(TextMeshProUGUI t, float max)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = max;
            t.fontSizeMin = 9;
        }

        public static LayoutElement Tam(Component c, float alto = -1, float ancho = -1, float flexAncho = -1, float flexAlto = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (alto >= 0) { le.preferredHeight = alto; le.minHeight = alto; }
            if (ancho >= 0) { le.preferredWidth = ancho; le.minWidth = ancho; }
            if (flexAncho >= 0) le.flexibleWidth = flexAncho;
            if (flexAlto >= 0) le.flexibleHeight = flexAlto;
            return le;
        }

        public static VerticalLayoutGroup Vertical(Component c, int pad = 0, float esp = 4, bool controlarAlto = true)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = esp;
            v.childControlWidth = true;
            v.childControlHeight = controlarAlto;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup Horizontal(Component c, int pad = 0, float esp = 4)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(pad, pad, pad, pad);
            h.spacing = esp;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleLeft;
            return h;
        }

        public static RectTransform Fila(Transform padre, float alto, float esp = 6)
        {
            var rt = Nodo("Fila", padre);
            Horizontal(rt, 0, esp);
            Tam(rt, alto);
            return rt;
        }

        public static Button Boton(Transform padre, string etiqueta, Action alClic, float tam = 15, Color? color = null)
        {
            var img = Panel(padre, color ?? FondoBoton, "Boton");
            var b = img.gameObject.AddComponent<Button>();
            var cols = b.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            cols.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cols.colorMultiplier = 1.4f;
            b.colors = cols;
            b.targetGraphic = img;
            var t = Texto(img.transform, etiqueta, tam, Texto1, TextAlignmentOptions.Center, FontStyles.Bold);
            AutoTam(t, tam);
            Estirar(t.rectTransform, 6, 6);
            b.onClick.AddListener(() => alClic?.Invoke());
            return b;
        }

        public static void Etiqueta(Button b, string texto) => b.GetComponentInChildren<TextMeshProUGUI>().text = texto;
        public static void ColorBoton(Button b, Color c) => b.GetComponent<Image>().color = c;

        public static Slider Deslizador(Transform padre, float min, float max, float valor, bool entero, Action<float> alCambiar)
        {
            var rt = Nodo("Deslizador", padre);
            var s = rt.gameObject.AddComponent<Slider>();
            var fondo = Panel(rt, new Color(1, 1, 1, 0.12f), "Fondo");
            var fr = fondo.rectTransform;
            fr.anchorMin = new Vector2(0, 0.5f); fr.anchorMax = new Vector2(1, 0.5f);
            fr.sizeDelta = new Vector2(0, 6);
            var area = Nodo("Relleno", rt);
            area.anchorMin = new Vector2(0, 0.5f); area.anchorMax = new Vector2(1, 0.5f);
            area.sizeDelta = new Vector2(-12, 6);
            var relleno = Panel(area, Acento, "Barra");
            relleno.rectTransform.sizeDelta = new Vector2(12, 0);
            var zona = Nodo("Zona", rt);
            Estirar(zona, 8, 8);
            var perilla = Nodo("Perilla", zona);
            var pi = perilla.gameObject.AddComponent<Image>();
            pi.sprite = Circulo;
            pi.color = Color.white;
            perilla.sizeDelta = new Vector2(16, 16);
            s.fillRect = relleno.rectTransform;
            s.handleRect = perilla;
            s.targetGraphic = pi;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.wholeNumbers = entero;
            s.value = valor;
            s.onValueChanged.AddListener(v => alCambiar?.Invoke(v));
            return s;
        }

        /// <summary>Lista con scroll vertical: devuelve el contenido donde se agregan renglones.</summary>
        public static RectTransform Desplazable(Transform padre, out ScrollRect scroll)
        {
            var vista = Nodo("Vista", padre);
            vista.gameObject.AddComponent<RectMask2D>();
            var img = vista.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.001f);
            var contenido = Nodo("Contenido", vista);
            contenido.anchorMin = new Vector2(0, 1);
            contenido.anchorMax = new Vector2(1, 1);
            contenido.pivot = new Vector2(0.5f, 1);
            contenido.sizeDelta = Vector2.zero;
            Vertical(contenido, 0, 6);
            var fit = contenido.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = vista.gameObject.AddComponent<ScrollRect>();
            scroll.content = contenido;
            scroll.viewport = vista;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return contenido;
        }

        public static Image Barra(Transform padre, Color fondo, Color frente, out Image relleno, float alto = 8)
        {
            var f = Panel(padre, fondo, "BarraFondo");
            Tam(f, alto);
            relleno = Panel(f.transform, frente, "BarraRelleno");
            var rt = relleno.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return f;
        }

        public static void Llenar(Image relleno, float fraccion)
        {
            relleno.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraccion), 1);
        }
    }

    // ====================================================================== gráfica
    /// <summary>Gráfica de líneas, áreas y barras dibujada con la malla de un Graphic de uGUI.</summary>
    public class Grafica : MaskableGraphic
    {
        public class Serie
        {
            public string nombre;
            public Color color;
            public readonly List<float> y = new();
            public bool barras, area, punteada;
            public float grosor = 2.2f;
            public int desfase;          // empieza en este índice del eje x
        }

        public readonly List<Serie> series = new();
        public int n = 2;                // número de posiciones en el eje x
        public float yMax = 1;
        public int guias = 4;
        public int marcaX = -1;          // línea vertical (p. ej. "ahora")

        public void Refrescar() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            if (r.width <= 0 || r.height <= 0) return;
            float Y(float v) => r.yMin + Mathf.Clamp01(v / Mathf.Max(yMax, 1e-6f)) * r.height;
            float X(float i) => r.xMin + (n <= 1 ? 0 : i / (n - 1)) * r.width;
            float anchoBarra = r.width / Mathf.Max(n, 1) * 0.72f;

            for (int g = 0; g <= guias; g++)
            {
                float y = r.yMin + r.height * g / guias;
                Segmento(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), g == 0 ? 1.4f : 1f, new Color(1, 1, 1, g == 0 ? 0.25f : 0.07f));
            }
            if (marcaX >= 0 && marcaX < n)
                Segmento(vh, new Vector2(X(marcaX), r.yMin), new Vector2(X(marcaX), r.yMax), 1.2f, new Color(1, 1, 1, 0.25f));

            foreach (var s in series)
            {
                if (s.barras)
                {
                    float bx = r.width / Mathf.Max(n, 1);
                    for (int i = 0; i < s.y.Count; i++)
                    {
                        if (s.y[i] < 0) continue;
                        float cx = r.xMin + (i + s.desfase + 0.5f) * bx;
                        Rect4(vh, new Vector2(cx - anchoBarra / 2, r.yMin), new Vector2(cx + anchoBarra / 2, Y(s.y[i])), s.color);
                    }
                    continue;
                }
                bool barrasPresentes = series.Exists(o => o.barras);
                float Xs(int i) => barrasPresentes ? r.xMin + (i + s.desfase + 0.5f) * r.width / Mathf.Max(n, 1) : X(i + s.desfase);
                if (s.area)
                {
                    var ca = s.color; ca.a *= 0.18f;
                    for (int i = 1; i < s.y.Count; i++)
                    {
                        if (s.y[i] < 0 || s.y[i - 1] < 0) continue;
                        Trapecio(vh, Xs(i - 1), Y(s.y[i - 1]), Xs(i), Y(s.y[i]), r.yMin, ca);
                    }
                }
                for (int i = 1; i < s.y.Count; i++)
                {
                    if (s.y[i] < 0 || s.y[i - 1] < 0) continue;
                    if (s.punteada && i % 2 == 0) continue;
                    Segmento(vh, new Vector2(Xs(i - 1), Y(s.y[i - 1])), new Vector2(Xs(i), Y(s.y[i])), s.grosor, s.color);
                }
                if (s.y.Count > 0 && s.y[^1] >= 0 && !s.punteada)  // punto al final
                {
                    var p = new Vector2(Xs(s.y.Count - 1), Y(s.y[^1]));
                    Rect4(vh, p - Vector2.one * 3, p + Vector2.one * 3, s.color);
                }
            }
        }

        static void Segmento(VertexHelper vh, Vector2 a, Vector2 b, float grosor, Color c)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            var nrm = new Vector2(-d.y, d.x).normalized * grosor / 2;
            int i = vh.currentVertCount;
            vh.AddVert(a - nrm, c, Vector4.zero);
            vh.AddVert(a + nrm, c, Vector4.zero);
            vh.AddVert(b + nrm, c, Vector4.zero);
            vh.AddVert(b - nrm, c, Vector4.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        static void Rect4(VertexHelper vh, Vector2 min, Vector2 max, Color c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector2(min.x, min.y), c, Vector4.zero);
            vh.AddVert(new Vector2(min.x, max.y), c, Vector4.zero);
            vh.AddVert(new Vector2(max.x, max.y), c, Vector4.zero);
            vh.AddVert(new Vector2(max.x, min.y), c, Vector4.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        static void Trapecio(VertexHelper vh, float x0, float y0, float x1, float y1, float baseY, Color c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector2(x0, baseY), c, Vector4.zero);
            vh.AddVert(new Vector2(x0, y0), c, Vector4.zero);
            vh.AddVert(new Vector2(x1, y1), c, Vector4.zero);
            vh.AddVert(new Vector2(x1, baseY), c, Vector4.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
