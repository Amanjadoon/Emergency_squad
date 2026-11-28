using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TruckDriver : MonoBehaviour
{
    public float maxSpeed = 20f;
    public float reverseSpeed = 7f;
    public float acceleration = 7f;
    public float brakePower = 18f;
    public float turnSpeed = 70f;
    public float enterDistance = 6f;

    [HideInInspector] public GameObject player;

    Rigidbody rb;
    bool driving;
    float throttle, steer;
    bool handbrake;

    Camera cam;
    Transform camParent;
    Vector3 camLocalPos;
    Quaternion camLocalRot;
    MonoBehaviour[] camScripts;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        bool fPressed = false;
        float h = 0f, v = 0f;
        handbrake = false;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            fPressed = kb.fKey.wasPressedThisFrame;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            handbrake = kb.spaceKey.isPressed;
        }
#else
        fPressed = Input.GetKeyDown(KeyCode.F);
        h = Input.GetAxisRaw("Horizontal");
        v = Input.GetAxisRaw("Vertical");
        handbrake = Input.GetKey(KeyCode.Space);
#endif
        throttle = v;
        steer = h;

        if (!driving)
        {
            if (fPressed && player != null &&
                Vector3.Distance(player.transform.position, transform.position) <= enterDistance)
                EnterTruck();
        }
        else if (fPressed)
        {
            float speed = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;
            if (speed < 3f) ExitTruck();
        }
    }

    void FixedUpdate()
    {
        Vector3 vel = rb.linearVelocity;
        Vector3 flat = new Vector3(vel.x, 0f, vel.z);

        if (!driving)
        {
            // parked: stop sliding
            Vector3 stop = Vector3.MoveTowards(flat, Vector3.zero, 30f * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector3(stop.x, vel.y, stop.z);
            return;
        }

        float speed = Vector3.Dot(flat, transform.forward);

        if (handbrake)
            speed = Mathf.MoveTowards(speed, 0f, brakePower * 1.5f * Time.fixedDeltaTime);
        else if (throttle > 0.1f)
            speed += (speed < 0f ? brakePower : acceleration) * Time.fixedDeltaTime;
        else if (throttle < -0.1f)
            speed -= (speed > 0f ? brakePower : acceleration) * Time.fixedDeltaTime;
        else
            speed = Mathf.MoveTowards(speed, 0f, 5f * Time.fixedDeltaTime);

        speed = Mathf.Clamp(speed, -reverseSpeed, maxSpeed);

        // steering works only while moving, and gets gentler at high speed
        float steerFactor = Mathf.Clamp(speed / 4f, -1f, 1f);
        float speedPenalty = Mathf.Lerp(1f, 0.55f, Mathf.Abs(speed) / maxSpeed);
        float turn = steer * turnSpeed * steerFactor * speedPenalty * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turn, 0f));

        Vector3 move = transform.forward * speed;
        move.y = vel.y;
        rb.linearVelocity = move;
    }

    void LateUpdate()
    {
        if (!driving || cam == null) return;

        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        flatForward.Normalize();

        Vector3 target = transform.position - flatForward * 12f + Vector3.up * 6f;
        cam.transform.position = Vector3.Lerp(cam.transform.position, target, 5f * Time.deltaTime);

        Vector3 lookAt = transform.position + Vector3.up * 2f;
        Quaternion look = Quaternion.LookRotation(lookAt - cam.transform.position);
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, 7f * Time.deltaTime);
    }

    void EnterTruck()
    {
        driving = true;
        cam = Camera.main;
        if (cam != null)
        {
            camParent = cam.transform.parent;
            camLocalPos = cam.transform.localPosition;
            camLocalRot = cam.transform.localRotation;
            cam.transform.SetParent(null, true);

            camScripts = cam.GetComponents<MonoBehaviour>();
            foreach (var s in camScripts) if (s != null) s.enabled = false;
        }
        if (player != null) player.SetActive(false);
    }

    void ExitTruck()
    {
        driving = false;
        if (player != null)
        {
            Vector3 pos = transform.position - transform.right * 3.5f + Vector3.up * 0.5f;
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = pos;
            player.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            player.SetActive(true);
            if (cc != null) cc.enabled = true;
        }
        if (cam != null)
        {
            cam.transform.SetParent(camParent, false);
            cam.transform.localPosition = camLocalPos;
            cam.transform.localRotation = camLocalRot;
            if (camScripts != null)
                foreach (var s in camScripts) if (s != null) s.enabled = true;
        }
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 26;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        if (driving)
        {
            GUI.Label(new Rect(20, Screen.height - 50, 900, 40),
                      "WASD / Arrows: drive    Space: handbrake    F: exit (slow down first)", style);
        }
        else if (player != null && player.activeInHierarchy &&
                 Vector3.Distance(player.transform.position, transform.position) <= enterDistance)
        {
            GUI.Label(new Rect(Screen.width / 2f - 200, Screen.height - 120, 400, 40),
                      "Press F to drive the fire truck", style);
        }
    }
}