using Unity.Netcode;
using UnityEngine;

public class VictoriaManager : MonoBehaviour
{
    [SerializeField] private GameObject botonVolver;
    [SerializeField] private GameObject textoEspera;

    // El host decide si se vuelve a la sala, los demas ven el texto de espera
    private void Start()
    {
        botonVolver.SetActive(NetworkManager.Singleton.IsHost);
        textoEspera.SetActive(!NetworkManager.Singleton.IsHost);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void VolverASala()
    {
        GameNetworkData.Singleton.BackToLobby();
    }

    public void Salir()
    {
        CallbackNetworkManager.Disconnect();
    }
}
