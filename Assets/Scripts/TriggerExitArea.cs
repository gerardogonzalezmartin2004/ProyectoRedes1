using Unity.Netcode;
using UnityEngine;

public class TriggerExitArea : NetworkBehaviour
{
    public string newSceneToLoad = "GameScene"; // Name of the scene to load when the player exits the area

    private void OnTriggerEnter(Collider other)
    {
        // Check if the player has exited the trigger area
        if (other.CompareTag("Player"))
        {
            LoadNewSceneRpc(); // Call the RPC to load the new scene
        }
    }
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone
        
        )]
    private void LoadNewSceneRpc()
    {
        NetworkManager.Singleton.SceneManager.LoadScene(newSceneToLoad, UnityEngine.SceneManagement.LoadSceneMode.Single);
    }
}
