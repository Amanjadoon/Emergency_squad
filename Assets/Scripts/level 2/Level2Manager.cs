using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public partial class Level2Manager : MonoBehaviour
{
    public Transform player;
    [HideInInspector] public Transform injured;
    [HideInInspector] public Transform driver;
    [HideInInspector] public AccidentAutoCutscene scene;

    [Header("Settings")]
    public float patientLifeSeconds = 150f;
    public float wrongPenaltyPercent = 12f;
    public float reachDistance = 4f;
    public int menuSceneIndex = 0;

    static readonly Color Navy = new Color(0.04f, 0.07f, 0.16f, 1f);
    static readonly Color NavyLight = new Color(0.09f, 0.14f, 0.28f, 1f);
    static readonly Color Red = new Color(0.90f, 0.15f, 0.15f, 1f);
    static readonly Color RedBright = new Color(1.00f, 0.32f, 0.25f, 1f);
    static readonly Color Gold = new Color(1.00f, 0.78f, 0.25f, 1f);
    static readonly Color Green = new Color(0.20f, 0.78f, 0.40f, 1f);
    static readonly Color SoftText = new Color(0.80f, 0.86f, 0.95f, 1f);
    static readonly Color BtnBase = new Color(0.22f, 0.38f, 0.62f, 1f);
    static readonly Color BtnGood = new Color(0.20f, 0.70f, 0.35f, 1f);
    static readonly Color BtnBad = new Color(0.72f, 0.20f, 0.20f, 1f);

    class AidStep
    {
        public string title, question, hint, instruction, result;
        public string[] options;      // options[0] is always the correct item
        public int path, effect;
        public Color col;
    }

    class CheckItem
    {
        public Image box;
        public GameObject tick;
        public TextMeshProUGUI label;
        public bool done;
    }

    Canvas canvasComp;
    Transform canvasT;
    readonly Vector2 CENTER = new Vector2(0.5f, 0.5f);

    readonly string[] labels =
    {
        "Read the emergency alert",
        "Call the Ambulance",
        "Give first aid",
        "Question the driver",
        "Check driver's license",
        "Call 911 to arrest",
        "Driver arrested"
    };

    List<CheckItem> checklistItems = new List<CheckItem>();
    TextMeshProUGUI checklistCounter;

    AidStep[] aidSteps;
    string[] qTexts, qAnswers;
    bool[] qRelevant;
    int[] qOrder;
    bool[] qAsked = new bool[7];

    readonly string[] contactNames =
    {
        "Mom (Home)",
        "Taxi Service",
        "Pizza Palace",
        "911 - Emergency Police",
        "Dr. Ahmed (Clinic)"
    };

    int[] contactOrder = { 0, 1, 2, 3, 4 };
    int[] faOrder = { 0, 1, 2 };

    TextMeshProUGUI patientText, objectiveText, messageText, promptText;
    TextMeshProUGUI alertWarn, alertDist, endTitle, endBody;
    TextMeshProUGUI faStep, faTitle, faQuestion, faHint, faProgress;
    TextMeshProUGUI phoneTask, phoneStatus, qAnswerText, qProgress, licHint;
    TextMeshProUGUI fadeTitle, fadeSub;

    RectTransform patientFill;
    Image patientFillImg, fadeImg;

    GameObject patientGroup, alertPanel, faPanel, phonePanel;
    GameObject qPanel, licPanel, endPanel;
    GameObject envelopeButton, phoneButton, phoneBadge;
    GameObject checkLicBtn, barTop, barBottom, titleCard;

    Button endButton;
    Button[] faButtons = new Button[3];
    Image[] faImgs = new Image[3];
    TextMeshProUGUI[] faTexts = new TextMeshProUGUI[3];
    RectTransform[] faIcons = new RectTransform[3];

    Button[] contactBtns = new Button[5];
    TextMeshProUGUI[] contactTexts = new TextMeshProUGUI[5];
    Button[] qButtons = new Button[7];
    Image[] qImgs = new Image[7];

    RectTransform diagram, linksRoot, keepRoot, dotsRoot, torsoRT;
    GameObject bandagePad, blanketBox;

    List<RectTransform> traceDots = new List<RectTransform>();
    List<Vector2> tracePts = new List<Vector2>();

    int traceIdx;
    bool tracing, wasDown, toolChosen;
    Vector2 lastMouse;
    Color traceCol;

    const float miniOrtho = 35f;
    const float miniSize = 300f;
    const float bigSize = 840f;

    Camera miniCam, bigCam;
    RenderTexture miniRT, bigRT;
    RectTransform miniPlayerIcon, miniTargetIcon;
    RectTransform bigPlayerIcon, bigTargetIcon;
    TextMeshProUGUI bigPlayerLabel, bigTargetLabel;
    GameObject bigPanel;
    bool bigOpen;

    // phase: 1 alert, 2 go to patient, 3 first aid done / ambulance, 4 call police, 5 police coming,
    //        6 question driver, 7 check license, 8 call 911 to arrest, 9 arrest
    int phase;
    bool missionStarted, ended, busy, firstAidDone;
    bool stepDone, calling, phoneNeeded;
    int stepIndex, panelsOpen, mistakes, relevantAsked;

    float life = 100f;
    float shownLife = 100f;
    float messageUntil, ambulanceArriveAt, fadeStart;

    CursorLockMode prevLock;
    bool prevVisible;
    Coroutine typeCo;

    List<GameObject> hudObjects = new List<GameObject>();
    Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();
    Sprite circleSprite, triSprite;

    // ------------------------------------------------------------ INPUT (works with both input systems)

    static bool EnterPressed()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null &&
               (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
#else
        return false;
#endif
    }

    static bool MapKeyPressed()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.M);
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    static bool MouseHeld()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return false;
#endif
    }

    static Vector2 MousePos()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Vector2.zero;
