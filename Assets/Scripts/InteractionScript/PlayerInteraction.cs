using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField]
    [Min(0f)]
    private float playerReach = 3f;

    [SerializeField]
    [Min(0.01f)]
    private float interactionRadius = 0.25f;

    private Camera playerCamera;
    private Interactable currentInteractable;
    private NetworkObject playerNetworkObject;

    private void Awake()
    {
        Debug.Log("PlayerInteraction: Awake");

        playerNetworkObject = GetComponentInParent<NetworkObject>();
        playerCamera = Camera.main;

        if (playerCamera == null)
        {
            Debug.LogError(
                "PlayerInteraction: nie znaleziono kamery. Kamera musi mieæ tag MainCamera.");
        }
    }

    private void Update()
    {
        if (playerNetworkObject == null ||
            !playerNetworkObject.IsSpawned ||
            !playerNetworkObject.IsOwner)
        {
            return;
        }

        if (SpaceTransportChat.IsChatOpen)
            return;

        Debug.DrawRay(
            playerCamera != null ? playerCamera.transform.position : Vector3.zero,
            playerCamera != null ? playerCamera.transform.forward * playerReach : Vector3.forward,
            Color.red);

        CheckInteraction();

        if (Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (currentInteractable != null)
                currentInteractable.Interact();
        }
    }

    private void CheckInteraction()
    {
        if (playerCamera == null)
        {
            DisableCurrentInteractable();
            return;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward);

        if (!Physics.SphereCast(
                ray,
                interactionRadius,
                out RaycastHit hit,
                playerReach))
        {
            DisableCurrentInteractable();
            return;
        }

        Interactable newInteractable =
            hit.collider.GetComponentInParent<Interactable>();

        if (newInteractable == null ||
            !newInteractable.enabled)
        {
            DisableCurrentInteractable();
            return;
        }

        if (newInteractable != currentInteractable)
        {
            DisableCurrentInteractable();
            SetNewCurrentInteractable(newInteractable);
        }
    }

    private void SetNewCurrentInteractable(Interactable newInteractable)
    {
        currentInteractable = newInteractable;
        Debug.Log($"Wykryto obiekt: {newInteractable.gameObject.name}");
        currentInteractable.EnableOutline();
    }

    private void DisableCurrentInteractable()
    {
        if (currentInteractable == null)
        {
            return;
        }

        currentInteractable.DisableOutline();
        currentInteractable = null;
    }

    private void OnDrawGizmosSelected()
    {
        Camera cameraToUse = playerCamera != null
            ? playerCamera
            : Camera.main;

        if (cameraToUse == null)
        {
            return;
        }

        Vector3 origin = cameraToUse.transform.position;
        Vector3 direction = cameraToUse.transform.forward;
        Vector3 end = origin + direction * playerReach;

        // Linia œrodka promienia.
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, end);

        // Pocz¹tek i koniec obszaru SphereCast.
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, interactionRadius);
        Gizmos.DrawWireSphere(end, interactionRadius);

        // Linia pomocnicza wskazuj¹ca kierunek kamery.
        Gizmos.color = Color.green;
        Gizmos.DrawRay(origin, direction);
    }
}
