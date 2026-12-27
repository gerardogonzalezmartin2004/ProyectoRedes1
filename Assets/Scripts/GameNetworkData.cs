using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable] //esto es serializable para que se pueda enviar por la red, INetworkSerializable es la interfaz de Unity Netcode
public class NetworkUserGameData : INetworkSerializable
{
    public bool isReady = false;
    public string networkPlayerName;
    public ulong networkPlayerId;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref networkPlayerId);
        serializer.SerializeValue(ref networkPlayerName);
        serializer.SerializeValue(ref isReady);
    }
}

// Un mensaje del chat, si receiver esta vacio es para todos
[Serializable]
public class ChatMessageData : INetworkSerializable
{
    public string sender = "";
    public string receiver = "";
    public string text = "";
    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref sender);
        serializer.SerializeValue(ref receiver);
        serializer.SerializeValue(ref text);
    }
}

public class GameNetworkData : NetworkBehaviour
{
    private static GameNetworkData singleton;
    public static GameNetworkData Singleton => singleton;

    private const int maxNameLength = 16;
    private const int maxMessageLength = 200;
    private const int maxHistory = 50;

    public TMP_Text joinCodeValue;
    public string localPlayerName;
    public List<NetworkUserGameData> conecctedUsers = new List<NetworkUserGameData>();
    public List<ChatMessageData> chatMessages = new List<ChatMessageData>(); // lo que ve este jugador
    private List<ChatMessageData> serverHistory = new List<ChatMessageData>(); // solo lo rellena el servidor

