using System.Net.NetworkInformation;
using Unity.Netcode;
using UnityEngine;

public class TriggerInteractElement : MonoBehaviour
{
    [SerializeField] GameObject associateInteractablePlatform;
    public bool isPlayerInSide = false;
    private void Start()
    {
        associateInteractablePlatform.SetActive(false);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInSide = true;
            UpadateAssociateInteractablePlatformStatusRpc(isPlayerInSide);

        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInSide = false;
            UpadateAssociateInteractablePlatformStatusRpc(isPlayerInSide);
        }
    }
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void UpadateAssociateInteractablePlatformStatusRpc(bool newPlatformStatus)
    {
        associateInteractablePlatform.SetActive(newPlatformStatus);
    }
}
