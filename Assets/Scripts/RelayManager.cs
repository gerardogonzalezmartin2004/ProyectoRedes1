using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class RelayManager : MonoBehaviour
{
    public TMP_InputField roomCodeInput;
    public TMP_InputField playerNameInput;

    private async void Start()
    {
        
        GameNetworkData.Singleton.joinCodeValue.text = "- -";
        NetworkManager.Singleton.OnClientStopped += ResetJoinCode;
        await UnityServices.InitializeAsync();
        await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private void ResetJoinCode (bool obj)
    {
        GameNetworkData.Singleton.joinCodeValue.text = "- -";
    }

    public async void CreateRoom()
    {
        GameNetworkData.Singleton.localPlayerName = playerNameInput.text;
        string joinCode = await StartHostWithRelay();
        GameNetworkData.Singleton.joinCodeValue.text = joinCode;
    }
    public  async void JoinRoom()
    {
        GameNetworkData.Singleton.localPlayerName = playerNameInput.text;
        await StartClientWithRelay(roomCodeInput.text);
    }
    private async Task<string> StartHostWithRelay(int maxConnections = 6)
    {
        Allocation allocationForRelay;
        try
        {
            allocationForRelay = await RelayService.Instance.CreateAllocationAsync(maxConnections);

        }
        catch 
        {
            throw;
        }
        if(allocationForRelay != null)
        {
           NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(AllocationUtils.ToRelayServerData(allocationForRelay, "dtls"));
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocationForRelay.AllocationId);
            return NetworkManager.Singleton.StartHost() ? joinCode : null;
        }
        else
        {
            return "error";
        }

    }
    private async Task<bool> StartClientWithRelay(string roomCode)
    {
        JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(roomCode);
        NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "dtls")); 
        bool hasJoined = !string.IsNullOrEmpty(roomCode) && NetworkManager.Singleton.StartClient();
        return hasJoined;
    }
}
