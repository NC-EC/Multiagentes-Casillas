// Representación visual de un agente: se mueve con NavMesh y reproduce la animación de su estado.
// Convención: en el Animator del prefab, cada estado se llama EXACTAMENTE como en el contrato
// (EN_FILA, VOTANDO, DESMAYADO, EVACUANDO...). Si un estado no existe, se usa "Idle".
using UnityEngine;
using UnityEngine.AI;

namespace Casilla.Sim
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class AgentView : MonoBehaviour
    {
        public Animator animator;
        public float velocidadCaminar = 1.4f;
        public float velocidadCorrer = 3.5f;
        [Tooltip("Parámetro float del Animator para mezclar caminar/estar parado")]
        public string parametroVelocidad = "Velocidad";

        [Tooltip("Multiplicador de velocidad según la velocidad de la simulación (lo pone AgentRegistry)")]
        public float factorVelocidad = 1f;

        NavMeshAgent nav;
        string estadoActual;
        bool retirandose;

        void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        public void Aplicar(AgenteDTO a, Vector3 destino)
        {
            if (retirandose) return;
            bool urgente = a.estado == "EVACUANDO" || a.estado == "RESGUARDADO";
            AjustarVelocidad(urgente ? velocidadCorrer : velocidadCaminar);
            if ((nav.destination - destino).sqrMagnitude > 0.01f) nav.SetDestination(destino);

            if (a.estado == estadoActual || animator == null) return;
            estadoActual = a.estado;
            int hash = Animator.StringToHash(a.estado);
            animator.CrossFade(animator.HasState(0, hash) ? hash : Animator.StringToHash("Idle"), 0.2f);
        }

        // El agente ya no viene en el JSON: camina hasta la salida y luego se destruye,
        // en vez de desaparecer a medio salón.
        public void Retirar(Vector3 salida)
        {
            if (retirandose) return;
            retirandose = true;
            AjustarVelocidad(velocidadCaminar);
            if (nav.isOnNavMesh) nav.SetDestination(salida);
            if (animator != null) animator.CrossFade(Animator.StringToHash("Idle"), 0.2f);
            Destroy(gameObject, 8f); // por si se atora en el camino
        }

        void AjustarVelocidad(float baseMS)
        {
            nav.speed = baseMS * factorVelocidad;
            nav.acceleration = Mathf.Max(8f, nav.speed * 4f);
            nav.angularSpeed = 720f;
        }

        void Update()
        {
            if (retirandose && !nav.pathPending && nav.remainingDistance < 0.3f)
            {
                Destroy(gameObject);
                return;
            }
            if (animator != null && !string.IsNullOrEmpty(parametroVelocidad))
                animator.SetFloat(parametroVelocidad, nav.velocity.magnitude);
        }
    }
}
