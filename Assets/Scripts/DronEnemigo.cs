using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

// Dron averiado: lo mueve el servidor y NetworkTransform lo replica con interpolacion
public class DronEnemigo : NetworkBehaviour
{
    [SerializeField] private float velocidad = 3f;
    [SerializeField] private float velocidadPersecucion = 4f;
    [SerializeField] private float radioVision = 7f;
    [SerializeField] private float radioContacto = 1.3f;
    private NavMeshAgent agente;
    private Transform[] ruta;
    private int siguientePunto = 0;

    public void Preparar(Transform[] nuevaRuta)
    {
        ruta = nuevaRuta;
    }

    // Solo el servidor calcula el camino, en los clientes el agente se quita para que no pelee con la red
    public override void OnNetworkSpawn()
    {
        agente = GetComponent<NavMeshAgent>();
        agente.enabled = IsServer;
    }

    // Si ve a un jugador lo persigue, si no patrulla su ruta
    private void Update()
    {
        if (!IsSpawned || !IsServer || ruta == null) 
        {
            return;

        }
        JugadorRed objetivo = BuscarJugador();
        Vector3 destino = objetivo != null ? objetivo.transform.position : ruta[siguientePunto].position;
        agente.speed = objetivo != null ? velocidadPersecucion : velocidad;
        agente.SetDestination(destino);
        destino.y = transform.position.y;
        if (objetivo == null && Vector3.Distance(transform.position, destino) < 0.5f) 
        { 
            siguientePunto = (siguientePunto + 1) % ruta.Length;
        }
        if (objetivo != null && Vector3.Distance(transform.position, destino) < radioContacto) 
        {
            objetivo.Reaparecer();
        }
    }

    
    private JugadorRed BuscarJugador() // devuelve el jugador mas cercano que este a su altura y no sea invulnerable, o null si no hay ninguno
    {
        JugadorRed cercano = null;
        float mejorDistancia = radioVision;
        foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out JugadorRed jugador) || jugador.EsInvulnerable)
            {
                continue;
            }
            Vector3 diferencia = jugador.transform.position - transform.position;
            if (Mathf.Abs(diferencia.y) > 2f || diferencia.magnitude > mejorDistancia) 
            {
                continue;
            }
            if (Physics.Linecast(transform.position, jugador.transform.position + Vector3.up, out RaycastHit golpe) && golpe.collider.GetComponentInParent<JugadorRed>() == null)
            { 
                continue;
            }
            mejorDistancia = diferencia.magnitude;
            cercano = jugador;
        }
        return cercano;
    }
}
