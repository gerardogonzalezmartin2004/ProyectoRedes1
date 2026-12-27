using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LobbyManager : MonoBehaviour // Gestiona la sala de espera, el boton de play solo se activa si todos los jugadores estan listos y eres el host
{
    [SerializeField] private Button Play;
    [SerializeField] private string sceneToLoad = "3D 1";

    public void OnEnable()
    {
        GameNetworkData.Singleton.PlayerListOnChange += CheckIfAllPlayersReady;
        CheckIfAllPlayersReady();
    }

    public void OnDisable()
    {
        if (GameNetworkData.Singleton != null)
        {

            GameNetworkData.Singleton.PlayerListOnChange -= CheckIfAllPlayersReady;
        }
    }

    // Cambia mi estado de listo, el servidor avisa a los demas
    public void Out_UpdatePlayerReadyStatus()
    {
        GameNetworkData.Singleton.UpdatePlayerReadyStatusRPC(!GameNetworkData.Singleton.ReadyStatus(NetworkManager.Singleton.LocalClientId));
    }

    private bool AllReady()// Comprueba si todos los jugadores estan listos, devuelve false si no hay jugadores
    {
        return GameNetworkData.Singleton.conecctedUsers.Count > 0 && GameNetworkData.Singleton.conecctedUsers.TrueForAll(user => user.isReady);
    }

    // Play solo se activa en el host y con todos listos
    private void CheckIfAllPlayersReady()
    {
        Play.interactable = NetworkManager.Singleton.IsHost && AllReady();
    }

    public void ChangedScene()// Solo el host puede cambiar de escena y solo si todos estan listos
    {
        if (!NetworkManager.Singleton.IsHost || !AllReady())
        {

            return;
        }
        Play.interactable = false;
        NetworkManager.Singleton.SceneManager.LoadScene(sceneToLoad, LoadSceneMode.Single);
    }
}
