// Interfaz de la simulación: reloj, fase y clima arriba; indicadores y resultados a la izquierda;
// gráficas (votos, fila y pronósticos de series de tiempo) y bitácora a la derecha; controles de
// cámara abajo; panel de parámetros para cambiar las probabilidades de los eventos y reiniciar.
using System.Collections.Generic;
using System.Text;
using Casilla.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Casilla.Sim3D
{
    public class InterfazSim : MonoBehaviour
    {
        SimClient sim;
        AgentesVista vista;
        CamaraOrbital camara;
        Clima3D clima;

        Canvas canvas;
        CanvasScaler escalador;
        RectTransform raiz;
        GameObject ayuda;

        // barra superior
        TextMeshProUGUI tReloj, tFase, tEtapa;
        Image chipFase;
        RectTransform chipsClima;
        Button bPausa;
        readonly List<(Button b, float v)> bVelocidad = new();

        // indicadores y resultados
        readonly Dictionary<string, TextMeshProUGUI> kpi = new();
        Image barraParticipacion;
        TextMeshProUGUI tParticipacion, tPrep;
        RectTransform listaVotos;
        readonly Dictionary<string, (Image relleno, TextMeshProUGUI num)> filasVoto = new();

        // gráficas
        Grafica grafica;
        TextMeshProUGUI[] ejeY = new TextMeshProUGUI[3];
        TextMeshProUGUI ejeX0, ejeX1, tTituloGrafica, tTabla, tProyeccion;
        RectTransform leyenda, bloquePronostico;
        readonly Button[] bPestanas = new Button[3];
        int pestana;
        SeriesDTO series;
        float siguienteSerie;
        string leyendaClave = "";

        // bitácora
        readonly List<(Image punto, TextMeshProUGUI hora, TextMeshProUGUI texto)> renglones = new();
        readonly List<EventoDTO> eventos = new();

        // aviso, conexión, inspector, parámetros, resumen
        Image aviso;
        TextMeshProUGUI tAviso;
        float avisoHasta;
        string motivoSuspension = "";
        GameObject sinConexion;
        GameObject inspector;
        TextMeshProUGUI tInspector;
        Persona seleccion;
        Transform anillo;
        Button bSeguir, bTecho;
        GameObject panelParam;
        RectTransform listaParam;
        TextMeshProUGUI tSemilla;
        int semilla;
        readonly Dictionary<string, (Slider s, TextMeshProUGUI t, ParametroDTO p)> sliders = new();
        GameObject resumen;
        TextMeshProUGUI tResumen;
        bool resumenMostrado;

        static readonly string[] Metodos = { "tendencia", "promedio_simple", "promedio_movil", "suavizacion" };
        static readonly string[] NombresMetodo = { "Tendencia", "Prom. simple", "Prom. móvil", "Suavización" };
        static readonly Color[] ColoresMetodo = { Formas.Hex("#F5B841"), Formas.Hex("#4FA3E0"), Formas.Hex("#46B977"), Formas.Hex("#E25FA0") };

        // ================================================================== construcción
        public void Iniciar(SimClient s, AgentesVista v, CamaraOrbital c, Clima3D cl)
        {
            sim = s; vista = v; camara = c; clima = cl;
            semilla = sim.semilla;
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            var go = new GameObject("Interfaz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var esc = go.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            esc.referenceResolution = new Vector2(1920, 1080);
            esc.matchWidthOrHeight = 0.5f;
            escalador = esc;
            raiz = (RectTransform)go.transform;

            BarraSuperior();
            PanelIzquierdo();
            PanelDerecho();
            BarraInferior();
            Aviso();
            Inspector();
            PanelParametros();
            Resumen();
            SinConexion();
            Ayuda();

            sim.AlRecibirEstado += Pintar;
            sim.AlOcurrirEvento += AlEvento;
            sim.AlReiniciar += AlReiniciar;
            camara.AlSeleccionar += Seleccionar;
            CargarParametros(false);
        }

        void OnDestroy()
        {
            if (sim == null) return;
            sim.AlRecibirEstado -= Pintar;
            sim.AlOcurrirEvento -= AlEvento;
            sim.AlReiniciar -= AlReiniciar;
        }

        RectTransform Contenedor(Vector2 ancla, Vector2 pos, Vector2 tam, string nombre)
        {
            var p = UIKit.Panel(raiz, UIKit.Fondo, nombre);
            UIKit.Ubicar(p.rectTransform, ancla, pos, tam);
            return p.rectTransform;
        }

        TextMeshProUGUI Titulo(Transform padre, string texto)
        {
            var t = UIKit.Texto(padre, texto.ToUpper(), 12.5f, UIKit.Texto2, TextAlignmentOptions.Left, FontStyles.Bold);
            t.characterSpacing = 6;
            UIKit.Tam(t, 20);
            return t;
        }

        void BarraSuperior()
        {
            var barra = UIKit.Panel(raiz, UIKit.Fondo, "BarraSuperior").rectTransform;
            barra.anchorMin = new Vector2(0, 1); barra.anchorMax = new Vector2(1, 1); barra.pivot = new Vector2(0.5f, 1);
            barra.anchoredPosition = new Vector2(0, -12);
            barra.sizeDelta = new Vector2(-24, 70);
            var h = UIKit.Horizontal(barra, 14, 12);

            var titulo = UIKit.Nodo("Titulo", barra);
            UIKit.Vertical(titulo, 0, 0);
            UIKit.Tam(titulo, ancho: 340);
            UIKit.Tam(UIKit.Texto(titulo, "Casilla Básica · Sección 3021", 21, UIKit.Texto1, TextAlignmentOptions.Left, FontStyles.Bold), 26);
            UIKit.Tam(UIKit.Texto(titulo, "Simulación multiagente de la jornada electoral", 13, UIKit.Texto2), 18);

            UIKit.Tam(UIKit.Nodo("Espacio", barra), flexAncho: 1);

            var reloj = UIKit.Nodo("Reloj", barra);
            UIKit.Vertical(reloj, 0, -2);
            UIKit.Tam(reloj, ancho: 150);
            tReloj = UIKit.Texto(reloj, "--:--", 36, UIKit.Texto1, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Tam(tReloj, 40);
            tEtapa = UIKit.Texto(reloj, "", 12, UIKit.Texto2, TextAlignmentOptions.Center);
            UIKit.Tam(tEtapa, 14);

            chipFase = UIKit.Panel(barra, Color.gray, "ChipFase");
            UIKit.Tam(chipFase, ancho: 240);
            tFase = UIKit.Texto(chipFase.transform, "Conectando...", 17, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.AutoTam(tFase, 17);
            UIKit.Estirar(tFase.rectTransform, 8, 8, 2, 2);

            chipsClima = UIKit.Nodo("Clima", barra);
            UIKit.Horizontal(chipsClima, 0, 6).padding = new RectOffset(0, 0, 7, 7);
            UIKit.Tam(chipsClima, ancho: 300);

            UIKit.Tam(UIKit.Nodo("Espacio", barra), flexAncho: 1);

            bPausa = UIKit.Boton(barra, "Pausa", AlternarPausa, 15);
            UIKit.Tam(bPausa, ancho: 86);
            foreach (var vel in new[] { 5f, 10f, 30f, 60f, 120f, 300f, 600f })
            {
                float v = vel;
                var b = UIKit.Boton(barra, $"x{vel}", () => { sim.velocidad = v; MarcarVelocidad(); }, 14);
                UIKit.Tam(b, ancho: 56);
                bVelocidad.Add((b, vel));
            }
            MarcarVelocidad();
            var bp = UIKit.Boton(barra, "Parámetros", () => panelParam.SetActive(!panelParam.activeSelf), 15, UIKit.Acento);
            UIKit.Tam(bp, ancho: 128);
        }

        void PanelIzquierdo()
        {
            var p = Contenedor(new Vector2(0, 1), new Vector2(12, -94), new Vector2(340, 770), "Indicadores");
            UIKit.Vertical(p, 16, 8);
            Titulo(p, "Indicadores");

            var fila0 = UIKit.Fila(p, 84, 8);
            var cVot = Tarjeta(fila0, "votaron", "Votaron", 30);
            var cPart = UIKit.Panel(fila0, UIKit.Tarjeta, "Participacion");
            UIKit.Tam(cPart, flexAncho: 1);
            UIKit.Vertical(cPart, 10, 3);
            UIKit.Tam(UIKit.Texto(cPart.transform, "Participación", 12.5f, UIKit.Texto2), 16);
            tParticipacion = UIKit.Texto(cPart.transform, "0.0 %", 26, UIKit.Texto1, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Tam(tParticipacion, 30);
            UIKit.Barra(cPart.transform, new Color(1, 1, 1, 0.1f), UIKit.Acento, out barraParticipacion, 7);

            foreach (var par in new[] { ("en_fila", "En fila", "espera", "Espera prom."), ("abandonos", "Abandonaron", "p95", "Espera p95"),
                                        ("no_regresaron", "No regresaron", "no_en_lista", "No en la lista"), ("desmayos", "Desmayos", "incidentes", "Incidentes") })
            {
                var f = UIKit.Fila(p, 62, 8);
                Tarjeta(f, par.Item1, par.Item2, 22);
                Tarjeta(f, par.Item3, par.Item4, 22);
            }
            var fr = UIKit.Fila(p, 62, 8);
            Tarjeta(fr, "perdidos", "Votos perdidos (robo)", 22);

            UIKit.Tam(UIKit.Nodo("Separador", p), 6);
            Titulo(p, "Votos en la urna");
            listaVotos = UIKit.Nodo("Votos", p);
            UIKit.Vertical(listaVotos, 0, 6);
            UIKit.Tam(listaVotos, 170);
            tPrep = UIKit.Texto(p, "PREP: pendiente", 13.5f, UIKit.Texto2);
            UIKit.Tam(tPrep, 20);
        }

        TextMeshProUGUI Tarjeta(Transform fila, string clave, string etiqueta, float tam)
        {
            var c = UIKit.Panel(fila, UIKit.Tarjeta, etiqueta);
            UIKit.Tam(c, flexAncho: 1);
            UIKit.Vertical(c, 10, 1);
            var et = UIKit.Texto(c.transform, etiqueta, 12.5f, UIKit.Texto2);
            UIKit.AutoTam(et, 12.5f);
            UIKit.Tam(et, 16);
            var v = UIKit.Texto(c.transform, "0", tam, UIKit.Texto1, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Tam(v, tam + 6);
            kpi[clave] = v;
            return v;
        }

        void PanelDerecho()
        {
            var p = Contenedor(new Vector2(1, 1), new Vector2(-12, -94), new Vector2(500, 974), "Estadisticas");
            UIKit.Vertical(p, 16, 8);
            Titulo(p, "Series de tiempo");
            var pest = UIKit.Fila(p, 32, 6);
            string[] nombres = { "Votos acumulados", "Personas en fila", "Pronóstico" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                bPestanas[i] = UIKit.Boton(pest, nombres[i], () => { pestana = k; MarcarPestanas(); Graficar(); }, 13.5f);
                UIKit.Tam(bPestanas[i], flexAncho: 1);
            }
            MarcarPestanas();
            tTituloGrafica = UIKit.Texto(p, "", 13, UIKit.Texto2);
            UIKit.Tam(tTituloGrafica, 18);

            // área de la gráfica con eje y a la izquierda y eje x abajo
            var area = UIKit.Nodo("Grafica", p);
            UIKit.Tam(area, 250);
            var g = UIKit.Nodo("Lienzo", area);
            UIKit.Estirar(g, 40, 6, 6, 22);
            grafica = g.gameObject.AddComponent<Grafica>();
            grafica.raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                ejeY[i] = UIKit.Texto(area, "", 11.5f, UIKit.Texto2, TextAlignmentOptions.Right);
                var rt = ejeY[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 0);
                rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(36, 14);
            }
            ejeX0 = UIKit.Texto(area, "", 11.5f, UIKit.Texto2);
            UIKit.Ubicar(ejeX0.rectTransform, new Vector2(0, 0), new Vector2(40, 2), new Vector2(80, 16));
            ejeX1 = UIKit.Texto(area, "", 11.5f, UIKit.Texto2, TextAlignmentOptions.Right);
            UIKit.Ubicar(ejeX1.rectTransform, new Vector2(1, 0), new Vector2(-6, 2), new Vector2(80, 16));

            leyenda = UIKit.Nodo("Leyenda", p);
            var hl = UIKit.Horizontal(leyenda, 0, 12);
            hl.childForceExpandHeight = false;
            UIKit.Tam(leyenda, 20);

            bloquePronostico = UIKit.Nodo("Pronostico", p);
            UIKit.Vertical(bloquePronostico, 0, 4);
            UIKit.Tam(bloquePronostico, 150);
            tTabla = UIKit.Texto(bloquePronostico, "", 13.5f, UIKit.Texto1);
            tTabla.richText = true;
            UIKit.Tam(tTabla, 100);
            tProyeccion = UIKit.Texto(bloquePronostico, "", 13.5f, UIKit.Texto1, TextAlignmentOptions.Left, FontStyles.Bold);
            tProyeccion.textWrappingMode = TextWrappingModes.Normal;
            tProyeccion.richText = true;
            UIKit.Tam(tProyeccion, 40);

            UIKit.Tam(UIKit.Nodo("Separador", p), 4);
            Titulo(p, "Bitácora de la jornada");
            var bit = UIKit.Nodo("Bitacora", p);
            UIKit.Vertical(bit, 0, 3);
            UIKit.Tam(bit, flexAlto: 1);
            for (int i = 0; i < 14; i++)
            {
                var f = UIKit.Fila(bit, 21, 8);
                var punto = UIKit.Panel(f, Color.clear, "Punto");
                punto.sprite = UIKit.Circulo;
                punto.type = Image.Type.Simple;
                punto.preserveAspect = true;
                UIKit.Tam(punto, ancho: 9);
                var hora = UIKit.Texto(f, "", 13, UIKit.Texto2, TextAlignmentOptions.Left, FontStyles.Bold);
                UIKit.Tam(hora, ancho: 44);
                var txt = UIKit.Texto(f, "", 13, UIKit.Texto1);
                txt.overflowMode = TextOverflowModes.Ellipsis;
                txt.verticalAlignment = VerticalAlignmentOptions.Middle;
                UIKit.Tam(txt, flexAncho: 1);
                renglones.Add((punto, hora, txt));
            }
        }

        void BarraInferior()
        {
            var p = Contenedor(new Vector2(0.5f, 0), new Vector2(-90, 12), new Vector2(870, 50), "Camara");
            UIKit.Horizontal(p, 8, 6);
            var l = UIKit.Texto(p, "Vista", 13, UIKit.Texto2, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Tam(l, ancho: 46);
            for (int i = 0; i < CamaraOrbital.Vistas.Length; i++)
            {
                int k = i;
                UIKit.Tam(UIKit.Boton(p, $"{i + 1} {CamaraOrbital.Vistas[i].nombre}", () => camara.IrAVista(k), 14), ancho: 104);
            }
            bTecho = UIKit.Boton(p, "Techo: auto", CambiarTecho, 14);
            UIKit.Tam(bTecho, ancho: 120);
            bSeguir = UIKit.Boton(p, "Seguir", AlternarSeguir, 14);
            UIKit.Tam(bSeguir, ancho: 84);
            UIKit.Tam(UIKit.Boton(p, "? Controles", () => ayuda.SetActive(!ayuda.activeSelf), 14), ancho: 120);
        }

        void Aviso()
        {
            aviso = UIKit.Panel(raiz, new Color(0.85f, 0.2f, 0.3f, 0.92f), "Aviso");
            UIKit.Ubicar(aviso.rectTransform, new Vector2(0.5f, 1), new Vector2(-90, -96), new Vector2(720, 60));
            tAviso = UIKit.Texto(aviso.transform, "", 20, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            tAviso.textWrappingMode = TextWrappingModes.Normal;
            tAviso.richText = true;
            UIKit.Estirar(tAviso.rectTransform, 16, 16, 4, 4);
            aviso.gameObject.SetActive(false);
        }

        void SinConexion()
        {
            var p = UIKit.Panel(raiz, new Color(0.6f, 0.1f, 0.12f, 0.95f), "SinConexion");
            UIKit.Ubicar(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-90, 0), new Vector2(760, 120));
            var t = UIKit.Texto(p.transform, "<b>Sin conexión con el cerebro en Python</b>\n<size=80%>En una terminal:  cd brain  →  uvicorn server:app --port 8000\nLa simulación arranca sola en cuanto el servidor responde.</size>",
                19, Color.white, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Estirar(t.rectTransform, 12, 12, 8, 8);
            sinConexion = p.gameObject;
            sinConexion.SetActive(false);
        }

        void Ayuda()
        {
            var p = Contenedor(new Vector2(0.5f, 0), new Vector2(-90, 72), new Vector2(560, 250), "Ayuda");
            var t = UIKit.Texto(p, "<b>Controles</b>\n" +
                "Clic en una persona: ver sus datos · <b>F</b> seguirla\n" +
                "Botón derecho + arrastrar: girar la cámara\n" +
                "Rueda: acercar / alejar · Botón central o Shift + clic: mover\n" +
                "<b>W A S D</b> o flechas: mover · <b>Q / E</b>: girar\n" +
                "<b>1-4</b> vistas · <b>T</b> techo · <b>Espacio</b> pausa\n" +
                "<b>P</b> parámetros · <b>H</b> ocultar la interfaz · <b>Esc</b> cerrar", 15, UIKit.Texto1);
            t.richText = true;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.lineSpacing = 12;
            UIKit.Estirar(t.rectTransform, 18, 18, 14, 14);
            ayuda = p.gameObject;
            ayuda.SetActive(false);
        }

        void Inspector()
        {
            var p = Contenedor(new Vector2(0, 0), new Vector2(12, 12), new Vector2(340, 176), "Inspector");
            tInspector = UIKit.Texto(p, "", 14, UIKit.Texto1);
            tInspector.textWrappingMode = TextWrappingModes.Normal;
            tInspector.richText = true;
            tInspector.alignment = TextAlignmentOptions.TopLeft;
            UIKit.Estirar(tInspector.rectTransform, 16, 16, 12, 12);
            inspector = p.gameObject;
            inspector.SetActive(false);
            // anillo bajo la persona seleccionada
            anillo = Formas.Cilindro(transform, Vector3.zero, new Vector3(0.9f, 0.01f, 0.9f), Formas.MatEmisivo(UIKit.Acento, UIKit.Acento * 2.5f), sombras: false).transform;
            anillo.gameObject.SetActive(false);
        }

        void PanelParametros()
        {
            var p = Contenedor(new Vector2(0, 1), new Vector2(364, -94), new Vector2(460, 880), "Parametros");
            UIKit.Vertical(p, 16, 8);
            var cab = UIKit.Fila(p, 28);
            UIKit.Tam(UIKit.Texto(cab, "Parámetros de la jornada", 19, UIKit.Texto1, TextAlignmentOptions.Left, FontStyles.Bold), flexAncho: 1);
            UIKit.Tam(UIKit.Boton(cab, "×", () => panelParam.SetActive(false), 20), ancho: 32);
            var nota = UIKit.Texto(p, "Probabilidades por jornada. Se aplican al reiniciar: la misma semilla con los mismos valores repite la jornada.", 12.5f, UIKit.Texto2);
            nota.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Tam(nota, 34);

            var fs = UIKit.Fila(p, 32, 6);
            UIKit.Tam(UIKit.Texto(fs, "Semilla", 14, UIKit.Texto1, TextAlignmentOptions.Left, FontStyles.Bold), ancho: 70);
            UIKit.Tam(UIKit.Boton(fs, "−", () => CambiarSemilla(semilla - 1), 18), ancho: 34);
            tSemilla = UIKit.Texto(fs, semilla.ToString(), 17, UIKit.Texto1, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Tam(tSemilla, ancho: 70);
            UIKit.Tam(UIKit.Boton(fs, "+", () => CambiarSemilla(semilla + 1), 18), ancho: 34);
            UIKit.Tam(UIKit.Boton(fs, "Al azar", () => CambiarSemilla(Random.Range(1, 9999)), 14), ancho: 90);

            var cont = UIKit.Nodo("Lista", p);
            UIKit.Tam(cont, flexAlto: 1);
            listaParam = UIKit.Desplazable(cont, out _);
            UIKit.Estirar((RectTransform)listaParam.parent);

            var pie = UIKit.Fila(p, 40, 8);
            UIKit.Tam(UIKit.Boton(pie, "Valores del archivo", () => CargarParametros(true), 14), flexAncho: 1);
            UIKit.Tam(UIKit.Boton(pie, "Aplicar y reiniciar", AplicarYReiniciar, 15, UIKit.Acento), flexAncho: 1);
            panelParam = p.gameObject;
            panelParam.SetActive(false);
        }

        void Resumen()
        {
            var p = UIKit.Panel(raiz, new Color(0.06f, 0.07f, 0.1f, 0.96f), "Resumen");
            UIKit.Ubicar(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-90, 10), new Vector2(560, 560));
            UIKit.Vertical(p.rectTransform, 22, 10);
            tResumen = UIKit.Texto(p.transform, "", 15, UIKit.Texto1);
            tResumen.textWrappingMode = TextWrappingModes.Normal;
            tResumen.richText = true;
            tResumen.alignment = TextAlignmentOptions.TopLeft;
            UIKit.Tam(tResumen, flexAlto: 1);
            var pie = UIKit.Fila(p.transform, 42, 10);
            UIKit.Tam(UIKit.Boton(pie, "Cerrar", () => resumen.SetActive(false), 15), flexAncho: 1);
            UIKit.Tam(UIKit.Boton(pie, "Nueva jornada (otra semilla)", () => { CambiarSemilla(semilla + 1); AplicarYReiniciar(); }, 15, UIKit.Acento), flexAncho: 1.6f);
            resumen = p.gameObject;
            resumen.SetActive(false);
        }

        // ================================================================== datos
        void Pintar(EstadoSim e)
        {
            if (e == null || e.kpi == null) return;
            tReloj.text = string.IsNullOrEmpty(e.hora) ? "--:--" : e.hora.Substring(0, 5);
            tFase.text = Textos.Fase(e.fase);
            chipFase.color = Textos.ColorFase(e.fase);
            tEtapa.text = e.fase == "ESCRUTINIO" ? Textos.Etapa(e.etapa) : e.fase == "SUSPENDIDA" ? Motivo(e.motivo_suspension) : "";
            ChipsClima(e.clima);

            var k = e.kpi;
            kpi["votaron"].text = $"{k.votaron}<size=55%><color=#A8AFBF> / {k.lista_nominal}</color></size>";
            kpi["en_fila"].text = k.en_fila.ToString();
            kpi["espera"].text = $"{k.espera_promedio_min:0.0}<size=60%> min</size>";
            kpi["abandonos"].text = k.abandonos.ToString();
            kpi["p95"].text = $"{k.espera_p95_min:0.0}<size=60%> min</size>";
            kpi["no_regresaron"].text = k.no_regresaron.ToString();
            kpi["no_en_lista"].text = k.no_en_lista.ToString();
            kpi["desmayos"].text = k.desmayos.ToString();
            kpi["incidentes"].text = k.incidentes.ToString();
            kpi["perdidos"].text = k.votos_perdidos_robo.ToString();
            kpi["perdidos"].color = k.votos_perdidos_robo > 0 ? Formas.Hex("#FF7A7A") : UIKit.Texto1;
            tParticipacion.text = $"{k.participacion * 100:0.0} %";
            UIKit.Llenar(barraParticipacion, k.participacion / 0.8f);  // la barra llena = 80 %
            Votos(k);
            tPrep.text = k.prep_transmitido ? "<color=#46B977>PREP: acta transmitida</color>" : e.fase == "PREP" ? "PREP: transmitiendo..." : "PREP: pendiente";

            // aviso fijo mientras la casilla está suspendida
            if (Time.unscaledTime > avisoHasta)
            {
                bool susp = e.fase == "SUSPENDIDA";
                aviso.gameObject.SetActive(susp);
                if (susp)
                {
                    aviso.color = new Color(0.8f, 0.18f, 0.24f, 0.92f);
                    tAviso.text = $"CASILLA SUSPENDIDA<size=70%>  ·  {Motivo(e.motivo_suspension)}</size>";
                }
            }
            if (e.fase == "TERMINADA" && !resumenMostrado)
            {
                resumenMostrado = true;
                sim.Get("/resultados", MostrarResumen);
            }
            if (seleccion != null) Inspeccionar();
        }

        static string Motivo(string m) => m switch { "SISMO" => "por sismo", "ROBO" => "por robo de urnas", "INUNDACION" => "por inundación", _ => "" };

        void ChipsClima(ClimaDTO c)
        {
            var lista = new List<(string, Color)>();
            if (c != null)
            {
                if (c.lluvia == "fuerte") lista.Add(("Lluvia fuerte", Formas.Hex("#2F6FB3")));
                else if (c.lluvia == "ligera") lista.Add(("Lluvia ligera", Formas.Hex("#4F8FC9")));
                if (c.tormenta) lista.Add(("Tormenta", Formas.Hex("#6C4FC2")));
                if (c.inundacion) lista.Add(("Inundación", Formas.Hex("#1E8C8C")));
                if (c.calor) lista.Add(("Ola de calor", Formas.Hex("#E0702A")));
                if (c.apagon) lista.Add(("Apagón", Formas.Hex("#3A3A40")));
            }
            if (lista.Count == 0) lista.Add((clima.DeNoche ? "Despejado (noche)" : "Soleado", clima.DeNoche ? Formas.Hex("#3A4C7A") : Formas.Hex("#C9A227")));
            string clave = string.Join("|", lista.ConvertAll(x => x.Item1));
            if (chipsClima.name == clave) return;
            chipsClima.name = clave;
            foreach (Transform h in chipsClima) Destroy(h.gameObject);
            foreach (var (txt, col) in lista)
            {
                var chip = UIKit.Panel(chipsClima, col, "Chip");
                var t = UIKit.Texto(chip.transform, txt, 13.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                t.verticalAlignment = VerticalAlignmentOptions.Middle;
                UIKit.Estirar(t.rectTransform, 10, 10);
                UIKit.Tam(chip, ancho: t.GetPreferredValues(txt).x + 22);
            }
        }

        void Votos(KpiDTO k)
        {
            int total = 0;
            if (k.votos != null) foreach (var v in k.votos) total += v.votos;
            var opciones = series?.opciones ?? new[] { "SHEINBAUM", "GALVEZ", "MAYNEZ", "NO_REGISTRADOS", "NULO" };
            foreach (var o in opciones)
            {
                if (!filasVoto.ContainsKey(o))
                {
                    var f = UIKit.Fila(listaVotos, 26, 8);
                    var n = UIKit.Texto(f, Textos.Opcion(o), 14, UIKit.Texto1);
                    UIKit.Tam(n, ancho: 108);
                    var barra = UIKit.Nodo("Barra", f);
                    UIKit.Tam(barra, flexAncho: 1);
                    var fondo = UIKit.Barra(barra, new Color(1, 1, 1, 0.07f), Textos.ColorOpcion(o), out var rel, 14);
                    var frt = fondo.rectTransform;
                    frt.anchorMin = new Vector2(0, 0.5f); frt.anchorMax = new Vector2(1, 0.5f); frt.sizeDelta = new Vector2(0, 14);
                    var num = UIKit.Texto(f, "0", 14, UIKit.Texto1, TextAlignmentOptions.Right, FontStyles.Bold);
                    UIKit.Tam(num, ancho: 92);
                    filasVoto[o] = (rel, num);
                }
                int votos = 0;
                if (k.votos != null) foreach (var v in k.votos) if (v.opcion == o) votos = v.votos;
                var (relleno, numero) = filasVoto[o];
                UIKit.Llenar(relleno, total > 0 ? votos / (float)total : 0);
                numero.text = $"{votos} <size=75%><color=#A8AFBF>{(total > 0 ? votos * 100f / total : 0):0.0}%</color></size>";
            }
        }

        void AlEvento(EventoDTO ev)
        {
            if (ev.tipo == "ETAPA_ESCRUTINIO" && eventos.Count > 0 && eventos[0].tipo == "ETAPA_ESCRUTINIO") eventos.RemoveAt(0);
            eventos.Insert(0, ev);
            if (eventos.Count > renglones.Count) eventos.RemoveAt(eventos.Count - 1);
            for (int i = 0; i < renglones.Count; i++)
            {
                var (punto, hora, texto) = renglones[i];
                if (i < eventos.Count)
                {
                    var e = eventos[i];
                    punto.color = Textos.ColorCategoria(Textos.CategoriaDe(e.tipo));
                    hora.text = e.hora.Substring(0, 5);
                    texto.text = Textos.Evento(e);
                }
                else { punto.color = Color.clear; hora.text = texto.text = ""; }
            }
            if (Textos.Importante(ev.tipo))
            {
                var c = Textos.ColorCategoria(Textos.CategoriaDe(ev.tipo));
                aviso.color = new Color(c.r * 0.75f, c.g * 0.75f, c.b * 0.75f, 0.94f);
                tAviso.text = Textos.Evento(ev);
                aviso.gameObject.SetActive(true);
                avisoHasta = Time.unscaledTime + 4.5f;
            }
        }

        void AlReiniciar()
        {
            eventos.Clear();
            foreach (var (p, h, t) in renglones) { p.color = Color.clear; h.text = t.text = ""; }
            resumenMostrado = false;
            resumen.SetActive(false);
            series = null;
            Seleccionar(null);
            CargarParametros(false);
        }

        // ================================================================== gráficas
        void Update()
        {
            if (sim == null) return;
            escalador.matchWidthOrHeight = (float)Screen.width / Mathf.Max(Screen.height, 1) >= 16f / 9f ? 1f : 0f;
            sinConexion.SetActive(!sim.Conectado && Time.time > 2.5f);
            if (Time.unscaledTime > avisoHasta && aviso.gameObject.activeSelf && sim.Estado != null && sim.Estado.fase != "SUSPENDIDA")
                aviso.gameObject.SetActive(false);
            if (Time.unscaledTime >= siguienteSerie && sim.Conectado)
            {
                siguienteSerie = Time.unscaledTime + 1f;
                sim.Get("/series", json =>
                {
                    if (string.IsNullOrEmpty(json)) return;
                    series = JsonUtility.FromJson<SeriesDTO>(json);
                    Graficar();
                });
            }
            Teclado();
            if (seleccion != null)
            {
                anillo.position = seleccion.transform.position + Vector3.up * 0.03f;
                anillo.gameObject.SetActive(seleccion.gameObject.activeInHierarchy);
            }
            else if (anillo.gameObject.activeSelf) anillo.gameObject.SetActive(false);
        }

        void Graficar()
        {
            if (series == null || series.muestras == null) return;
            grafica.series.Clear();
            bloquePronostico.gameObject.SetActive(pestana == 2);
            var m = series.muestras;
            int paso = Mathf.Max(1, Mathf.CeilToInt(m.Length / 260f));
            float max = 1;
            string clave;
            if (pestana == 0 || pestana == 1)
            {
                // desde la apertura (las muestras empiezan a las 07:31)
                int desde = 0;
                while (desde < m.Length - 1 && m[desde].t < 1800 && pestana == 0) desde++;
                int n = 0;
                for (int i = desde; i < m.Length; i += paso) n++;
                grafica.n = Mathf.Max(n, 2);
                if (pestana == 0)
                {
                    tTituloGrafica.text = "Votos en la urna por opción (bajan si roban la urna)";
                    for (int o = 0; o < series.opciones.Length; o++)
                    {
                        var s = new Grafica.Serie { nombre = Textos.Opcion(series.opciones[o]), color = Textos.ColorOpcion(series.opciones[o]) };
                        for (int i = desde; i < m.Length; i += paso) { float v = m[i].votos != null && o < m[i].votos.Length ? m[i].votos[o] : 0; s.y.Add(v); max = Mathf.Max(max, v); }
                        grafica.series.Add(s);
                    }
                    clave = "votos";
                }
                else
                {
                    tTituloGrafica.text = "Personas formadas (dentro del salón y en el patio)";
                    var s = new Grafica.Serie { nombre = "En fila", color = Formas.Hex("#4FA3E0"), area = true };
                    for (int i = desde; i < m.Length; i += paso) { s.y.Add(m[i].en_fila); max = Mathf.Max(max, m[i].en_fila); }
                    grafica.series.Add(s);
                    clave = "fila";
                }
                ejeX0.text = m.Length > 0 ? HoraDe(m[desde].t) : "";
                ejeX1.text = m.Length > 0 ? HoraDe(m[^1].t) : "";
                grafica.marcaX = -1;
            }
            else
            {
                var iv = series.intervalos ?? new IntervaloDTO[0];
                grafica.n = Mathf.Max(iv.Length + 1, 2);
                tTituloGrafica.text = $"Votos por intervalo de {series.intervalo_min:0} min y pronóstico del siguiente";
                var real = new Grafica.Serie { nombre = "Real", color = new Color(1, 1, 1, 0.28f), barras = true };
                foreach (var x in iv) { real.y.Add(x.real); max = Mathf.Max(max, x.real); }
                grafica.series.Add(real);
                float[] sig = { series.siguiente.tendencia, series.siguiente.promedio_simple, series.siguiente.promedio_movil, series.siguiente.suavizacion };
                for (int k = 0; k < 4; k++)
                {
                    var s = new Grafica.Serie { nombre = NombresMetodo[k], color = ColoresMetodo[k], grosor = 2f };
                    foreach (var x in iv) { float v = Valor(x, k); s.y.Add(v); max = Mathf.Max(max, v); }
                    s.y.Add(sig[k]);
                    max = Mathf.Max(max, sig[k]);
                    grafica.series.Add(s);
                }
                grafica.marcaX = iv.Length;
                ejeX0.text = iv.Length > 0 ? iv[0].hora : "08:00";
                ejeX1.text = "siguiente";
                Tabla(sig);
                clave = "pron";
            }
            grafica.yMax = Redondo(max * 1.12f);
            for (int i = 0; i < 3; i++)
            {
                ejeY[i].text = (grafica.yMax * i / 2f).ToString("0");
                var area = (RectTransform)grafica.transform;
                ejeY[i].rectTransform.anchoredPosition = new Vector2(36, 22 + (250 - 28) * i / 2f);
            }
            grafica.guias = 4;
            grafica.Refrescar();
            Leyenda(clave);
        }

        static float Valor(IntervaloDTO x, int k) => k switch { 0 => x.tendencia, 1 => x.promedio_simple, 2 => x.promedio_movil, _ => x.suavizacion };

        void Tabla(float[] sig)
        {
            float[] mae = { series.mae.tendencia, series.mae.promedio_simple, series.mae.promedio_movil, series.mae.suavizacion };
            int mejor = -1;
            for (int k = 0; k < 4; k++) if (mae[k] >= 0 && (mejor < 0 || mae[k] < mae[mejor])) mejor = k;
            var sb = new StringBuilder();
            sb.Append($"<color=#A8AFBF><size=88%>{"Método",-20}</size></color><pos=48%><color=#A8AFBF><size=88%>Siguiente</size></color><pos=72%><color=#A8AFBF><size=88%>Error (MAE)</size></color>\n");
            for (int k = 0; k < 4; k++)
            {
                string col = ColorUtility.ToHtmlStringRGB(ColoresMetodo[k]);
                string s = sig[k] >= 0 ? $"{sig[k]:0.0}" : "—";
                string e = mae[k] >= 0 ? $"{mae[k]:0.00}" : "—";
                string marca = k == mejor ? "  <color=#46B977>◄ mejor</color>" : "";
                sb.Append($"<color=#{col}>●</color> {NombresMetodo[k]}<pos=48%>{s}<pos=72%>{e}{marca}\n");
            }
            tTabla.text = sb.ToString();
            float pct = series.lista_nominal > 0 ? series.proyeccion_cierre / series.lista_nominal * 100 : 0;
            tProyeccion.text = $"Proyección al cierre: {series.proyeccion_cierre:0} votos · {pct:0.0} %\n<size=85%><color=#A8AFBF>suavización con α = {series.alfa:0.00} · promedio móvil con k = {series.k}</color></size>";
        }

        void Leyenda(string clave)
        {
            if (clave == leyendaClave) return;
            leyendaClave = clave;
            foreach (Transform h in leyenda) Destroy(h.gameObject);
            foreach (var s in grafica.series)
            {
                var item = UIKit.Nodo("Item", leyenda);
                UIKit.Horizontal(item, 0, 4).childForceExpandHeight = false;
                var p = UIKit.Panel(item, s.color, "Color");
                p.sprite = UIKit.Circulo; p.type = Image.Type.Simple;
                UIKit.Tam(p, 10, 10);
                var t = UIKit.Texto(item, s.nombre, 11.5f, UIKit.Texto2);
                UIKit.Tam(t, 16, t.GetPreferredValues(s.nombre).x + 2);
            }
        }

        static string HoraDe(int t)
        {
            int s = 7 * 3600 + 30 * 60 + t;
            return $"{s / 3600:00}:{s % 3600 / 60:00}";
        }

        static float Redondo(float v)
        {
            if (v <= 5) return 5;
            float p = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(v)));
            foreach (float f in new[] { 1f, 2f, 2.5f, 5f, 10f }) if (f * p >= v) return f * p;
            return 10 * p;
        }

        // ================================================================== controles
        void AlternarPausa()
        {
            sim.pausado = !sim.pausado;
            UIKit.Etiqueta(bPausa, sim.pausado ? "Seguir" : "Pausa");
            UIKit.ColorBoton(bPausa, sim.pausado ? UIKit.Acento : UIKit.FondoBoton);
        }

        void MarcarVelocidad()
        {
            foreach (var (b, v) in bVelocidad) UIKit.ColorBoton(b, Mathf.Approximately(sim.velocidad, v) ? UIKit.Acento : UIKit.FondoBoton);
        }

        void MarcarPestanas()
        {
            for (int i = 0; i < 3; i++) if (bPestanas[i] != null) UIKit.ColorBoton(bPestanas[i], i == pestana ? UIKit.Acento : UIKit.FondoBoton);
        }

        void CambiarTecho()
        {
            camara.Techo = (ModoTecho)(((int)camara.Techo + 1) % 3);
            UIKit.Etiqueta(bTecho, camara.Techo switch { ModoTecho.Auto => "Techo: auto", ModoTecho.Visible => "Techo: sí", _ => "Techo: no" });
        }

        void AlternarSeguir()
        {
            if (seleccion == null) return;
            camara.Seguir = camara.Seguir == null ? seleccion.transform : null;
            UIKit.ColorBoton(bSeguir, camara.Seguir != null ? UIKit.Acento : UIKit.FondoBoton);
        }

        void Teclado()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) AlternarPausa();
            if (kb.hKey.wasPressedThisFrame) canvas.enabled = !canvas.enabled;
            if (kb.tKey.wasPressedThisFrame) CambiarTecho();
            if (kb.pKey.wasPressedThisFrame) panelParam.SetActive(!panelParam.activeSelf);
            if (kb.fKey.wasPressedThisFrame) AlternarSeguir();
            if (kb.escapeKey.wasPressedThisFrame) { panelParam.SetActive(false); resumen.SetActive(false); ayuda.SetActive(false); Seleccionar(null); }
            Key[] vistas = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            for (int i = 0; i < vistas.Length; i++) if (kb[vistas[i]].wasPressedThisFrame) camara.IrAVista(i);
        }

        // ================================================================== inspector
        void Seleccionar(Persona p)
        {
            seleccion = p;
            inspector.SetActive(p != null);
            if (p == null)
            {
                camara.Seguir = null;
                UIKit.ColorBoton(bSeguir, UIKit.FondoBoton);
                return;
            }
            Inspeccionar();
        }

        void Inspeccionar()
        {
            if (seleccion == null) return;
            var d = seleccion.Id > 0 ? vista.Datos(seleccion.Id) : null;
            var sb = new StringBuilder();
            string tipo = Textos.Tipo(seleccion.Perfil.tipo);
            sb.Append($"<size=115%><b>{tipo}</b></size>");
            if (seleccion.Id > 0) sb.Append($"  <color=#A8AFBF>#{seleccion.Id}</color>");
            sb.Append('\n');
            if (d != null)
            {
                if (d.tipo == "Elector")
                {
                    sb.Append($"{(d.sexo == "M" ? "Mujer" : "Hombre")} · {d.edad} años{(d.edad >= 65 ? " · <color=#F5B841>prioritario</color>" : "")}\n");
                    int llego = vista.Llegada(seleccion.Id);
                    int ahora = sim.Estado != null ? sim.Estado.t : llego;
                    sb.Append($"Llegó a las {HoraDe(llego)} · lleva {(ahora - llego) / 60f:0} min\n");
                }
                else if (d.tipo == "Representante") sb.Append($"Partido: {Textos.Opcion(d.partido)}\n");
                sb.Append($"<color=#E2368A>{Textos.Estado(d.estado)}</color>\n");
                if (d.lugar == "fila") sb.Append($"Lugar en la fila: {d.idx + 1}{(Plano.Afuera(seleccion.transform.position) ? " (en el patio)" : "")}");
            }
            else if (seleccion.Id > 0) sb.Append("<color=#A8AFBF>Ya salió de la casilla</color>");
            tInspector.text = sb.ToString();
        }

        // ================================================================== parámetros
        void CargarParametros(bool defecto)
        {
            sim.Get(defecto ? "/parametros?defecto=true" : "/parametros", json =>
            {
                if (string.IsNullOrEmpty(json)) return;
                var datos = JsonUtility.FromJson<ParametrosDTO>(json);
                if (datos?.parametros == null) return;
                if (sliders.Count == 0) ConstruirSliders(datos.parametros);
                foreach (var p in datos.parametros)
                    if (sliders.TryGetValue(p.ruta, out var s)) s.s.SetValueWithoutNotify(p.valor);
                foreach (var kv in sliders) Mostrar(kv.Value);
            });
        }

        void ConstruirSliders(ParametroDTO[] ps)
        {
            string grupo = null;
            foreach (var p in ps)
            {
                if (p.grupo != grupo)
                {
                    grupo = p.grupo;
                    var g = UIKit.Texto(listaParam, grupo.ToUpper(), 12, UIKit.Acento, TextAlignmentOptions.Left, FontStyles.Bold);
                    g.characterSpacing = 6;
                    UIKit.Tam(g, 24);
                }
                var f = UIKit.Fila(listaParam, 28, 8);
                var et = UIKit.Texto(f, p.etiqueta, 13.5f, UIKit.Texto1);
                UIKit.Tam(et, ancho: 196);
                UIKit.AutoTam(et, 13.5f);
                var param = p;
                TextMeshProUGUI valor = null;
                Slider s = null;
                s = UIKit.Deslizador(f, p.min, p.max, p.valor, p.entero, _ => Mostrar(sliders[param.ruta]));
                UIKit.Tam(s, flexAncho: 1);
                valor = UIKit.Texto(f, "", 13.5f, UIKit.Texto1, TextAlignmentOptions.Right, FontStyles.Bold);
                UIKit.Tam(valor, ancho: 58);
                sliders[p.ruta] = (s, valor, p);
            }
        }

        static void Mostrar((Slider s, TextMeshProUGUI t, ParametroDTO p) x)
        {
            float v = x.s.value;
            x.t.text = x.p.entero ? (x.p.ruta.EndsWith(".activo") ? (v > 0.5f ? "Sí" : "No") : v.ToString("0"))
                     : x.p.max <= 1.0001f && !x.p.ruta.StartsWith("pronosticos") ? $"{v * 100:0.#}%" : v.ToString("0.00");
        }

        void CambiarSemilla(int s)
        {
            semilla = Mathf.Max(0, s);
            tSemilla.text = semilla.ToString();
        }

        void AplicarYReiniciar()
        {
            var ajustes = new List<AjusteDTO>();
            foreach (var kv in sliders) ajustes.Add(new AjusteDTO { ruta = kv.Key, valor = kv.Value.s.value });
            sim.Reiniciar(semilla, ajustes.ToArray());
            panelParam.SetActive(false);
        }

        // ================================================================== resumen final
        void MostrarResumen(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var r = JsonUtility.FromJson<ResultadosDTO>(json);
            var sb = new StringBuilder();
            sb.Append("<size=150%><b>Jornada terminada</b></size>\n");
            sb.Append($"<color=#A8AFBF>Semilla {sim.semilla} · cerró a las {r.hora_fin?.Substring(0, 5)}</color>\n\n");
            if (r.paquete_robado) sb.Append("<color=#FF7A7A><b>El paquete fue robado en el traslado:</b> solo cuentan los resultados del PREP.</color>\n");
            sb.Append($"<b>Ganador en la casilla:</b> <color=#{ColorUtility.ToHtmlStringRGB(Textos.ColorOpcion(r.ganador))}>{Textos.Opcion(r.ganador)}</color>\n");
            sb.Append($"<b>Participación:</b> {r.participacion * 100:0.0} %  ({r.votaron} votos)\n");
            sb.Append($"<b>Espera:</b> promedio {r.espera_promedio_min:0.0} min · 95 % esperó menos de {r.espera_p95_min:0.0} min\n");
            sb.Append($"<b>No votaron:</b> {r.abandonos} abandonaron la fila, {r.no_regresaron + r.no_esperaron} no regresaron tras una suspensión, {r.no_en_lista} no estaban en la lista\n\n");
            sb.Append("<b>Lo que pasó:</b>\n");
            var cosas = new List<string>();
            if (!string.IsNullOrEmpty(r.sismo)) cosas.Add($"sismo {r.sismo}");
            if (!string.IsNullOrEmpty(r.lluvia)) cosas.Add($"lluvia {r.lluvia}");
            if (r.inundacion) cosas.Add("inundación");
            if (r.calor) cosas.Add("ola de calor");
            if (r.apagon) cosas.Add("apagón");
            if (!string.IsNullOrEmpty(r.robo)) cosas.Add($"robo de urnas ({r.robo}, {r.votos_perdidos_robo} votos perdidos)");
            if (r.propaganda) cosas.Add("propaganda ilegal");
            if (r.grupos > 0) cosas.Add($"llegó un grupo de {r.grupos}");
            if (r.desmayos > 0) cosas.Add($"{r.desmayos} desmayo(s)");
            if (r.protestas > 0) cosas.Add($"{r.protestas} protesta(s)");
            if (r.reconteo) cosas.Add("reconteo");
            sb.Append(cosas.Count > 0 ? "• " + string.Join("\n• ", cosas) : "Una jornada tranquila.");
            sb.Append($"\n\n<color=#A8AFBF>{r.incidentes} incidentes en la hoja del secretario.</color>");
            tResumen.text = sb.ToString();
            resumen.SetActive(true);
        }
    }
}
