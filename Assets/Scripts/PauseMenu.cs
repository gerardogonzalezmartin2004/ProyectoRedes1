using Unity.Netcode;
using UnityEngine;

public class PauseMenu : MonoBehaviour
{
   
    public string LobbySceneName = "Chat";
    public void OutDisconnectFromTheGame()
    {
      NetworkManager.Singleton.Shutdown();
    }
    public void BackToLobby()
    {
        if(NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(LobbySceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }
      
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (UnityEngine.Cursor.lockState == CursorLockMode.Locked)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.None;
               
            }
            else
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
             
            }
            if(Cursor.visible == true)
            {
                Cursor.visible = false;
            }
            else
            {
                Cursor.visible = true;
            }
        }
    }
}
