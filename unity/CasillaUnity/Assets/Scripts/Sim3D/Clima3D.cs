// Ciclo de día y clima en pantalla: el sol sigue la hora simulada, la lluvia, el calor, el apagón y
// la inundación vienen del campo "clima" del estado (el cerebro decide; aquí solo se dibuja).
using Casilla.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Casilla.Sim3D
{
    public class Clima3D : MonoBehaviour
    {
        public SimClient sim;
        public Escenario esc;
        public Trafico trafico;
        public Light sol;

        public float Hora { get; private set; } = 7.5f;   // hora simulada en horas (7.5 = 07:30)
        public bool DeNoche => Hora < 7.1f || Hora > 20.4f;
        public float Lluvia => lluvia;                     // 0 a 1 (suavizado)

        Light luna;
        ParticleSystem gotas, salpicaduras;
        Material matSkybox;
        Volume volumen;
        ColorAdjustments ajustes;
        WhiteBalance balance;
        Bloom bloom;
        Transform nubes;
        Material matNubes;
        Camera cam;

        float lluvia, lluviaObjetivo, mojado, calor, calorObjetivo, agua, aguaObjetivo, aguaSalonObjetivo;
        bool tormenta, apagon;
        float horaObjetivo = 7.5f, siguienteRayo, rayo;

        public void Iniciar(Camera camara)
        {
            cam = camara;
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.85f;
            RenderSettings.sun = sol;

            luna = new GameObject("Luna").AddComponent<Light>();
            luna.transform.SetParent(transform, false);
            luna.type = LightType.Directional;
            luna.color = Formas.Hex("#8EA6D8");
            luna.intensity = 0;
            luna.shadows = LightShadows.None;
            luna.transform.rotation = Quaternion.Euler(50, -140, 0);

            var sky = Shader.Find("Skybox/Procedural");
            if (sky != null)
            {
                matSkybox = new Material(sky);
                matSkybox.SetFloat("_SunSize", 0.045f);
                RenderSettings.skybox = matSkybox;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;

            CrearPostproceso();
            CrearLluvia();
            CrearNubes();
        }

        void CrearPostproceso()
        {
            var go = new GameObject("Postproceso");
            go.transform.SetParent(transform, false);
            volumen = go.AddComponent<Volume>();
            volumen.isGlobal = true;
            volumen.priority = 10;
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = perfil.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            bloom = perfil.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.6f);
            ajustes = perfil.Add<ColorAdjustments>(true);
            ajustes.postExposure.Override(0.15f);
            ajustes.contrast.Override(8f);
            ajustes.saturation.Override(10f);
            balance = perfil.Add<WhiteBalance>(true);
            balance.temperature.Override(0);
            var vin = perfil.Add<Vignette>(true);
            vin.intensity.Override(0.22f);
            vin.smoothness.Override(0.5f);
            volumen.sharedProfile = perfil;
            var datos = cam.GetUniversalAdditionalCameraData();
            datos.renderPostProcessing = true;
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        void CrearLluvia()
        {
            var go = new GameObject("Lluvia");
            go.transform.SetParent(transform, false);
            gotas = go.AddComponent<ParticleSystem>();
            gotas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = gotas.main;
            main.loop = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
            main.gravityModifier = 0;
            main.maxParticles = 12000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var vel = gotas.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.5f, -1.0f);
            vel.y = new ParticleSystem.MinMaxCurve(-17f, -14f);
            vel.z = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
            var sh = gotas.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(70, 1, 70);
            var em = gotas.emission;
            em.rateOverTime = 0;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.035f;
            rend.lengthScale = 1f;
            rend.material = Formas.MatParticula(new Color(0.75f, 0.82f, 0.9f, 0.55f));
            rend.shadowCastingMode = ShadowCastingMode.Off;
            gotas.Play();

            // salpicaduras en el piso
            var go2 = new GameObject("Salpicaduras");
            go2.transform.SetParent(transform, false);
            salpicaduras = go2.AddComponent<ParticleSystem>();
            salpicaduras.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m2 = salpicaduras.main;
            m2.startLifetime = 0.25f;
            m2.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            m2.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            m2.gravityModifier = 0.6f;
            m2.maxParticles = 3000;
            m2.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh2 = salpicaduras.shape;
            sh2.shapeType = ParticleSystemShapeType.Box;
            sh2.scale = new Vector3(50, 0.01f, 50);
            sh2.rotation = new Vector3(-90, 0, 0);
            var em2 = salpicaduras.emission;
            em2.rateOverTime = 0;
            var r2 = go2.GetComponent<ParticleSystemRenderer>();
            r2.material = Formas.MatParticula(new Color(0.85f, 0.9f, 0.95f, 0.5f));
            r2.shadowCastingMode = ShadowCastingMode.Off;
            salpicaduras.Play();
        }

        void CrearNubes()
        {
            nubes = Formas.Vacio("Nubes", transform);
            matNubes = Formas.MatUnico(Color.white, 0f);
            var r = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                var n = Formas.Vacio("Nube", nubes, new Vector3((float)r.NextDouble() * 260 - 130, 55 + (float)r.NextDouble() * 15, (float)r.NextDouble() * 220 - 110));
                int bolas = 4 + r.Next(4);
                for (int k = 0; k < bolas; k++)
                {
                    float s = 9 + (float)r.NextDouble() * 9;
                    Formas.Esfera(n, new Vector3(k * 7 - bolas * 3.5f, (float)r.NextDouble() * 3, (float)r.NextDouble() * 6 - 3), new Vector3(s * 1.3f, s * 0.55f, s), matNubes, sombras: false);
                }
            }
        }

        // ------------------------------------------------------------------ cada cuadro
        void Update()
        {
            float dt = Time.deltaTime;
            var e = sim.Estado;
            if (e != null)
            {
                if (!string.IsNullOrEmpty(e.hora) && e.hora.Length >= 8)
                    horaObjetivo = int.Parse(e.hora.Substring(0, 2)) + int.Parse(e.hora.Substring(3, 2)) / 60f + int.Parse(e.hora.Substring(6, 2)) / 3600f;
                var c = e.clima;
                lluviaObjetivo = c == null ? 0 : c.lluvia == "fuerte" ? 1f : c.lluvia == "ligera" ? 0.45f : 0f;
                tormenta = c != null && c.tormenta;
                apagon = c != null && c.apagon;
                calorObjetivo = c != null && c.calor ? 1 : 0;
                aguaObjetivo = c != null && c.inundacion ? 0.12f : -0.3f;
                aguaSalonObjetivo = c != null && c.inundacion && e.fase == "SUSPENDIDA" && e.motivo_suspension == "INUNDACION" ? 0.07f : -0.2f;
            }
            // la hora avanza suave entre respuestas del servidor
            Hora = Mathf.Abs(horaObjetivo - Hora) > 0.5f ? horaObjetivo : Mathf.Lerp(Hora, horaObjetivo, 1 - Mathf.Exp(-dt * 6));

            lluvia = Mathf.MoveTowards(lluvia, lluviaObjetivo, dt * 0.35f);
            calor = Mathf.MoveTowards(calor, calorObjetivo, dt * 0.3f);
            mojado = lluvia > 0.05f ? Mathf.MoveTowards(mojado, 1, dt * 0.25f) : Mathf.MoveTowards(mojado, 0, dt * 0.02f);
            agua = Mathf.MoveTowards(agua, aguaObjetivo, dt * 0.06f);

            Sol();
            Precipitacion();
            Superficies();
            Luces();
            Nubes(dt);
        }

        void Sol()
        {
            // 2 de junio en Guadalajara: sale ~07:10 y se pone ~20:25
            const float sale = 7.15f, pone = 20.4f;
            float d = Mathf.InverseLerp(sale, pone, Hora);
            float elev = Mathf.Sin(d * Mathf.PI) * 78f;
            bool dia = Hora > sale - 0.3f && Hora < pone + 0.3f;
            float azimut = Mathf.Lerp(-110, 110, d);
            sol.transform.rotation = Quaternion.Euler(Mathf.Max(elev, -5), azimut, 0);

            float bajo = Mathf.Clamp01(1 - elev / 25f);                    // amanecer / atardecer
            float nublado = Mathf.Clamp01(lluvia * 1.2f);
            Color cDia = Color.Lerp(Formas.Hex("#FFF2DC"), Formas.Hex("#FF9E5E"), bajo * 0.85f);
            cDia = Color.Lerp(cDia, Formas.Hex("#FFE2A8"), calor * 0.5f);
            cDia = Color.Lerp(cDia, Formas.Hex("#B8C4D0"), nublado);
            sol.color = cDia;
            float intensidad = dia ? Mathf.Clamp01(elev / 12f) * (1.35f + calor * 0.35f) * (1 - nublado * 0.72f) : 0;
            if (rayo > 0) intensidad += rayo * 4f;
            sol.intensity = intensidad;
            sol.shadowStrength = Mathf.Lerp(0.85f, 0.25f, nublado);
            luna.intensity = DeNoche ? 0.22f : Mathf.Clamp01((8 - elev) / 8f) * 0.15f;

            float luz = Mathf.Clamp01(elev / 20f) * (1 - nublado * 0.55f) + rayo;
            var cielo = Color.Lerp(Formas.Hex("#1A2238"), Formas.Hex("#9DB7D8"), luz);
            cielo = Color.Lerp(cielo, Formas.Hex("#FFB27A"), bajo * Mathf.Clamp01(elev / 4f) * 0.35f);
            RenderSettings.ambientSkyColor = cielo * (0.9f + calor * 0.1f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Formas.Hex("#141821"), Formas.Hex("#8C8A80"), luz);
            RenderSettings.ambientGroundColor = Color.Lerp(Formas.Hex("#0B0C10"), Formas.Hex("#4A4436"), luz);

            if (matSkybox != null)
            {
                matSkybox.SetFloat("_Exposure", Mathf.Lerp(0.12f, 1.25f, Mathf.Clamp01((elev + 6) / 22f)) * (1 - nublado * 0.45f) + rayo * 2);
                matSkybox.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.0f, 1.9f, bajo) + nublado * 0.8f);
                matSkybox.SetColor("_SkyTint", Color.Lerp(Formas.Hex("#7F9BC2"), Formas.Hex("#8A8F96"), nublado));
                matSkybox.SetColor("_GroundColor", Color.Lerp(Formas.Hex("#4E5A4A"), Formas.Hex("#3C3F44"), nublado));
            }
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(Formas.Hex("#10141C"), Formas.Hex("#C9D6E2"), luz), Formas.Hex("#E8D9B8"), calor * 0.4f);
            RenderSettings.fogDensity = 0.0025f + nublado * 0.012f + calor * 0.002f;

            if (ajustes != null)
            {
                ajustes.saturation.Override(10f - nublado * 30f + calor * 8f);
                ajustes.postExposure.Override(DeNoche ? 0.35f : 0.15f);
                balance.temperature.Override(calor * 28f - nublado * 8f + (DeNoche ? -10f : 0));
            }
        }

        void Precipitacion()
        {
            if (cam != null)
            {
                var p = cam.transform.position;
                gotas.transform.position = new Vector3(p.x, Mathf.Min(p.y + 18, 40), p.z);
                salpicaduras.transform.position = new Vector3(p.x, 0.05f, p.z);
            }
            var em = gotas.emission;
            em.rateOverTime = lluvia * 7000;
            var em2 = salpicaduras.emission;
            em2.rateOverTime = lluvia * 1500;

            // relámpagos
            rayo = Mathf.MoveTowards(rayo, 0, Time.deltaTime * 6);
            if (tormenta && lluvia > 0.6f)
            {
                siguienteRayo -= Time.deltaTime;
                if (siguienteRayo <= 0)
                {
                    rayo = 1;
                    siguienteRayo = Random.Range(2.5f, 7f);
                }
                else if (siguienteRayo > 0 && siguienteRayo < 0.12f) rayo = Mathf.Max(rayo, 0.6f);  // doble destello
            }
        }

        void Superficies()
        {
            foreach (var m in esc.Mojables)
            {
                m.SetFloat("_Smoothness", Mathf.Lerp(0.15f, 0.82f, mojado));
            }
            if (esc.Agua != null)
            {
                var p = esc.Agua.position;
                esc.Agua.position = new Vector3(p.x, agua, p.z);
                esc.Agua.gameObject.SetActive(agua > -0.25f);
            }
            if (esc.AguaSalon != null)
            {
                var p = esc.AguaSalon.position;
                p.y = Mathf.MoveTowards(p.y, aguaSalonObjetivo, Time.deltaTime * 0.05f);
                esc.AguaSalon.position = p;
                esc.AguaSalon.gameObject.SetActive(p.y > -0.15f);
            }
            if (esc.Bandera != null)
                esc.Bandera.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * (1.5f + lluvia * 2)) * (8 + lluvia * 12), Mathf.Sin(Time.time * 2.3f) * 2);
        }

        void Luces()
        {
            float d = Mathf.InverseLerp(7.15f, 20.4f, Hora);
            float elev = Mathf.Sin(d * Mathf.PI) * 78f;
            bool oscuro = elev < 9 || Hora < 7.3f || Hora > 20f || (lluvia > 0.8f && elev < 25);
            bool calleConLuz = oscuro && !apagon;
            foreach (var l in esc.LucesCalle) l.intensity = calleConLuz ? 9f : 0f;
            if (esc.MatFocosCalle != null) Formas.PonerEmision(esc.MatFocosCalle, calleConLuz ? Formas.Hex("#FFD89A") * 4f : Color.black);
            if (esc.MatVentanasCasas != null) Formas.PonerEmision(esc.MatVentanasCasas, oscuro && !apagon ? Formas.Hex("#FFC870") * 0.9f : Color.black);

            // fluorescentes del salón: prendidos todo el día salvo en el apagón (con parpadeo al regresar la luz)
            foreach (var l in esc.LucesInterior) l.intensity = apagon ? 0f : (oscuro ? 4.5f : 3f);
            if (esc.MatPaneles != null) Formas.PonerEmision(esc.MatPaneles, apagon ? Color.black : Color.white * 2.2f);
            if (esc.MatVidrioSalon != null) Formas.PonerEmision(esc.MatVidrioSalon, oscuro && !apagon ? Formas.Hex("#FFF1CC") * 0.35f : Color.black);
            trafico.LucesTodos(oscuro);
        }

        void Nubes(float dt)
        {
            nubes.position += new Vector3(dt * (0.8f + lluvia * 2), 0, dt * 0.2f);
            if (nubes.position.x > 60) nubes.position -= new Vector3(120, 0, 0);
            float nublado = Mathf.Clamp01(lluvia * 1.3f);
            float elev = Mathf.Sin(Mathf.InverseLerp(7.15f, 20.4f, Hora) * Mathf.PI);
            var c = Color.Lerp(Color.white, Formas.Hex("#5F656E"), nublado) * Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(elev * 3));
            matNubes.SetColor("_BaseColor", c);
            // más nubes cuando llueve: las grandes bajan
            nubes.localScale = new Vector3(1, 1, 1) * (1 + nublado * 0.35f);
        }
    }
}
