using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private float jumpForce = 12f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Visuals & Animation")]
    [SerializeField] private Transform visualsTransform;

    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rigitBody;
    private Animator animator;

    private bool isGrounded;
    private bool isFacingRight = true;

    private void Awake()
    {
        playerControls = new PlayerControls();
        rigitBody = GetComponent<Rigidbody2D>();
        animator = visualsTransform.GetComponent<Animator>();

        playerControls.Movement.Jump.performed += OnJump;
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    private void Update()
    {
        PlayerInput();
        CheckIsGrounded();
        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void PlayerInput()
    {
        movement = playerControls.Movement.Move.ReadValue<Vector2>();
    }

    private void CheckIsGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void Move()
    {
        rigitBody.linearVelocity = new Vector2(movement.x * moveSpeed, rigitBody.linearVelocity.y);
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        if (isGrounded)
        {
            rigitBody.linearVelocity = new Vector2(rigitBody.linearVelocity.x, jumpForce);
        }
    }

    private void UpdateAnimations()
    {
        // Feed movement speed and ground status into Animator
        animator.SetFloat("Speed", Mathf.Abs(movement.x));
        animator.SetBool("IsGrounded", isGrounded);

        // Handle left/right direction changes
        if (movement.x > 0.01f && !isFacingRight)
        {
            Flip();
        }
        else if (movement.x < -0.01f && isFacingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;

        Vector3 localScale = visualsTransform.localScale;
        localScale.x *= -1f;
        visualsTransform.localScale = localScale;

        // Play the animated turn when reversing direction on the ground
        if (isGrounded)
        {
            animator.SetTrigger("Turn");
        }
    }
}