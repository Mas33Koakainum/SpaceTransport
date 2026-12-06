using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class ConnectButton : MonoBehaviour
{
    [SerializeField] private TMP_InputField ipInput;

    public void Connect()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("Nie znaleziono NetworkManager.Singleton.");
            return;
        }

        if (NetworkManager.Singleton.IsClient ||
            NetworkManager.Singleton.IsHost ||
            NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("Po³¹czenie sieciowe jest ju¿ aktywne.");
            return;
        }

        UnityTransport transport =
            NetworkManager.Singleton.GetComponent<UnityTransport>();

        if (transport == null)
        {
            Debug.LogError("NetworkManager nie ma komponentu UnityTransport.");
            return;
        }

        string address = ipInput != null
            ? ipInput.text.Trim()
            : string.Empty;

        if (string.IsNullOrWhiteSpace(address))
            address = "127.0.0.1";

        transport.SetConnectionData(
            address,
            transport.ConnectionData.Port);

        Debug.Log(
            $"£¹czenie z {address}:{transport.ConnectionData.Port}");

        NetworkManager.Singleton.StartClient();
    }
}