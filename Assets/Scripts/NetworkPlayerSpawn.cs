using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class NetworkPlayerSpawn : NetworkBehaviour
{
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private float timeToWaitBeforeSpawning = 1f;

    public override void OnNetworkSpawn()
    {
       base.OnNetworkSpawn();
       StartCoroutine(SpawnPlayerWithDelay(NetworkManager.Singleton.LocalClientId));
       
    }
    private IEnumerator SpawnPlayerWithDelay (ulong newPlayerId)
    {
        yield return new WaitForSeconds(timeToWaitBeforeSpawning);
        SpawnPlayerServerRpc(newPlayerId);
    }

    [Rpc(SendTo.Server,InvokePermission = RpcInvokePermission.Everyone)]
    private void SpawnPlayerServerRpc(ulong newPlayerId)
    {
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(newPlayerId, out var client))
        {
            NetworkObject newPlayer = Instantiate(playerPrefab);
            newPlayer.SpawnWithOwnership(newPlayerId);
            newPlayer.DestroyWithScene = true;
        }
    }
}
