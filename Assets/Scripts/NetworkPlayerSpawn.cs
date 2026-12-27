using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkPlayerSpawn : NetworkBehaviour
{
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private Transform[] spawnPoints;

    // Cada cliente pide su avatar cuando ya ha cargado el nivel, asi vale tambien para quien entra tarde
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (IsServer) 
        { 
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += SpawnHostPlayer;
        }

        else 
        { 
            SpawnPlayerServerRpc();
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer) 
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= SpawnHostPlayer;

        }
    }

    // El host carga antes que nadie, si crea su avatar al momento los clientes no llegan a verlo
    private void SpawnHostPlayer(string scene, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
    {
        SpawnPlayerServerRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)] // Todos los clientes piden su avatar al servidor, que es el unico que puede Spawnearlos
    private void SpawnPlayerServerRpc(RpcParams rpcParams = default)
    {
        ulong playerId = rpcParams.Receive.SenderClientId;
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(playerId, out var client) || client.PlayerObject != null)
        {
            return;
        }

        Transform point = GetSpawnPoint(playerId);
        NetworkObject newPlayer = Instantiate(playerPrefab, point.position, point.rotation);
        newPlayer.SpawnAsPlayerObject(playerId, true); // true: se destruye al cambiar de nivel
    }

    public Transform GetSpawnPoint(ulong playerId) // El spawn point depende del id del jugador, asi todos los clientes calculan lo mismo y no hace falta enviar nada
    {
        return spawnPoints[(int)(playerId % (ulong)spawnPoints.Length)];// el  % singifica resto de la division, asi si hay mas jugadores que spawn points se repiten
    }
}
