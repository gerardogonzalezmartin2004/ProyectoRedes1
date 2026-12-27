using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CallbackNetworkManager : MonoBehaviour // Singleton que se encarga de recibir los callbacks de Netcode y de cargar la escena del menu al desconectarse
{
    private static CallbackNetworkManager singleton;
    public static CallbackNetworkManager Singleton => singleton;

    public static string menuMessage = ""; // aviso que se ensena al volver al menu
    private static bool leavingOnPurpose = false;
    private bool transportFailed = false; // se ha cortado Internet o Relay
    private bool wasConnected = false; // distingue no llegar a entrar de perder la conexion

    public void Awake()
    {
        if (singleton == null)
        {
            singleton = this;
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    private void Start()
    {
        // 10 segundos para notar que alguien se ha caido o que la sala no responde, por defecto eran 30 y 60
        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.DisconnectTimeoutMS = 10000;
        transport.MaxConnectAttempts = 10;
        NetworkManager.Singleton.OnClientConnectedCallback += MethodCalledOnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += MethodCalledOnClientDisconnected;
        NetworkManager.Singleton.OnTransportFailure += MethodCalledOnTransportFailure;
    }

    // Todos los botones de salir pasan por aqui
    public static void Disconnect()
    {
        leavingOnPurpose = true;
        NetworkManager.Singleton.Shutdown();
    }

    // El host carga la sala con el SceneManager de red y los clientes le siguen
    private void MethodCalledOnClientConnected(ulong playerId)
    {
        leavingOnPurpose = false;
        if (playerId == NetworkManager.Singleton.LocalClientId)
        {
            wasConnected = true;
        }
        if (NetworkManager.Singleton.IsHost && playerId == NetworkManager.Singleton.LocalClientId)
        {
            NetworkManager.Singleton.SceneManager.LoadScene("Chat", LoadSceneMode.Single);
        }
    }

    // Si falla Relay o Internet, Netcode cierra la sala solo y aqui se apunta el motivo para el aviso
    private void MethodCalledOnTransportFailure()
    {
        transportFailed = true;
    }

    // Al volver al menu ya no hay red, por eso se usa la carga normal
    private void MethodCalledOnClientDisconnected(ulong playerId)
    {
        if (playerId == NetworkManager.Singleton.LocalClientId)
        {
            menuMessage = wasConnected ? "Se ha perdido la conexión con el host" : "No se pudo entrar, comprueba que la sala sigue abierta";
            if (transportFailed) 
            {
                menuMessage = "Se ha cortado la conexión, revisa tu Internet";

            }
            if (leavingOnPurpose) 
            {
                menuMessage = "";

            }
            transportFailed = false;
            leavingOnPurpose = false;
            wasConnected = false;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
