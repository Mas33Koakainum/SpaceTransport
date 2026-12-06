using Unity.Netcode;
using UnityEngine;

public class GameObiectSetActiveFalseMultiplayer : NetworkBehaviour
{
    [SerializeField]
    private GameObject targetObject;

    private readonly NetworkVariable<bool> isObjectActive = new(
        true,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private void Awake()
    {
        if (targetObject == null)
        {
            targetObject = gameObject;
        }
    }

    public override void OnNetworkSpawn()
    {
        isObjectActive.OnValueChanged += OnObjectActiveChanged;
        ApplyObjectActiveState(isObjectActive.Value);
    }

    public override void OnNetworkDespawn()
    {
        isObjectActive.OnValueChanged -= OnObjectActiveChanged;
    }

    public void SetObjectInactive()
    {
        SetObjectActiveServerRpc(false);
    }

    public void SetObjectActive()
    {
        SetObjectActiveServerRpc(true);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SetObjectActiveServerRpc(bool active)
    {
        isObjectActive.Value = active;
    }

    private void OnObjectActiveChanged(bool previousValue, bool newValue)
    {
        ApplyObjectActiveState(newValue);
    }

    private void ApplyObjectActiveState(bool active)
    {
        if (targetObject != null)
        {
            targetObject.SetActive(active);
        }
    }
}
