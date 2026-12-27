using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// Solo dibuja el chat, los mensajes y los RPC estan en GameNetworkData
public class ChatManager : NetworkBehaviour
{
    [SerializeField] private TMP_Text chatLog;
    [SerializeField] private TMP_InputField chatMessageToSend;
    [SerializeField] private TMP_Text userListLog;
    [SerializeField] private TMP_Dropdown receiverDropdown;
    [SerializeField] private ScrollRect chatScroll;

    private void OnEnable()
    {
        GameNetworkData.Singleton.PlayerListOnChange += UpdateChatUserList;
        GameNetworkData.Singleton.ChatOnChange += UpdateChatLog;
        chatMessageToSend.onSubmit.AddListener(SendWithEnter);
        UpdateChatUserList();
        UpdateChatLog();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        if (GameNetworkData.Singleton != null)
        {
            GameNetworkData.Singleton.PlayerListOnChange -= UpdateChatUserList;
            GameNetworkData.Singleton.ChatOnChange -= UpdateChatLog;
        }
        chatMessageToSend.onSubmit.RemoveListener(SendWithEnter);
    }

    // Rellena la lista de usuarios y el desplegable de destinatarios
    public void UpdateChatUserList()
    {
        string selected = SelectedReceiver();
        List<string> options = new List<string> { "Todos" };
        userListLog.text = "";
        foreach (NetworkUserGameData user in GameNetworkData.Singleton.conecctedUsers)
        {
            userListLog.text += Clean(user.networkPlayerName) + " - " + (user.isReady ? "Listo" : "No Listo") + "\n";
            if (user.networkPlayerId != NetworkManager.Singleton.LocalClientId) 
            {
                options.Add(user.networkPlayerName);

            }
        }
        receiverDropdown.ClearOptions();
        receiverDropdown.AddOptions(options);
        receiverDropdown.SetValueWithoutNotify(Mathf.Max(0, options.IndexOf(selected)));
    }

    // Vuelve a escribir el chat entero y baja el scroll al ultimo mensaje
    private void UpdateChatLog()
    {
        string log = "";
        foreach (ChatMessageData message in GameNetworkData.Singleton.chatMessages)
        {
            string line = Clean(message.sender) + (message.receiver == "" ? "" : " > " + Clean(message.receiver)) + ": " + Clean(message.text);
            log += (message.receiver == "" ? line : "<color=#C04FD0>" + line + "</color>") + "\n";
        }
        chatLog.text = log;
        Canvas.ForceUpdateCanvases();
        chatScroll.verticalNormalizedPosition = 0f;
    }

    // Evita que alguien concreatemnete escriba un mensaje con etiquetas HTML y que se vea raro en el chat
    private string Clean(string text)
    {
        return text.Replace("<", "<\u200B");
    }

    private string SelectedReceiver()// Devuelve el nombre del destinatario seleccionado en el desplegable, o "" si es para todos
    {
        return receiverDropdown.value > 0 ? receiverDropdown.options[receiverDropdown.value].text : ""; // este ? es otra forma de escribir: if (receiverDropdown.value > 0) return receiverDropdown.options[receiverDropdown.value].text; else return "";
    }

    public void SendChatMessage()
    {
        if (string.IsNullOrWhiteSpace(chatMessageToSend.text))
        {
            return;
        }
        GameNetworkData.Singleton.SendChatMessageRpc(chatMessageToSend.text, SelectedReceiver());
        chatMessageToSend.text = "";
        chatMessageToSend.ActivateInputField();
    }

    private void SendWithEnter(string text)
    {
        SendChatMessage();
    }

    public void DisconectFromGame()
    {
        CallbackNetworkManager.Disconnect();
    }
}
