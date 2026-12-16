using System.Net.NetworkInformation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LobbyManager : MonoBehaviour
{
   [SerializeField] private Button Play;
    [SerializeField] private string sceneToLoad = "3D";

    public void Out_UpdatePlayerReadyStatus()
   {
        GameNetworkData.Singleton.UpdatePlayerReadyStatusRPC(NetworkManager.Singleton.LocalClientId, !GameNetworkData.Singleton.ReadyStatus(NetworkManager.Singleton.LocalClientId));
                
   }
    public void PlayerIsReadyToPlay(ulong playerId, bool isReady) 
    {
        for(int i = 0; i < GameNetworkData.Singleton.conecctedUsers.Count; i++)
        {
            if (GameNetworkData.Singleton.conecctedUsers[i].networkPlayerId == playerId)
            {
                NetworkManager.Singleton.SceneManager.LoadScene(sceneToLoad, LoadSceneMode.Single); //utlizaos esa para q se sincronize         
            }
        }
       

    }
    public void OnEnable()
    {
        GameNetworkData.Singleton.PlayerListOnChange += CheckIfAllPlayersReady;
        CheckIfAllPlayersReady();
        CheckIfAllPlayersReady();

    }
    public void OnDisable()
    {
        GameNetworkData.Singleton.PlayerListOnChange -= CheckIfAllPlayersReady;
    }
    private void CheckIfAllPlayersReady()
    {
        bool allReady = true;
        for (int i = 0; i < GameNetworkData.Singleton.conecctedUsers.Count; i++)
        {
            if (!GameNetworkData.Singleton.conecctedUsers[i].isReady)
            {
                Play.interactable = false;
                allReady = false;
                break;
            }
        }
        if (allReady)
        {
            Play.interactable = true && NetworkManager.Singleton.IsHost;

        }
    }
    private void OnDestroy()
    {
        GameNetworkData.Singleton.PlayerListOnChange -= CheckIfAllPlayersReady;
    }
    public void ChangedScene()
    {
       
            NetworkManager.Singleton.SceneManager.LoadScene(sceneToLoad, LoadSceneMode.Single); //utlizaos esa para q se sincronize                
              
    }
}
