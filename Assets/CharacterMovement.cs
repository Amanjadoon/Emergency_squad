using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class CharacterMovement : MonoBehaviour
{
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float rotationSpeed = 10f;
    public float jumpHeight = 1.2f;
    public bool useCameraDirection = true;

    private const float gravity = -20f;

    private CharacterController controller;
    private Animator animator;
    private Transform cam;
    private Vector3 velocity;

    public bool isGrounded;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>(true);

        if (Camera.main != null)
            cam = Camera.main.transform;
    }

    void Start()
    {
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.SetFloat("Speed", 0f);
        }
        else
        {
            Debug.LogError("Animator not found in character!");
        }
    }

    void Update()
    {
        isGrounded = controller.isGrounded;

        // Input (arrow keys + WASD)
        float x = 0f;
        float z = 0f;

        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W)) z += 1f;
        if (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S)) z -= 1f;

        Vector3 input = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);

        bool moving = input.magnitude > 0.1f;
        bool running = moving && Input.GetKey(KeyCode.LeftShift);
        float currentSpeed = running ? runSpeed : walkSpeed;

        // Direction
        Vector3 move = input;

        if (useCameraDirection)
        {
            if (cam == null && Camera.main != null)
                cam = Camera.main.transform;

            if (cam != null)
            {
                Vector3 camForward = cam.forward;
                Vector3 camRight = cam.right;
                camForward.y = 0f;
                camRight.y = 0f;

                if (camForward.sqrMagnitude > 0.001f && camRight.sqrMagnitude > 0.001f)
                {
                    camForward.Normalize();
                    camRight.Normalize();
                    move = camForward * input.z + camRight * input.x;
                }
            }
        }

        // Rotation
        if (moving && move.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // Gravity
        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        // Jump
        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            if (animator != null)
                animator.SetTrigger("Jump");
        }

        velocity.y += gravity * Time.deltaTime;

        // Move
        Vector3 finalMove = move * currentSpeed;
        finalMove.y = velocity.y;

        controller.Move(finalMove * Time.deltaTime);

        // Animation
        if (animator != null)
        {
            float animationSpeed = 0f;

            if (moving)
                animationSpeed = running ? 4f : 2f;

            animator.SetFloat("Speed", animationSpeed);
            animator.SetBool("IsGrounded", isGrounded);
        }
    }
}