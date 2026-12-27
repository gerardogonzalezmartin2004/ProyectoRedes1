using Unity.Netcode;
using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject backToLobbyButton;

    // Volver a la sala solo lo puede pulsar el host
    private void Start()
    {
        backToLobbyButton.SetActive(NetworkManager.Singleton.IsHost);
        IsPaused = false;
        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        IsPaused = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) 
        {
            SetPause(!IsPaused);

        }
    }

    // La partida sigue para los demas, solo se abre el menu y se suelta el raton
    public void SetPause(bool paused)
    {
        IsPaused = paused;
        panel.SetActive(paused);
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;// este ? es otra forma de escribir: if (paused) Cursor.lockState = CursorLockMode.None; else Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    public void Continuar()
    {
        SetPause(false);
    }

    public void OutDisconnectFromTheGame()
    {
        CallbackNetworkManager.Disconnect();
    }

    public void BackToLobby()
    {
        GameNetworkData.Singleton.BackToLobby();
    }
}
