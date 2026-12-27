using Unity.Netcode;
using UnityEngine;

// Nucleo sobrecargado: cualquier jugador cercano lo desactiva con la E
public class NucleoRed : NetworkBehaviour
{
    [SerializeField] private Transform modelo;
    [SerializeField] private float distanciaMaxima = 4f;
    [SerializeField] private float radioMovimiento = 1.2f;
    private NivelManager nivel; // solo lo tiene el servidor
    private bool seMueve;
    private Vector3 posicionInicial;

    public void Preparar(NivelManager nuevoNivel, bool mover)
    {
        nivel = nuevoNivel;
        seMueve = mover;
        posicionInicial = transform.position;
    }

    // El giro es local en cada PC, la posicion la mueve el servidor y la envia NetworkTransform
    private void Update()
    {
        modelo.Rotate(0, 90 * Time.deltaTime, 45 * Time.deltaTime);
        if (IsServer && seMueve)
        {
            float tiempo = Time.time + posicionInicial.x;
            transform.position = posicionInicial + new Vector3(Mathf.Cos(tiempo), 0, Mathf.Sin(tiempo)) * radioMovimiento;
        }
    }

    // El servidor comprueba la distancia y borra el nucleo, si llegan dos peticiones solo vale la primera
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void DesactivarRpc(RpcParams rpcParams = default)
    {
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out var client) || client.PlayerObject == null) 
        {
        
            return;
        }
        if (Vector3.Distance(client.PlayerObject.transform.position, transform.position) > distanciaMaxima) 
        {
            return;

        }
        NivelManager nivelActual = nivel;
        NetworkObject.Despawn(true);
        nivelActual.NucleoDesactivado();
    }
}
