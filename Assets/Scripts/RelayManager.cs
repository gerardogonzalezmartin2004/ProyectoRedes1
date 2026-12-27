using System;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class RelayManager : MonoBehaviour // Singleton que se encarga de crear y unirse a salas con Relay, y de guardar el codigo de la sala en GameNetworkData
{
    public TMP_InputField roomCodeInput;
    public TMP_InputField playerNameInput;
    [SerializeField] private MenuManager menuManager;
    private const string relayRegion = "europe-west4"; 
    private bool isConnecting = false; // evita dobles clics mientras responde Relay

    private void Start()
    {
        GameNetworkData.Singleton.joinCodeValue.text = "- -";
    }

    // Relay pide una sesion, solo se inicia si no la habia ya
    private async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) 
        {
            await UnityServices.InitializeAsync();

        }
        if (!AuthenticationService.Instance.IsSignedIn) 
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        }
    }

    public async void CreateRoom() // hace de host y crea la sala, devuelve el codigo de la sala
    {
        await Connect("Creando sala...", "No se pudo crear la sala, revisa tu conexión", async () =>
        {
            GameNetworkData.Singleton.joinCodeValue.text = await StartHostWithRelay();
        });
    }

    public async void JoinRoom()// se une a la sala con el codigo, si falla muestra un aviso
    {
        string roomCode = roomCodeInput.text.Trim().ToUpper();
        if (roomCode == "")
        {
            menuManager.ShowStatus("Escribe el código de la sala");
            return;
        }
        await Connect("Entrando...", "No se pudo entrar, revisa el código y tu conexión", async () =>
        {
            await StartClientWithRelay(roomCode);
        });
    }

    // Parte comun de crear y unirse: nombre, sesion y aviso si algo falla
    private async Task Connect(string waitMessage, string errorMessage, Func<Task> action)
    {
        if (isConnecting || NetworkManager.Singleton.IsListening || !menuManager.SavePlayerName())
        {
            return;
        }
        isConnecting = true;
        menuManager.ShowStatus(waitMessage);
        try
        {
            await SignIn();
            await action();
        }
        catch (Exception error)
        {
            Debug.LogWarning(error.Message);
            if (menuManager != null) 
            {
                
                menuManager.ShowStatus(errorMessage);

            }
        }
        isConnecting = false;
    }

    // Hace de host y devuelve el codigo de la sala, si falla lanza q ha fallado
    private async Task<string> StartHostWithRelay(int maxConnections = 6)
    {
        Allocation allocationForRelay = await RelayService.Instance.CreateAllocationAsync(maxConnections, relayRegion);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocationForRelay.AllocationId);
        SetRelayConnection(AllocationUtils.ToRelayServerData(allocationForRelay, "wss"));
        if (!NetworkManager.Singleton.StartHost()) 
        {
            throw new Exception("StartHost ha fallado");

        }
        return joinCode;
    }

    // Relay va por WebSocket (TCP) porque hay redes que tiran los paquetes UDP
    private void SetRelayConnection(RelayServerData relayData)
    {
        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.UseWebSockets = true;
        transport.SetRelayServerData(relayData);
    }
    // Se une a la sala con el codigo, si falla lanza q ha fallado
    private async Task StartClientWithRelay(string roomCode)
    {
        JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(roomCode);
        SetRelayConnection(AllocationUtils.ToRelayServerData(joinAllocation, "wss"));
        if (!NetworkManager.Singleton.StartClient()) 
        {
            throw new Exception("StartClient ha fallado");

        }
        GameNetworkData.Singleton.joinCodeValue.text = roomCode;
    }
}
