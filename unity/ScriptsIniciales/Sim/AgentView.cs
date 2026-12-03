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

        NavMeshAgent nav;
        string estadoActual;

        void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        public void Aplicar(AgenteDTO a, Vector3 destino)
        {
            bool urgente = a.estado == "EVACUANDO" || a.estado == "RESGUARDADO";
            nav.speed = urgente ? velocidadCorrer : velocidadCaminar;
            if ((nav.destination - destino).sqrMagnitude > 0.01f) nav.SetDestination(destino);

            if (a.estado == estadoActual || animator == null) return;
            estadoActual = a.estado;
            int hash = Animator.StringToHash(a.estado);
            animator.CrossFade(animator.HasState(0, hash) ? hash : Animator.StringToHash("Idle"), 0.2f);
        }

        void Update()
        {
            if (animator != null && !string.IsNullOrEmpty(parametroVelocidad))
                animator.SetFloat(parametroVelocidad, nav.velocity.magnitude);
        }
    }
}
