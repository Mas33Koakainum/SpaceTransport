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
        CodeLock,
        FrequencyMatch,
        GearMechanism,
        LeakSealing,
        PressureMaintenance,
        ThermalMaintenance,
        PowerMaintenance,
        OxygenMaintenance
    }

    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private MinigameType minigameType = MinigameType.WireConnection;
    private Outline outline;
    private MaterialPropertyBlock stateBlock;
    public string message;
    public UnityEvent onInteraction;
    public MinigameType CurrentMinigameType => minigameType;

    private void Start()
    {
        outline = GetComponent<Outline>();
        if (outline != null) DisableOutline();
    }

    private void Update()
    {
        RefreshMaintenanceColor();
        if (!IsSpawned || !IsOwner || Keyboard.current == null) return;
        if (Keyboard.current.fKey.wasPressedThisFrame && IsLookingAtObject()) Interact();
    }

    private void RefreshMaintenanceColor()
    {
        if ((int)minigameType < (int)MinigameType.PressureMaintenance) return;
        if (stateBlock == null) stateBlock = new MaterialPropertyBlock();
        Color color = ContinuousShipSystemMinigame.GetStateColor((ContinuousShipSystemMinigame.SystemKind)((int)minigameType - (int)MinigameType.PressureMaintenance));
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            renderer.GetPropertyBlock(stateBlock);
            stateBlock.SetColor("_BaseColor", color);
            stateBlock.SetColor("_Color", color);
            stateBlock.SetColor("_EmissionColor", color * 1.5f);
            renderer.SetPropertyBlock(stateBlock);
        }
    }

    public void Interact()
    {
        if (!IsSpawned) return;
        if (WireConnectionMinigame.IsOpen || SimonMinigame.IsOpen || CodeLockMinigame.IsOpen ||
            FrequencyMatchMinigame.IsOpen || GearMechanismMinigame.IsOpen || LeakSealingMinigame.IsOpen ||
            ContinuousShipSystemMinigame.AnyOpen) return;

        Debug.Log($"Interakcja z obiektem: {gameObject.name}");
        onInteraction?.Invoke();
        switch (minigameType)
        {
            case MinigameType.SimonSequence: SimonMinigame.OpenFor(this); break;
            case MinigameType.CodeLock: CodeLockMinigame.OpenFor(this); break;
            case MinigameType.FrequencyMatch: FrequencyMatchMinigame.OpenFor(this); break;
            case MinigameType.GearMechanism: GearMechanismMinigame.OpenFor(this); break;
            case MinigameType.LeakSealing: LeakSealingMinigame.OpenFor(this); break;
            case MinigameType.PressureMaintenance: ContinuousShipSystemMinigame.OpenFor(ContinuousShipSystemMinigame.SystemKind.Pressure); break;
            case MinigameType.ThermalMaintenance: ContinuousShipSystemMinigame.OpenFor(ContinuousShipSystemMinigame.SystemKind.Thermal); break;
            case MinigameType.PowerMaintenance: ContinuousShipSystemMinigame.OpenFor(ContinuousShipSystemMinigame.SystemKind.Power); break;
            case MinigameType.OxygenMaintenance: ContinuousShipSystemMinigame.OpenFor(ContinuousShipSystemMinigame.SystemKind.Oxygen); break;
            default: WireConnectionMinigame.OpenFor(this); break;
        }
    }

    public void CompleteInteraction()
    {
        if (!IsSpawned) return;
        RemoveForEveryoneRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RemoveForEveryoneRpc()
    {
        if (!IsSpawned) return;
        NetworkObject.Despawn(false);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (outline == null) outline = GetComponent<Outline>();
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
        foreach (Renderer renderer in renderers) renderer.enabled = visible;
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider collider in colliders) collider.enabled = visible;
        if (outline != null) outline.enabled = false;
    }

    private bool IsLookingAtObject()
    {
        Camera playerCamera = Camera.main;
        if (playerCamera == null) return false;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance)) return false;
        Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
        return interactable == this;
    }

    public void DisableOutline()
    {
        if (outline != null) outline.enabled = false;
    }

    public void EnableOutline()
    {
        if (outline != null) outline.enabled = true;
    }
}