    public event Action PlayerListOnChange;
    public event Action ChatOnChange;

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
        NetworkManager.Singleton.OnClientDisconnectCallback += MethodCalledOnClientDisconnected;
    }

    // Al entrar en la partida cada jugador se presenta al servidor
    public override void OnNetworkSpawn()
    {
        NewNetworkCLientConeccetRpc(localPlayerName);
    }

    // Al salir se vacia todo para no arrastrar datos a la siguiente sala
    public override void OnNetworkDespawn()
    {
        conecctedUsers.Clear();
        chatMessages.Clear();
        serverHistory.Clear();
    }

    public bool ReadyStatus(ulong networkPlayerId)
    {
        NetworkUserGameData user = FindUser(networkPlayerId);
        return user != null && user.isReady;
    }

    public NetworkUserGameData FindUser(ulong networkPlayerId)
    {
        return conecctedUsers.Find(user => user.networkPlayerId == networkPlayerId);
    }

    // El id sale del propio RPC, asi nadie puede hacerse pasar por otro
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void NewNetworkCLientConeccetRpc(string playerName, RpcParams rpcParams = default)
    {
        ulong playerId = rpcParams.Receive.SenderClientId;
        NetworkUserGameData newConectedUser = new NetworkUserGameData();
        newConectedUser.networkPlayerId = playerId;
        newConectedUser.networkPlayerName = GetFreeName(playerName);
        conecctedUsers.Add(newConectedUser);
        UpdateUserConnectedRPC(conecctedUsers.ToArray());
        SendHistory(newConectedUser);
    }

    // Si el nombre ya esta en la sala se le pone un numero detras
    private string GetFreeName(string playerName)
    {
        string baseName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();// este ? es otra forma de escribir: if (string.IsNullOrWhiteSpace(playerName)) baseName = "Player"; else baseName = playerName.Trim();
        if (baseName.Length > maxNameLength) 
        {
            baseName = baseName.Substring(0, maxNameLength);

        }
        string freeName = baseName;
        for (int i = 2; conecctedUsers.Any(user => user.networkPlayerName == freeName); i++) // el => es otra forma de escribir: foreach (NetworkUserGameData user in conecctedUsers) if (user.networkPlayerName == freeName) return true; else return false;
        {
            freeName = baseName + " " + i;
        }
        return freeName;
    }

    private void MethodCalledOnClientDisconnected(ulong playerId)
    {
        // IsSpawned evita mandar RPC cuando el propio host se esta apagando
        if (!IsSpawned || !IsServer)
        {
            return;
        }
        conecctedUsers.RemoveAll(user => user.networkPlayerId == playerId);// el  => es otra forma de escribir: foreach (NetworkUserGameData user in conecctedUsers) if (user.networkPlayerId == playerId) conecctedUsers.Remove(user);
        UpdateUserConnectedRPC(conecctedUsers.ToArray());
    }

    // Llega a todos con la lista completa y avisa a la interfaz con el evento
    [Rpc(SendTo.Everyone)]
    private void UpdateUserConnectedRPC(NetworkUserGameData[] userConnected)
    {
        conecctedUsers = userConnected.ToList();
        PlayerListOnChange?.Invoke();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]// Todos los clientes piden al servidor que cambie su estado de listo/no listo
    public void UpdatePlayerReadyStatusRPC(bool newReadyStatus, RpcParams rpcParams = default)
    {
        NetworkUserGameData user = FindUser(rpcParams.Receive.SenderClientId);
        if (user == null)
        {
            return;
        }
        user.isReady = newReadyStatus;
        UpdateUserConnectedRPC(conecctedUsers.ToArray());
    }

    // El host devuelve a todos a la sala y hay que volver a dar a listo
    public void BackToLobby()
    {
        if (!IsServer)
        {
            return;
        }
        foreach (NetworkUserGameData user in conecctedUsers) user.isReady = false;
        UpdateUserConnectedRPC(conecctedUsers.ToArray());
        NetworkManager.Singleton.SceneManager.LoadScene("Chat", LoadSceneMode.Single);
    }

    // El servidor revisa el mensaje, lo guarda y lo reparte a quien toque
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SendChatMessageRpc(string text, string receiver, RpcParams rpcParams = default)
    {
        NetworkUserGameData sender = FindUser(rpcParams.Receive.SenderClientId);
        if (sender == null || string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        if (text.Length > maxMessageLength)
        {
            text = text.Substring(0, maxMessageLength);
        } 
        

        ChatMessageData message = new ChatMessageData { sender = sender.networkPlayerName, receiver = receiver ?? "", text = text.Trim() };
        if (message.receiver == "")
        {
            ReceiveChatMessageRpc(message, RpcTarget.Everyone);
            serverHistory.Add(message);
            if (serverHistory.Count > maxHistory) 
            {
                serverHistory.RemoveAt(0);

            }
        }
        else
        {
            NetworkUserGameData target = conecctedUsers.Find(user => user.networkPlayerName == message.receiver);
            if (target == null)
            {
                return;
            }
            ReceiveChatMessageRpc(message, RpcTarget.Single(sender.networkPlayerId, RpcTargetUse.Temp));
            if (target != sender) 
            {
                ReceiveChatMessageRpc(message, RpcTarget.Single(target.networkPlayerId, RpcTargetUse.Temp));

            }
        }
    }

    // lo utlizamos este  rpc (SpecifiedInParams ) y no los otros pq queremos que el mensaje llegue solo a los clientes que le indiquemos, no a todos y por eso utlizamos los RpcParams en el metodo ReceiveChatMessageRpc, para indicar a quien le llega el mensaje
    [Rpc(SendTo.SpecifiedInParams)]
    private void ReceiveChatMessageRpc(ChatMessageData message, RpcParams rpcParams)
    {
        chatMessages.Add(message);
        ChatOnChange?.Invoke();
    }

    // Quien entra tarde recibe los mensajes publicos, los privados no se guardan
    private void SendHistory(NetworkUserGameData user)
    {
        foreach (ChatMessageData message in serverHistory)
        {
            ReceiveChatMessageRpc(message, RpcTarget.Single(user.networkPlayerId, RpcTargetUse.Temp));
        }
    }
}
