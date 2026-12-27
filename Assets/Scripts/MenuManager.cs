using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class MenuManager : MonoBehaviour // Singleton que se encarga de gestionar el menu principal, y de guardar el nombre del jugador y la direccion de conexion en GameNetworkData
{
    public TMP_InputField inputlocalPlayerName;
    public TMP_InputField inputLocalAddress;
    public TMP_InputField inputLocalPortAdress;
    public TMP_Text statusText;

    // Pone un nombre por defecto y ensena el aviso si venimos de una desconexion
    private void Start()
    {
        string[] ramdomNames = { "Player1", "Player2", "Player3", "Player4", "Player5" };
        inputlocalPlayerName.text = string.IsNullOrEmpty(GameNetworkData.Singleton.localPlayerName) ? ramdomNames[Random.Range(0, ramdomNames.Length)] : GameNetworkData.Singleton.localPlayerName;
        ShowStatus(CallbackNetworkManager.menuMessage);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ShowStatus(string message)
    {
        statusText.text = message;
    }

    // Comprueba el nombre y lo guarda, lo usan Internet y red local
    public bool SavePlayerName()
    {
        if (string.IsNullOrWhiteSpace(inputlocalPlayerName.text))
        {
            ShowStatus("Escribe un nombre antes de conectarte");
            return false;
        }
        GameNetworkData.Singleton.localPlayerName = inputlocalPlayerName.text.Trim();
        return true;
    }
    // Comprueba la IP y el puerto y los guarda, lo usa solo red local
    public void StartLocalHost()
    {
        if (NetworkManager.Singleton.IsListening || !SavePlayerName() || !SetConnectionData())
        {

            return;
        }
        if (!NetworkManager.Singleton.StartHost())
        {
            ShowStatus("No se pudo crear la sala, prueba con otro puerto");

        }
    }


    public void StartLocalClient()
    {
        if (NetworkManager.Singleton.IsListening || !SavePlayerName() || !SetConnectionData())
        {

            return;
        }
        ShowStatus(NetworkManager.Singleton.StartClient() ? "Conectando..." : "No se pudo conectar");
    }

    // SetConnectionData quita la configuracion de Relay, y 0.0.0.0 deja entrar a otros PC de la red
    private bool SetConnectionData()
    {
        if (string.IsNullOrWhiteSpace(inputLocalAddress.text) || !ushort.TryParse(inputLocalPortAdress.text, out ushort portValue))
        {
            ShowStatus("Revisa la IP y el puerto");
            return false;
        }
        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.UseWebSockets = false; // en red local se usa UDP, que es mas rapido
        transport.SetConnectionData(inputLocalAddress.text.Trim(), portValue, "0.0.0.0");
        return true;
    }

    // En el menu no hay partida, asi que EXIT cancela la conexion o cierra el juego
    public void DisconectFromNetcode()
    {
        if (NetworkManager.Singleton.IsListening)
        {
            CallbackNetworkManager.Disconnect();

        }
        else Application.Quit();
    }
}
