using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class NetworkPlayerController : NetworkBehaviour
{
    private PlayerInput input;
    private Rigidbody rb;

    public float moveSpeed = 5f;
    public float jumpForce = 5f;

    private Vector2 moveInput;
    private bool jumpPressed;

    // Serwerowe bufory inputu — wykorzystywane w FixedUpdate (authoritative)
    private Vector2 serverMoveInput = Vector2.zero;
    private bool serverJumpRequested = false;

    private readonly HashSet<int> groundContacts = new();

    [Header("References")]
    public Transform visual;        // obiekt Visual / model gracza + CameraHolder
    public Transform cameraHolder;  // kamera do pitch

    [Header("Jump")]
    [SerializeField] private float groundCheckDistance = 0.25f;
    [SerializeField] private LayerMask groundLayers = ~0;

    private void Awake()
    {
        input = new PlayerInput();
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
            return;

    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {

        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        jumpPressed = true;
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (SpaceTransportChat.IsChatOpen)
        {
            moveInput = Vector2.zero;
            jumpPressed = false;
            SubmitInputServerRpc(Vector2.zero, false);
            return;
        }

        ReadMovement();

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpPressed = true;
        }

        SubmitInputServerRpc(moveInput, jumpPressed);

        jumpPressed = false;
    }

    private void ReadMovement()
    {
        moveInput = Vector2.zero;

        if (Keyboard.current.wKey.isPressed)
            moveInput.y += 1;

        if (Keyboard.current.sKey.isPressed)
            moveInput.y -= 1;

        if (Keyboard.current.dKey.isPressed)
            moveInput.x += 1;

        if (Keyboard.current.aKey.isPressed)
            moveInput.x -= 1;

        moveInput.Normalize();
    }

    [ServerRpc]
    private void SubmitInputServerRpc(Vector2 move, bool jump, ServerRpcParams rpcParams = default)
    {
        // zapisujemy ostatni input od klienta; wykonywanie ruchu robimy w FixedUpdate (server)
        serverMoveInput = move;
        if (jump)
            serverJumpRequested = true;
    }

    // FixedUpdate uruchamiany zgodnie z pętlą fizyki — daje stabilny, niezależny od FPS ruch
    private void FixedUpdate()
    {
        if (!IsServer)
            return;

        if (serverMoveInput != Vector2.zero && visual != null)
        {
            Vector3 forward = visual.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = visual.right;
            right.y = 0f;
            right.Normalize();

            Vector3 moveDir =
                (forward * serverMoveInput.y + right * serverMoveInput.x).normalized;

            ApplyMovement(moveDir, Time.fixedDeltaTime);
        }

        if (serverJumpRequested)
        {
            serverJumpRequested = false;

            if (groundContacts.Count > 0)
                Jump();
        }
    }

    // Aplikujemy ruch używając fixedDeltaTime (stabilne dla fizyki)
    private void ApplyMovement(Vector3 moveDir, float deltaTime)
    {
        if (moveDir == Vector3.zero) return;
        rb.MovePosition(rb.position + moveDir * moveSpeed * deltaTime);
    }

    private bool IsGrounded()
    {
        Collider playerCollider = GetComponentInChildren<Collider>();

        if (playerCollider == null)
        {
            Debug.LogWarning("Gracz nie ma Collidera.");
            return false;
        }

        Bounds bounds = playerCollider.bounds;

        Vector3 origin = bounds.center;
        float distance = bounds.extents.y + groundCheckDistance;

        bool grounded = Physics.Raycast(
            origin,
            Vector3.down,
            distance,
            ~0,
            QueryTriggerInteraction.Ignore);

        Debug.DrawRay(
            origin,
            Vector3.down * distance,
            grounded ? Color.green : Color.red);

        return grounded;
    }

    private void Jump()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        rb.linearVelocity = velocity;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!IsServer)
            return;

        if (!IsGroundLayer(collision.gameObject.layer))
            return;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                groundContacts.Add(collision.collider.GetInstanceID());
                return;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!IsServer)
            return;

        groundContacts.Remove(collision.collider.GetInstanceID());
    }

    private bool IsGroundLayer(int layer)
    {
        return (groundLayers.value & (1 << layer)) != 0;
    }
}