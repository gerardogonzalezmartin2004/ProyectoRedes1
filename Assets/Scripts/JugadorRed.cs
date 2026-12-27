using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

// Nombre sobre el avatar e interaccion con los nucleos
public class JugadorRed : NetworkBehaviour
{
    [SerializeField] private TMP_Text textoNombre;
    [SerializeField] private float distanciaInteraccion = 2.5f;
    private NetworkVariable<FixedString64Bytes> nombre = new NetworkVariable<FixedString64Bytes>();
    private float finInvulnerable = 0f; // solo lo usa el servidor
    public bool EsInvulnerable => Time.time < finInvulnerable;

    // El servidor pone el nombre y a los demas les llega por la NetworkVariable
    public override void OnNetworkSpawn()
    {
        nombre.OnValueChanged += ActualizarNombre;
        if (IsServer)
        {
            NetworkUserGameData user = GameNetworkData.Singleton.FindUser(OwnerClientId);
            nombre.Value = user != null ? user.networkPlayerName : "Player";// el ? se puede escribir de esta otra forma: if (user != null) nombre.Value = user.networkPlayerName; else nombre.Value = "Player";
        }
        ActualizarNombre(default, nombre.Value);
    }

    public override void OnNetworkDespawn()
    {
        nombre.OnValueChanged -= ActualizarNombre;
    }

    private void ActualizarNombre(FixedString64Bytes anterior, FixedString64Bytes actual)
    {
        textoNombre.text = actual.ToString();
    }

    // Solo el dueno lee el teclado, y si se cae del mapa vuelve al punto de salida
    private void Update()
    {
        if (IsOwner && transform.position.y < -10f) 
        { 
            IrAlPuntoDeSalida();
        
        }
        if (IsOwner && !PauseMenu.IsPaused && Input.GetKeyDown(KeyCode.E)) 
        { 
            Interactuar();
        
        }
    }

    // Lo llama el dron en el servidor, unos segundos de margen evitan que te pille dos veces seguidas
    public void Reaparecer()
    {
        finInvulnerable = Time.time + 3f;
        ReaparecerRpc();
    }

    // El reaparecer es local en cada PC, el servidor lo llama a todos los demas
    [Rpc(SendTo.Owner)]
    private void ReaparecerRpc()
    {
        IrAlPuntoDeSalida();
    }

    private void IrAlPuntoDeSalida()
    {
        NetworkPlayerSpawn salida = FindAnyObjectByType<NetworkPlayerSpawn>();
        if (salida == null) 
        {
            return;
        }
        Transform punto = salida.GetSpawnPoint(OwnerClientId);
        CharacterController controlador = GetComponent<CharacterController>();
        controlador.enabled = false;
        GetComponent<NetworkTransform>().Teleport(punto.position, punto.rotation, transform.localScale);
        controlador.enabled = true;
    }

    private void LateUpdate()
    {
        if (Camera.main != null) 
        {
            textoNombre.transform.rotation = Camera.main.transform.rotation;
        }
    }

    // Busca el nucleo mas cercano y pide al servidor que lo desactive
    public void Interactuar()
    {
        NucleoRed cercano = null;
        float mejorDistancia = distanciaInteraccion;
        foreach (NucleoRed nucleo in FindObjectsByType<NucleoRed>(FindObjectsSortMode.None))
        {
            float distancia = Vector3.Distance(transform.position, nucleo.transform.position);
            if (distancia <= mejorDistancia)
            {
                mejorDistancia = distancia;
                cercano = nucleo;
            }
        }
        if (cercano != null) 
        {
            cercano.DesactivarRpc();
        }
    }
}