#endif
    }

    // ------------------------------------------------------------ START

    void Start()
    {
        EnsureEventSystem();
        canvasT = CreateCanvas();
        circleSprite = MakeCircleSprite();
        triSprite = MakeTriangleSprite();

        InitData();
        BuildUI();
        BuildMaps();

        SetCinematic(true);
    }

    void InitData()
    {
        aidSteps = new AidStep[4];

        aidSteps[0] = new AidStep
        {
            title = "CHECK BREATHING",
            question = "The patient is not moving. Which item helps you check his breathing?",
            options = new[] { "Stethoscope", "Water bottle", "Pillow" },
            hint = "Never give water or move him. Use the stethoscope to listen for breathing!",
            instruction = "Hold LEFT MOUSE and drag over the glowing dots to listen along the chest.",
            result = "He is breathing, but weakly.",
            path = 0, effect = 0,
            col = new Color(0.35f, 0.9f, 1f)
        };

        aidSteps[1] = new AidStep
        {
            title = "STOP THE BLEEDING",
            question = "His leg is bleeding badly! Which item stops the bleeding?",
            options = new[] { "Bandage", "Scissors", "Pillow" },
            hint = "Bleeding must be stopped right away. You need a bandage!",
            instruction = "Hold LEFT MOUSE and trace the dots around the wound to wrap the bandage.",
            result = "The bleeding has slowed down.",
            path = 1, effect = 1,
            col = Color.white
        };

        aidSteps[2] = new AidStep
        {
            title = "PROTECT THE NECK",
            question = "He may have a neck injury. What do you put on his neck?",
            options = new[] { "Neck collar", "Pillow", "Water bottle" },
            hint = "A neck injury is dangerous. Protect it with a neck collar!",
            instruction = "Hold LEFT MOUSE and trace the dots around his neck to fit the collar.",
            result = "His neck is protected.",
            path = 2, effect = 2,
            col = new Color(0.95f, 0.85f, 0.6f)
        };

        aidSteps[3] = new AidStep
        {
            title = "KEEP HIM WARM",
            question = "He is going into shock and getting cold. What do you cover him with?",
            options = new[] { "Blanket", "Scissors", "Water bottle" },
            hint = "A patient in shock must be kept warm. Use the blanket!",
            instruction = "Hold LEFT MOUSE and trace the dots to spread the blanket over him.",
            result = "The patient is warm and stable.",
            path = 3, effect = 3,
            col = new Color(0.8f, 0.85f, 1f)
        };

        qTexts = new[]
        {
            "What is your name?",
            "What happened here?",
            "How fast were you driving?",
            "Where were you going?",
            "Were you on your phone or drinking?",
            "What is your favorite food?",
            "Do you like this car?"
        };

        qAnswers = new[]
        {
            "My name is Bilal Ahmed.",
            "He ran out in front of my car! I could not stop in time!",
            "Not fast... maybe 40. The road was empty.",
            "Um... to the market. I was already late.",
            "No no! I was just... checking a message for a second.",
            "Are you kidding me? What does that have to do with anything?",
            "Why are you asking that? Just do your job!"
        };

        qRelevant = new[] { true, true, true, true, true, false, false };
        qOrder = ShuffledOrder(7);
    }

    int[] ShuffledOrder(int n)
    {
        int[] o = new int[n];
        for (int i = 0; i < n; i++) o[i] = i;
        for (int i = n - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = o[i];
            o[i] = o[j];
            o[j] = tmp;
        }
        return o;
    }

    // called by AccidentAutoCutscene when the accident scene is over
    public void BeginMission()
    {
        if (missionStarted) return;

        missionStarted = true;
        phase = 1;
        life = 100f;
        shownLife = 100f;

        SetCinematic(false);
        patientGroup.SetActive(true);
        phoneButton.SetActive(true);

        StartCoroutine(AlertRoutine());
    }

    IEnumerator AlertRoutine()
    {
        yield return new WaitForSeconds(0.5f);
        Tick(0);
        ShowAlert();
    }

    void SetCinematic(bool on)
    {
        barTop.SetActive(on);
        barBottom.SetActive(on);
        foreach (GameObject g in hudObjects)
            if (g != null) g.SetActive(!on);
    }

    // ------------------------------------------------------------ UPDATE

    void Update()
    {
        PulseEnvelope();
        PulsePhone();
        UpdateFade();

        if (faPanel != null && faPanel.activeSelf)
            torsoRT.localScale = new Vector3(1f, 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 2.4f), 1f);

        if (tracing && !ended) UpdateTrace();
        if (!ended && MapKeyPressed()) ToggleBigMap();
        UpdateMaps();

        if (messageText != null && messageText.text != "" && Time.time > messageUntil)
            messageText.text = "";

        if (ended || !missionStarted) return;

        if (!firstAidDone)
        {
            life -= Time.deltaTime * 100f / patientLifeSeconds * (busy ? 0.5f : 1f);

            if (life <= 0f)
            {
                life = 0f;
                UpdateBars();
                Fail("The patient did not survive. Saving the injured person comes first!");
                return;
            }
        }

        if (!busy && panelsOpen == 0)
        {
            HandlePhase();
        }
        else
        {
            promptText.text = "";
            if (busy) objectiveText.text = "";
        }

        UpdateBars();
    }

    void UpdateFade()
    {
        if (titleCard == null || !titleCard.activeSelf) return;

        float t = Time.time - fadeStart;
        float a = t < 1.6f ? 1f : 1f - (t - 1.6f) / 1.2f;

        if (a <= 0f)
        {
            titleCard.SetActive(false);
            return;
        }

        fadeImg.color = new Color(0f, 0f, 0f, a);
        Color c1 = RedBright; c1.a = a; fadeTitle.color = c1;
        Color c2 = Gold; c2.a = a; fadeSub.color = c2;
    }

    void HandlePhase()
    {
        if (player == null || injured == null) return;

        string objective = "";
        string prompt = "";

        float dPatient = Flat(player.position, injured.position);
        bool nearPatient = dPatient <= reachDistance;
        float dDriver = driver != null ? Flat(player.position, driver.position) : 999f;

        switch (phase)
        {
            case 1:
                objective = "Open the ALERT (top-right) and call the right department!";
                if (nearPatient) prompt = "Call the ambulance first! Click the ALERT envelope.";
                break;

            case 2:
                objective = "Run to the injured person  (" + Mathf.RoundToInt(dPatient) + " m)";
                if (nearPatient) StartCoroutine(FirstAidRoutine());
                break;

            case 3:
                objective = "The ambulance is taking the patient to hospital...";
                break;

            case 6:
                objective = "Go to the driver and question him  (" + Mathf.RoundToInt(dDriver) + " m)";
                if (dDriver <= 3.2f)
                {
                    prompt = "Press ENTER to question the driver";
                    if (EnterPressed()) ShowQuestions();
                }
                break;

            case 7:
                objective = "Go back to the driver and check his license  (" + Mathf.RoundToInt(dDriver) + " m)";
                if (dDriver <= 3.2f)
                {
                    prompt = "Press ENTER to check the license";
                    if (EnterPressed()) ShowLicense();
                }
                break;

            case 8:
                objective = "The license is FAKE! Open your PHONE and call 911 to arrest him";
                break;

            case 9:
                objective = "The police are arresting the driver...";
                break;
        }

        objectiveText.text = objective;
        promptText.text = prompt;
    }

    // ------------------------------------------------------------ ALERT / AMBULANCE

    bool AmbulanceCalled()
    {
        return phase >= 2;
    }

    void ShowAlert()
    {
        if (ended || alertPanel.activeSelf || AmbulanceCalled()) return;

        float d = (player != null && injured != null) ? Flat(player.position, injured.position) : 0f;
        alertDist.text = "DISTANCE: " + Mathf.RoundToInt(d) + " m     |     Press M for the map";

        Open(alertPanel);
        envelopeButton.SetActive(false);
        OpenCursor();
    }

    void CloseAlert()
    {
        if (!alertPanel.activeSelf) return;

        alertPanel.SetActive(false);
        if (!AmbulanceCalled() && !ended) envelopeButton.SetActive(true);

        CloseCursor();
        ClearSelection();
    }

    void OnDepartment(string dept)
    {
        if (ended || AmbulanceCalled()) return;

        if (dept == "Ambulance")
        {
            phase = 2;
            ambulanceArriveAt = Time.time + 4f;

            Tick(1);
            scene.CallAmbulance();
            Say("Ambulance is on the way! Run to the injured person!");

            CloseAlert();
            envelopeButton.SetActive(false);
        }
        else if (dept == "Police")
        {
            Wrong("Police cannot treat the injured. Save the patient FIRST!");
        }
        else
        {
            Wrong(dept + " is not needed here. A person is hurt and needs medical help.");
        }
    }

    void Wrong(string text)
    {
        mistakes++;
        string full = text;

        if (!firstAidDone)
        {
            life = Mathf.Max(5f, life - wrongPenaltyPercent);
            full += "  (-" + wrongPenaltyPercent + "% patient condition)";
        }

        if (alertWarn != null) alertWarn.text = full;
        Say(full);
    }

    float Flat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    public void Say(string text)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageUntil = Time.time + 6f;
    }
    public bool IsLevel2ChecklistComplete()
{
    if (checklistItems == null || checklistItems.Count != 7)
        return false;

    foreach (CheckItem item in checklistItems)
    {
        if (!item.done)
            return false;
    }

    return true;
}
}