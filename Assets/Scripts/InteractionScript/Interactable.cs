using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(NetworkObject))]
public class Interactable : NetworkBehaviour
{
    public enum MinigameType
    {
        WireConnection,
        SimonSequence,
        CodeLock
    }

    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private MinigameType minigameType = MinigameType.WireConnection;

    private Outline outline;

    public string message;
    public UnityEvent onInteraction;

    private void Start()
    {
        outline = GetComponent<Outline>();

        if (outline != null)
            DisableOutline();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.fKey.wasPressedThisFrame && IsLookingAtObject())
            Interact();
    }

    public void Interact()
    {
        if (!IsSpawned)
            return;

        if (WireConnectionMinigame.IsOpen || SimonMinigame.IsOpen || CodeLockMinigame.IsOpen)
            return;

        Debug.Log($"Interakcja z obiektem: {gameObject.name}");

        onInteraction?.Invoke();

        switch (minigameType)
        {
            case MinigameType.SimonSequence:
                SimonMinigame.OpenFor(this);
                break;
            case MinigameType.CodeLock:
                CodeLockMinigame.OpenFor(this);
                break;
            default:
                WireConnectionMinigame.OpenFor(this);
                break;
        }
    }

    public void CompleteInteraction()
    {
        if (!IsSpawned)
            return;
        RemoveForEveryoneRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RemoveForEveryoneRpc()
    {
        if (!IsSpawned)
            return;

        NetworkObject.Despawn(false);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (outline == null)
            outline = GetComponent<Outline>();

        SetObjectVisible(true);
        DisableOutline();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        SetObjectVisible(false);
    }

    private void SetObjectVisible(bool visible)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
            renderer.enabled = visible;

        Collider[] colliders = GetComponentsInChildren<Collider>(true);

        foreach (Collider collider in colliders)
            collider.enabled = visible;

        if (outline != null)
            outline.enabled = false;
    }

    private bool IsLookingAtObject()
    {
        Camera playerCamera = Camera.main;

        if (playerCamera == null)
            return false;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            return false;

        Interactable interactable = hit.collider.GetComponentInParent<Interactable>();

        return interactable == this;
    }

    public void DisableOutline()
    {
        if (outline != null)
            outline.enabled = false;
    }

    public void EnableOutline()
    {
        if (outline != null)
            outline.enabled = true;
    }
}
