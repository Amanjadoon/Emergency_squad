using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Level2Manager : MonoBehaviour
{
    public Transform player;
    [HideInInspector] public Transform injured;
    [HideInInspector] public Transform driver;
    [HideInInspector] public AccidentAutoCutscene scene;

    [Header("Settings")]
    public float patientLifeSeconds = 120f;
    public float wrongPenaltyPercent = 15f;
    public float reachDistance = 3.2f;
    public int menuSceneIndex = 0;

    class AidStep
    {
        public string title, question, hint, doing, result;
        public string[] options;
        public int correct;
    }

    Font font;
    Sprite triSprite, circleSprite;
    Transform canvasT;
    readonly string[] labels =
    {
        "Read the emergency alert",
        "Call the Ambulance",
        "Give first aid (choose the right steps)",
        "Call the Police (phone 911)",
        "Question the driver (5 questions)",
        "Check the driver's license",
        "Call 911 to arrest the driver",
        "Driver arrested"
    };
    Text[] checklistTexts = new Text[8];
    Image[] boxes = new Image[8];
    bool[] done = new bool[8];

    // data
    AidStep[] aidSteps;
    string[] qTexts, qAnswers;
    bool[] qRelevant;
    int[] qOrder;
    bool[] qAsked = new bool[7];
    readonly string[] contactNames = { "Mom (Home)", "Taxi Service", "Pizza Palace", "911 - Emergency Police", "Dr. Ahmed (Clinic)" };
    int[] contactOrder = { 0, 1, 2, 3, 4 };
    int[] faOrder = { 0, 1, 2 };

    // UI references
    Text patientText, objectiveText, messageText, promptText, alertWarn, alertDist, endTitle, endBody;
    Text aidText, faStep, faTitle, faQuestion, faHint, phoneTask, phoneStatus, qAnswerText, qProgress, licHint;
    RectTransform patientFill, actionFill, envelopeRoot, phoneRoot;
    Image patientFillImg;
    GameObject patientGroup, aidGroup, alertPanel, faPanel, phonePanel, qPanel, licPanel, endPanel;
    GameObject envelopeButton, phoneButton, phoneBadge, checkLicBtn, barTop, barBottom;
    Button endButton;
    Button[] faButtons = new Button[3];
    Image[] faImgs = new Image[3];
    Text[] faTexts = new Text[3];
    Button[] contactBtns = new Button[5];
    Text[] contactTexts = new Text[5];
    Button[] qButtons = new Button[7];
    Image[] qImgs = new Image[7];
    Text[] qTextsUI = new Text[7];
    Image fadeImg;
    Text fadeTitle, fadeSub;
    float fadeStart;
    List<GameObject> hudObjects = new List<GameObject>();

    // maps
    const float miniOrtho = 35f;
    const float miniSize = 310f;
    const float bigSize = 840f;
    Camera miniCam, bigCam;
    RenderTexture miniRT, bigRT;
    RectTransform miniPlayerIcon, miniTargetIcon, bigPlayerIcon, bigTargetIcon;
    Text bigPlayerLabel, bigTargetLabel;
    GameObject bigPanel;
    bool bigOpen;

    // state
    int phase;   // 1 alert, 2 first aid, 3 ambulance leaves, 4 call police, 5 police arriving, 6 questions, 7 license, 8 call arrest, 9 arrest
    bool missionStarted, ended, busy, firstAidDone, stepDone, calling, phoneNeeded;
    int stepIndex, panelsOpen, mistakes, relevantAsked;
    float life = 100f, messageUntil, ambulanceArriveAt;
    CursorLockMode prevLock;
    bool prevVisible;

    readonly Color blue = new Color(0.12f, 0.25f, 0.55f);
    readonly Color redText = new Color(1f, 0.35f, 0.35f);
    readonly Color gold = new Color(1f, 0.85f, 0.3f);

    // ------------------------------------------------------------ START

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        triSprite = MakeTriangleSprite();
        circleSprite = MakeCircleSprite();

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        InitData();
        BuildUI();
        BuildMaps();
        SetCinematic(true);
    }

    void InitData()
    {
        aidSteps = new AidStep[3];
        aidSteps[0] = new AidStep
        {
            title = "CHECK THE PATIENT",
            question = "The patient is not moving. What do you do first?",
            options = new[] { "Check if he is breathing and responding", "Lift him up and carry him to the sidewalk", "Give him water to drink" },
            correct = 0,
            hint = "Never move or feed an injured person. Check breathing first!",
            doing = "Checking breathing and pulse...",
            result = "He is breathing, but weak. Good job!"
        };
        aidSteps[1] = new AidStep
        {
            title = "STOP THE BLEEDING",
            question = "His leg is bleeding badly. What now?",
            options = new[] { "Press a clean bandage firmly on the wound", "Take off his shoe and shake his leg", "Leave it, the ambulance will handle it" },
            correct = 0,
            hint = "Bleeding must be stopped right away. Press a clean bandage on it!",
            doing = "Pressing the bandage on the wound...",
            result = "The bleeding has slowed down."
        };
        aidSteps[2] = new AidStep
        {
            title = "KEEP HIM SAFE",
            question = "He may have a neck or back injury. What is the safest thing to do?",
            options = new[] { "Keep him still and cover him with a blanket", "Sit him up so he can breathe easier", "Help him stand up and walk" },
            correct = 0,
            hint = "Moving a patient with a possible neck or back injury can paralyse him. Keep him still!",
            doing = "Keeping the patient warm and still...",
            result = "The patient is stable and warm."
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

    public void BeginMission()
    {
        if (missionStarted) return;
        missionStarted = true;
        phase = 1;
        life = 100f;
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
        foreach (GameObject g in hudObjects) g.SetActive(!on);
    }

    // ------------------------------------------------------------ UPDATE

    void Update()
    {
        PulseEnvelope();
        PulsePhone();
        UpdateFade();
        if (!ended && Input.GetKeyDown(KeyCode.M)) ToggleBigMap();
        UpdateMaps();
        if (messageText != null && messageText.text != "" && Time.time > messageUntil) messageText.text = "";
        if (ended || !missionStarted) return;

        if (!firstAidDone)
        {
            life -= Time.deltaTime * 100f / patientLifeSeconds;
            if (life <= 0f)
            {
                life = 0f;
                UpdateBars();
                Fail("The patient did not survive. Saving the injured person comes first!");
                return;
            }
        }
        if (!busy && panelsOpen == 0) HandlePhase();
        UpdateBars();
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
                if (nearPatient)
                {
                    prompt = "Press ENTER to give first aid";
                    if (Input.GetKeyDown(KeyCode.Return)) StartCoroutine(FirstAidRoutine());
                }
                break;
            case 3:
                objective = "The ambulance is taking the patient to hospital...";
                break;
            case 4:
                objective = "Open your PHONE (top-right) and call 911 for the police";
                break;
            case 5:
                objective = "The police are arriving...";
                break;
            case 6:
                objective = "Go to the driver and question him  (" + Mathf.RoundToInt(dDriver) + " m)";
                if (dDriver <= 3.2f)
                {
                    prompt = "Press ENTER to question the driver";
                    if (Input.GetKeyDown(KeyCode.Return)) ShowQuestions();
                }
                break;
            case 7:
                objective = "Go back to the driver and check his license  (" + Mathf.RoundToInt(dDriver) + " m)";
                if (dDriver <= 3.2f)
                {
                    prompt = "Press ENTER to check the license";
                    if (Input.GetKeyDown(KeyCode.Return)) ShowLicense();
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

    void ShowAlert()
    {
        if (alertPanel.activeSelf || ambulanceCalled()) return;
        float d = (player != null && injured != null) ? Flat(player.position, injured.position) : 0f;
        alertDist.text = "DISTANCE: " + Mathf.RoundToInt(d) + " m     |     Press M for the map";
        alertPanel.SetActive(true);
        envelopeButton.SetActive(false);
        OpenCursor();
    }

    bool ambulanceCalled()
    {
        return phase >= 2;
    }

    void CloseAlert()
    {
        if (!alertPanel.activeSelf) return;
        alertPanel.SetActive(false);
        if (!ambulanceCalled()) envelopeButton.SetActive(true);
        CloseCursor();
        ClearSelection();
    }

    void OnDepartment(string dept)
    {
        if (ended || ambulanceCalled()) return;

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
            Wrong("Police cannot treat the injured. Save the patient FIRST, police work comes after!");
        else
            Wrong(dept + " is not needed here. A person is hurt and needs medical help.");
    }

    void Wrong(string text)
    {
        mistakes++;
        life = Mathf.Max(5f, life - wrongPenaltyPercent);
        string full = text + "  (-" + wrongPenaltyPercent + "% patient condition)";
        alertWarn.text = full;
        Say(full);
    }

    // ------------------------------------------------------------ FIRST AID

    IEnumerator FirstAidRoutine()
    {
        busy = true;
        promptText.text = "";
        FreezePlayer(true);

        Vector3 start = player.position;
        Vector3 kneel = scene.KneelPoint();
        kneel.y = start.y;
        Vector3 look = scene.PatientCenter() - kneel;
        look.y = 0f;
        float yaw = Quaternion.LookRotation(look).eulerAngles.y;
        Quaternion r0 = player.rotation;
        Quaternion r1 = Quaternion.Euler(28f, yaw, 0f);
        Vector3 down = Vector3.down * 0.25f;

        // walk to the patient and kneel
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.9f;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            player.position = Vector3.Lerp(start, kneel, e) + down * e;
            player.rotation = Quaternion.Slerp(r0, r1, e);
            yield return null;
        }
        Vector3 kneelBase = kneel + down;
        scene.ShowFirstAidKit();

        for (int s = 0; s < aidSteps.Length; s++)
        {
            if (ended) { busy = false; yield break; }
            stepIndex = s;
            stepDone = false;
            ShowAidPanel(s);
            while (!stepDone && !ended) yield return null;
            HideAidPanel();
            if (ended) { busy = false; yield break; }

            // the player performs the action
            aidGroup.SetActive(true);
            aidText.text = aidSteps[s].doing;
            float d = 2.6f;
            float tt = 0f;
            while (tt < d && !ended)
            {
                tt += Time.deltaTime;
                actionFill.anchorMax = new Vector2(Mathf.Clamp01(tt / d), 1f);
                float bob = Mathf.Sin(Time.time * 7f) * 5f;
                player.rotation = Quaternion.Euler(28f + bob, yaw, 0f);
                yield return null;
            }
            aidGroup.SetActive(false);
            if (s == 1) scene.ShowBandage();
            if (s == 2) scene.ShowBlanket();
            Say(aidSteps[s].result);
        }

        // stand up
        Quaternion rk = player.rotation;
        Quaternion rs = Quaternion.Euler(0f, yaw, 0f);
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.6f;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            player.rotation = Quaternion.Slerp(rk, rs, e);
            player.position = Vector3.Lerp(kneelBase, kneelBase - down, e);
            yield return null;
        }
        FreezePlayer(false);
        busy = false;

        firstAidDone = true;
        Tick(2);
        phase = 3;
        StartCoroutine(AfterFirstAid());
    }

    IEnumerator AfterFirstAid()
    {
        Say("Patient stabilised! The ambulance will take him to hospital.");
        while (Time.time < ambulanceArriveAt + 0.5f) yield return null;
        Say("Paramedics are loading the patient...");
        yield return new WaitForSeconds(2f);
        scene.TakePatient();
        Say("The patient is safe! Now call the police: tap the PHONE icon at the top.");
        phase = 4;
        phoneNeeded = true;
    }

    void ShowAidPanel(int s)
    {
        AidStep st = aidSteps[s];
        faStep.text = "STEP " + (s + 1) + " OF " + aidSteps.Length;
        faTitle.text = st.title;
        faQuestion.text = st.question;
        faHint.text = "";
        faOrder = ShuffledOrder(3);
        for (int b = 0; b < 3; b++)
        {
            faTexts[b].text = st.options[faOrder[b]];
            faButtons[b].interactable = true;
            faImgs[b].color = blue;
        }
        faPanel.SetActive(true);
        OpenCursor();
    }

    void HideAidPanel()
    {
        faPanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void OnAidChoice(int b)
    {
        AidStep st = aidSteps[stepIndex];
        if (faOrder[b] == st.correct)
        {
            faHint.text = "";
            stepDone = true;
        }
        else
        {
            mistakes++;
            life = Mathf.Max(5f, life - wrongPenaltyPercent);
            faHint.text = "WRONG! " + st.hint + "  (-" + wrongPenaltyPercent + "% patient condition)";
            faButtons[b].interactable = false;
            faImgs[b].color = new Color(0.25f, 0.25f, 0.3f);
        }
    }

    // ------------------------------------------------------------ PHONE

    void OpenPhone()
    {
        if (phonePanel.activeSelf || ended || !missionStarted) return;
        contactOrder = ShuffledOrder(5);
        for (int i = 0; i < 5; i++)
        {
            contactTexts[i].text = contactNames[contactOrder[i]];
            contactBtns[i].interactable = true;
        }
        if (phase == 4) phoneTask.text = "Task: report the accident to the police";
        else if (phase == 8) phoneTask.text = "Task: report the fake license and ask for an arrest";
        else phoneTask.text = "No emergency call is needed right now.";
        phoneStatus.text = "";
        phonePanel.SetActive(true);
        OpenCursor();
    }

    void ClosePhone()
    {
        if (calling || !phonePanel.activeSelf) return;
        phonePanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void OnContact(int i)
    {
        if (calling) return;
        string n = contactNames[contactOrder[i]];
        if (n != "911 - Emergency Police")
        {
            mistakes++;
            phoneStatus.text = n + ": nobody answers. This is NOT an emergency number!";
            return;
        }
        if (phase != 4 && phase != 8)
        {
            phoneStatus.text = "911: There is nothing to report right now. Follow your checklist.";
            return;
        }
        StartCoroutine(CallRoutine());
    }

    IEnumerator CallRoutine()
    {
        calling = true;
        bool arrest = phase == 8;
        float t = 0f;
        while (t < 2.4f)
        {
            t += Time.deltaTime;
            int dots = Mathf.FloorToInt(t * 3f) % 4;
            phoneStatus.text = "Calling 911" + new string('.', dots);
            yield return null;
        }
        phoneStatus.text = arrest ? "911: Units dispatched! Stay near the driver." : "911: Police are on the way!";
        yield return new WaitForSeconds(1.4f);
        calling = false;
        ClosePhone();
        phoneNeeded = false;

        if (!arrest)
        {
            Tick(3);
            phase = 5;
            StartCoroutine(PoliceFlow());
        }
        else
        {
            Tick(6);
            phase = 9;
            StartCoroutine(ArrestFlow());
        }
    }

    IEnumerator PoliceFlow()
    {
        scene.CallPolice();
        Say("Police are on the way!");
        yield return new WaitForSeconds(5.5f);
        Say("Police arrived and secured the road. Now question the driver.");
        phase = 6;
    }

    IEnumerator ArrestFlow()
    {
        Say("A police unit is arriving to arrest the driver...");
        yield return StartCoroutine(scene.ArrestSequence());
        Tick(7);
        Say("The driver has been arrested!");
        yield return new WaitForSeconds(1.8f);
        Win();
    }

    // ------------------------------------------------------------ QUESTIONING THE DRIVER

    void ShowQuestions()
    {
        if (qPanel.activeSelf) return;
        if (relevantAsked == 0) qAnswerText.text = "\"What do you want? I did not do anything wrong!\"";
        UpdateQuestionUI();
        qPanel.SetActive(true);
        OpenCursor();
    }

    void CloseQuestions()
    {
        if (!qPanel.activeSelf) return;
        qPanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void UpdateQuestionUI()
    {
        qProgress.text = "Good questions asked: " + Mathf.Min(relevantAsked, 5) + " / 5";
        checkLicBtn.SetActive(relevantAsked >= 5);
    }

    void OnQuestion(int b)
    {
        int idx = qOrder[b];
        qAnswerText.text = "\"" + qAnswers[idx] + "\"";
        if (!qAsked[idx])
        {
            qAsked[idx] = true;
            if (qRelevant[idx])
            {
                relevantAsked++;
                qImgs[b].color = new Color(0.1f, 0.4f, 0.2f);
            }
            else
            {
                mistakes++;
                qImgs[b].color = new Color(0.45f, 0.1f, 0.1f);
                Say("Stay professional! Ask questions about the accident.");
            }
        }
        UpdateQuestionUI();
    }

    void OnCheckLicense()
    {
        CloseQuestions();
        phase = 7;
        Tick(4);
        ShowLicense();
    }

    void ShowLicense()
    {
        if (licPanel.activeSelf) return;
        licHint.text = "";
        licPanel.SetActive(true);
        OpenCursor();
    }

    void CloseLicense()
    {
        if (!licPanel.activeSelf) return;
        licPanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void OnLicenseChoice(bool saysMatches)
    {
        if (saysMatches)
        {
            mistakes++;
            licHint.text = "Look again! Compare the hair, the beard and the glasses. Does the name match too?";
            return;
        }
        Tick(5);
        phase = 8;
        phoneNeeded = true;
        CloseLicense();
        Say("FAKE LICENSE! Open your PHONE and call 911 to report him.");
    }

    // ------------------------------------------------------------ END

    void Win()
    {
        ended = true;
        PlayerPrefs.SetInt("UnlockedLevel", Mathf.Max(PlayerPrefs.GetInt("UnlockedLevel", 1), 3));
        PlayerPrefs.Save();
        int stars = mistakes <= 1 ? 3 : (mistakes <= 3 ? 2 : 1);
        ShowEnd("MISSION COMPLETE",
                "Patient saved and the driver arrested!\nMistakes: " + mistakes + "     Rating: " + stars + " / 3 stars\nLevel 3 is now unlocked!",
                "Main Menu", () => SceneManager.LoadScene(menuSceneIndex));
    }

    void Fail(string reason)
    {
        ended = true;
        ShowEnd("MISSION FAILED", reason, "Retry",
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
    }

    void ShowEnd(string title, string body, string buttonLabel, UnityAction action)
    {
        alertPanel.SetActive(false);
        faPanel.SetActive(false);
        phonePanel.SetActive(false);
        qPanel.SetActive(false);
        licPanel.SetActive(false);
        envelopeButton.SetActive(false);
        phoneButton.SetActive(false);
        aidGroup.SetActive(false);
        bigOpen = false;
        bigPanel.SetActive(false);
        bigCam.enabled = false;
        promptText.text = "";
        objectiveText.text = "";
        endTitle.text = title;
        endBody.text = body;
        endButton.GetComponentInChildren<Text>().text = buttonLabel;
        endButton.onClick.RemoveAllListeners();
        endButton.onClick.AddListener(action);
        endPanel.SetActive(true);
        SetMoveEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ------------------------------------------------------------ SMALL HELPERS

    void Tick(int i)
    {
        done[i] = true;
        RefreshChecklist();
    }

    public void Say(string text)
    {
        messageText.text = text;
        messageUntil = Time.time + 6f;
    }

    float Flat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    void SetMoveEnabled(bool on)
    {
        if (player == null) return;
        MonoBehaviour mv = player.GetComponent("CharacterMovement") as MonoBehaviour;
        if (mv != null) mv.enabled = on;
    }

    void FreezePlayer(bool freeze)
    {
        if (player == null) return;
        SetMoveEnabled(!freeze);
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = !freeze;
    }

    void OpenCursor()
    {
        if (panelsOpen == 0)
        {
            prevLock = Cursor.lockState;
            prevVisible = Cursor.visible;
            SetMoveEnabled(false);
        }
        panelsOpen++;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseCursor()
    {
        panelsOpen = Mathf.Max(0, panelsOpen - 1);
        if (panelsOpen == 0)
        {
            Cursor.lockState = prevLock;
            Cursor.visible = prevVisible;
            if (!busy && !ended) SetMoveEnabled(true);
        }
    }

    void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void PulseEnvelope()
    {
        if (envelopeButton != null && envelopeButton.activeSelf)
        {
            float s = 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 6f);
            envelopeRoot.localScale = new Vector3(s, s, 1f);
        }
    }

    void PulsePhone()
    {
        if (phoneRoot == null) return;
        float s = phoneNeeded ? 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 7f) : 1f;
        phoneRoot.localScale = new Vector3(s, s, 1f);
        phoneBadge.SetActive(phoneNeeded);
    }

    void UpdateFade()
    {
        if (fadeImg == null || !fadeImg.gameObject.activeSelf) return;
        float t = Time.time - fadeStart;
        float a = t < 1.6f ? 1f : 1f - (t - 1.6f) / 1.2f;
        if (a <= 0f)
        {
            fadeImg.gameObject.SetActive(false);
            return;
        }
        fadeImg.color = new Color(0, 0, 0, a);
        fadeTitle.color = new Color(1f, 0.35f, 0.35f, a);
        fadeSub.color = new Color(1f, 0.85f, 0.3f, a);
    }

    void RefreshChecklist()
    {
        for (int i = 0; i < 8; i++)
        {
            checklistTexts[i].text = labels[i];
            checklistTexts[i].color = done[i] ? new Color(0.45f, 1f, 0.5f) : Color.white;
            boxes[i].color = done[i] ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.35f, 0.08f, 0.1f);
        }
    }

    void UpdateBars()
    {
        patientFill.anchorMax = new Vector2(Mathf.Clamp01(life / 100f), 1f);
        patientFillImg.color = life > 50f ? new Color(0.2f, 0.85f, 0.3f) : (life > 25f ? new Color(1f, 0.6f, 0.1f) : new Color(1f, 0.2f, 0.2f));
        patientText.text = "PATIENT CONDITION  " + Mathf.CeilToInt(life) + "%" + (firstAidDone ? "  (STABLE)" : "");
    }

    // ------------------------------------------------------------ MAPS

    void ToggleBigMap()
    {
        bigOpen = !bigOpen;
        bigPanel.SetActive(bigOpen);
        bigCam.enabled = bigOpen;
    }

    Transform CurrentTarget()
    {
        if (!missionStarted || player == null) return null;
        if (phase <= 3) return injured;
        return driver;
    }

    Vector2 MapPos(Vector3 world, Vector3 center, float ortho, float size)
    {
        Vector2 off = new Vector2(world.x - center.x, world.z - center.z) * (size / (ortho * 2f));
        float limit = size * 0.5f - 14f;
        float m = Mathf.Max(Mathf.Abs(off.x), Mathf.Abs(off.y));
        if (m > limit) off *= limit / m;
        return off;
    }

    void UpdateMaps()
    {
        if (player == null || miniCam == null) return;
        Vector3 pp = player.position;
        float yawRot = 180f - player.eulerAngles.y;

        miniCam.transform.position = new Vector3(pp.x, pp.y + 100f, pp.z);
        miniPlayerIcon.localRotation = Quaternion.Euler(0, 0, yawRot);

        Transform tgt = CurrentTarget();
        bool has = tgt != null && tgt.gameObject.activeInHierarchy;
        miniTargetIcon.gameObject.SetActive(has);
        if (has) miniTargetIcon.anchoredPosition = MapPos(tgt.position, pp, miniOrtho, miniSize);

        if (!bigOpen) return;

        Vector3 center = pp;
        float ortho = 60f;
        if (has)
        {
            center = (pp + tgt.position) * 0.5f;
            ortho = Mathf.Max(45f, Flat(pp, tgt.position) * 0.75f + 25f);
        }
        bigCam.orthographicSize = ortho;
        bigCam.transform.position = new Vector3(center.x, center.y + 100f, center.z);

        Vector2 pPos = MapPos(pp, center, ortho, bigSize);
        bigPlayerIcon.anchoredPosition = pPos;
        bigPlayerIcon.localRotation = Quaternion.Euler(0, 0, yawRot);
        bigPlayerLabel.rectTransform.anchoredPosition = pPos + new Vector2(0, 38);

        bigTargetIcon.gameObject.SetActive(has);
        bigTargetLabel.gameObject.SetActive(has);
        if (has)
        {
            Vector2 tPos = MapPos(tgt.position, center, ortho, bigSize);
            bigTargetIcon.anchoredPosition = tPos;
            bigTargetLabel.rectTransform.anchoredPosition = tPos + new Vector2(0, 36);
        }
    }

    RectTransform MakeIcon(Transform parent, string name, Sprite sprite, Color color, Vector2 size)
    {
        RectTransform rt = MakeRect(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite;
        im.color = color;
        im.raycastTarget = false;
        return rt;
    }

    void BuildMaps()
    {
        Vector2 BL = new Vector2(0, 0);
        Vector2 C = new Vector2(0.5f, 0.5f);
        Color targetRed = new Color(1f, 0.15f, 0.15f);

        GameObject mc = new GameObject("MinimapCamera");
        miniCam = mc.AddComponent<Camera>();
        miniCam.orthographic = true;
        miniCam.orthographicSize = miniOrtho;
        miniCam.clearFlags = CameraClearFlags.SolidColor;
        miniCam.backgroundColor = new Color(0.1f, 0.12f, 0.15f);
        miniCam.farClipPlane = 300f;
        miniCam.depth = -10f;
        mc.transform.rotation = Quaternion.Euler(90, 0, 0);
        miniRT = new RenderTexture(256, 256, 16);
        miniCam.targetTexture = miniRT;

        GameObject bc = new GameObject("BigMapCamera");
        bigCam = bc.AddComponent<Camera>();
        bigCam.orthographic = true;
        bigCam.orthographicSize = 60f;
        bigCam.clearFlags = CameraClearFlags.SolidColor;
        bigCam.backgroundColor = new Color(0.1f, 0.12f, 0.15f);
        bigCam.farClipPlane = 300f;
        bigCam.depth = -11f;
        bc.transform.rotation = Quaternion.Euler(90, 0, 0);
        bigRT = new RenderTexture(1024, 1024, 16);
        bigCam.targetTexture = bigRT;
        bigCam.enabled = false;

        RectTransform mf = MakeFramedPanel(canvasT, "MiniMap", BL, new Vector2(20, 20), new Vector2(320, 320), 5f);
        hudObjects.Add(mf.parent.gameObject);
        RectTransform mr = MakeRect("MapImage", mf, C, Vector2.zero, new Vector2(miniSize, miniSize));
        RawImage raw = mr.gameObject.AddComponent<RawImage>();
        raw.texture = miniRT;
        raw.raycastTarget = false;
        miniTargetIcon = MakeIcon(mr, "Target", circleSprite, targetRed, new Vector2(22, 22));
        miniPlayerIcon = MakeIcon(mr, "You", triSprite, Color.white, new Vector2(20, 26));
        miniTargetIcon.gameObject.SetActive(false);
        Text hint = MakeText(canvasT, "MapHint", "M = BIG MAP", 22, TextAnchor.MiddleLeft, gold, BL, new Vector2(24, 348), new Vector2(300, 30));
        hudObjects.Add(hint.gameObject);

        RectTransform bf = MakeFramedPanel(canvasT, "BigMap", C, Vector2.zero, new Vector2(940, 940), 6f);
        bigPanel = bf.parent.gameObject;
        MakeText(bf, "BT", "CITY MAP", 40, TextAnchor.MiddleCenter, redText, C, new Vector2(0, 435), new Vector2(600, 50));
        RectTransform br = MakeRect("BigImage", bf, C, new Vector2(0, -5), new Vector2(bigSize, bigSize));
        RawImage braw = br.gameObject.AddComponent<RawImage>();
        braw.texture = bigRT;
        braw.raycastTarget = false;
        bigTargetIcon = MakeIcon(br, "Target", circleSprite, targetRed, new Vector2(34, 34));
        bigPlayerIcon = MakeIcon(br, "You", triSprite, Color.white, new Vector2(32, 40));
        bigPlayerLabel = MakeText(br, "YouLabel", "YOU", 24, TextAnchor.MiddleCenter, Color.white, C, Vector2.zero, new Vector2(120, 30));
        bigTargetLabel = MakeText(br, "TargetLabel", "TARGET", 24, TextAnchor.MiddleCenter, redText, C, Vector2.zero, new Vector2(160, 30));
        MakeText(bf, "Hint", "Press M to close", 24, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, -445), new Vector2(600, 30));
        bigPanel.SetActive(false);
    }

    // ------------------------------------------------------------ UI BUILDING

    void BuildUI()
    {
        GameObject cgo = new GameObject("Level2Canvas");
        Canvas canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler cs = cgo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        canvasT = cgo.transform;

        Vector2 TL = new Vector2(0, 1);
        Vector2 TC = new Vector2(0.5f, 1);
        Vector2 TR = new Vector2(1, 1);
        Vector2 BC = new Vector2(0.5f, 0);
        Vector2 C = new Vector2(0.5f, 0.5f);
        Color orange = new Color(1f, 0.6f, 0.2f);

        // ---- checklist (top-left)
        RectTransform hud = MakeFramedPanel(canvasT, "Checklist", TL, new Vector2(20, -20), new Vector2(580, 470), 3f);
        hudObjects.Add(hud.parent.gameObject);
        MakeText(hud, "Lv", "LEVEL 2", 22, TextAnchor.MiddleLeft, gold, TL, new Vector2(18, -10), new Vector2(200, 28));
        MakeText(hud, "Title", "ROAD ACCIDENT", 32, TextAnchor.MiddleLeft, redText, TL, new Vector2(18, -36), new Vector2(500, 44));
        RectTransform line = MakeRect("Line", hud, TL, new Vector2(18, -86), new Vector2(540, 3));
        line.gameObject.AddComponent<Image>().color = new Color(0.85f, 0.1f, 0.1f);
        for (int i = 0; i < 8; i++)
        {
            float y = -100f - i * 44f;
            RectTransform box = MakeRect("Box" + i, hud, TL, new Vector2(18, y - 8), new Vector2(24, 24));
            boxes[i] = box.gameObject.AddComponent<Image>();
            checklistTexts[i] = MakeText(hud, "Item" + i, "", 25, TextAnchor.MiddleLeft, Color.white, TL, new Vector2(54, y), new Vector2(510, 40));
        }
        RefreshChecklist();

        // ---- patient condition + objective (top-center)
        RectTransform pg = MakeRect("PatientGroup", canvasT, TC, new Vector2(0, -20), new Vector2(720, 160));
        patientGroup = pg.gameObject;
        patientText = MakeText(pg, "PText", "PATIENT CONDITION  100%", 28, TextAnchor.MiddleCenter, Color.white, TC, new Vector2(0, 0), new Vector2(600, 40));
        MakeBar(pg, "PBar", TC, new Vector2(0, -45), new Vector2(560, 30), new Color(0.2f, 0.85f, 0.3f), out patientFill);
        patientFillImg = patientFill.GetComponent<Image>();
        objectiveText = MakeText(pg, "Objective", "", 28, TextAnchor.UpperCenter, gold, TC, new Vector2(0, -88), new Vector2(720, 80));
        patientGroup.SetActive(false);

        // ---- action bar while the player performs first aid (bottom-center)
        RectTransform ag = MakeRect("AidGroup", canvasT, BC, new Vector2(0, 250), new Vector2(640, 40));
        aidGroup = ag.gameObject;
        MakeBar(ag, "ABar", C, Vector2.zero, new Vector2(640, 40), new Color(0.2f, 0.8f, 1f), out actionFill);
        aidText = MakeText(ag, "AText", "", 24, TextAnchor.MiddleCenter, Color.white, C, Vector2.zero, new Vector2(640, 40));
        aidGroup.SetActive(false);

        // ---- messages (bottom)
        messageText = MakeText(canvasT, "Message", "", 32, TextAnchor.MiddleCenter, gold, BC, new Vector2(0, 60), new Vector2(1200, 90));
        promptText = MakeText(canvasT, "Prompt", "", 36, TextAnchor.MiddleCenter, Color.white, BC, new Vector2(0, 170), new Vector2(1000, 60));

        // ---- envelope button + phone button (top-right)
        envelopeRoot = BuildEnvelope(canvasT, "EnvelopeButton", TR, new Vector2(-30, -30), 170f, false);
        Button eb = envelopeRoot.gameObject.AddComponent<Button>();
        eb.targetGraphic = envelopeRoot.GetComponent<Image>();
        eb.onClick.AddListener(ShowAlert);
        RectTransform badge = MakeRect("Badge", envelopeRoot, C, new Vector2(-70, 50), new Vector2(46, 46));
        Image bi = badge.gameObject.AddComponent<Image>();
        bi.sprite = circleSprite;
        bi.color = new Color(0.9f, 0.1f, 0.1f);
        MakeText(badge, "BT", "!", 30, TextAnchor.MiddleCenter, Color.white, C, Vector2.zero, new Vector2(46, 46));
        envelopeButton = envelopeRoot.gameObject;
        envelopeButton.SetActive(false);

        phoneRoot = MakeRect("PhoneButton", canvasT, TR, new Vector2(-240, -25), new Vector2(70, 110));
        Image pbody = phoneRoot.gameObject.AddComponent<Image>();
        pbody.color = new Color(0.12f, 0.12f, 0.15f);
        RectTransform scr = MakeRect("Screen", phoneRoot, C, new Vector2(0, 4), new Vector2(58, 84));
        Image si = scr.gameObject.AddComponent<Image>();
        si.color = new Color(0.15f, 0.5f, 0.95f);
        si.raycastTarget = false;
        MakeText(scr, "T", "911", 24, TextAnchor.MiddleCenter, Color.white, C, Vector2.zero, new Vector2(58, 40));
        RectTransform spk = MakeRect("Speaker", phoneRoot, C, new Vector2(0, 50), new Vector2(22, 4));
        spk.gameObject.AddComponent<Image>().color = new Color(0.5f, 0.5f, 0.55f);
        MakeIcon(phoneRoot, "Home", circleSprite, new Color(0.7f, 0.7f, 0.75f), new Vector2(14, 14)).anchoredPosition = new Vector2(0, -48);
        RectTransform pb = MakeIcon(phoneRoot, "PBadge", circleSprite, new Color(0.9f, 0.1f, 0.1f), new Vector2(34, 34));
        pb.anchoredPosition = new Vector2(30, 52);
        MakeText(pb, "BT", "!", 24, TextAnchor.MiddleCenter, Color.white, C, Vector2.zero, new Vector2(34, 34));
        phoneBadge = pb.gameObject;
        Button phb = phoneRoot.gameObject.AddComponent<Button>();
        phb.targetGraphic = pbody;
        phb.onClick.AddListener(OpenPhone);
        phoneButton = phoneRoot.gameObject;
        phoneButton.SetActive(false);

        // ---- emergency alert letter
        RectTransform a = MakeFramedPanel(canvasT, "AlertPanel", C, Vector2.zero, new Vector2(980, 780), 6f);
        alertPanel = a.parent.gameObject;
        BuildEnvelope(a, "OpenEnvelope", C, new Vector2(0, 285), 150f, true);
        MakeText(a, "Title", "EMERGENCY ALERT", 54, TextAnchor.MiddleCenter, redText, C, new Vector2(0, 170), new Vector2(800, 70));
        MakeText(a, "Where", "ROAD ACCIDENT  -  MAIN ROAD CROSSING", 26, TextAnchor.MiddleCenter, gold, C, new Vector2(0, 125), new Vector2(860, 40));
        alertDist = MakeText(a, "Dist", "", 26, TextAnchor.MiddleCenter, new Color(0.6f, 0.85f, 1f), C, new Vector2(0, 90), new Vector2(860, 40));
        MakeText(a, "Body", "A speeding car has hit a pedestrian on the main road. The injured person is lying on the road and is losing blood fast.\nEvery second counts!",
                 30, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, -5), new Vector2(860, 130));
        MakeText(a, "Ask", "Who do you call FIRST?", 36, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, -95), new Vector2(800, 50));
        Vector2 bs = new Vector2(430, 90);
        MakeButton(a, "AmbBtn", "Ambulance", blue, C, new Vector2(-235, -165), bs, () => OnDepartment("Ambulance"), 32);
        MakeButton(a, "PolBtn", "Police", blue, C, new Vector2(235, -165), bs, () => OnDepartment("Police"), 32);
        MakeButton(a, "FireBtn", "Fire Brigade", blue, C, new Vector2(-235, -270), bs, () => OnDepartment("Fire Brigade"), 32);
        MakeButton(a, "ResBtn", "Rescue Team", blue, C, new Vector2(235, -270), bs, () => OnDepartment("Rescue Team"), 32);
        alertWarn = MakeText(a, "Warn", "", 26, TextAnchor.MiddleCenter, orange, C, new Vector2(0, -350), new Vector2(880, 60));
        MakeButton(a, "CloseBtn", "X", new Color(0.7f, 0.1f, 0.1f), C, new Vector2(440, 350), new Vector2(70, 70), CloseAlert, 32);
        alertPanel.SetActive(false);

        // ---- first aid choice panel
        RectTransform f = MakeFramedPanel(canvasT, "FirstAidPanel", C, Vector2.zero, new Vector2(1000, 640), 6f);
        faPanel = f.parent.gameObject;
        MakeIcon(f, "Cross", circleSprite, new Color(0.85f, 0.08f, 0.08f), new Vector2(76, 76)).anchoredPosition = new Vector2(-430, 245);
        RectTransform cv = MakeRect("CrossV", f, C, new Vector2(-430, 245), new Vector2(14, 44));
        cv.gameObject.AddComponent<Image>().color = Color.white;
        RectTransform ch = MakeRect("CrossH", f, C, new Vector2(-430, 245), new Vector2(44, 14));
        ch.gameObject.AddComponent<Image>().color = Color.white;
        faStep = MakeText(f, "Step", "", 26, TextAnchor.MiddleCenter, gold, C, new Vector2(0, 270), new Vector2(600, 36));
        faTitle = MakeText(f, "Title", "", 42, TextAnchor.MiddleCenter, redText, C, new Vector2(0, 222), new Vector2(760, 56));
        faQuestion = MakeText(f, "Question", "", 32, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, 135), new Vector2(900, 90));
        for (int b = 0; b < 3; b++)
        {
            int idx = b;
            faButtons[b] = MakeCardButton(f, "Opt" + b, b + 1, new Vector2(0, 30 - b * 100), new Vector2(880, 84), out faTexts[b], out faImgs[b]);
            faButtons[b].onClick.AddListener(() => OnAidChoice(idx));
        }
        faHint = MakeText(f, "Hint", "", 26, TextAnchor.MiddleCenter, orange, C, new Vector2(0, -255), new Vector2(900, 70));
        faPanel.SetActive(false);

        // ---- phone panel
        RectTransform ph = MakeFramedPanel(canvasT, "PhonePanel", C, Vector2.zero, new Vector2(470, 800), 10f, new Color(0.6f, 0.62f, 0.68f));
        phonePanel = ph.parent.gameObject;
        MakeText(ph, "Time", "9:41", 24, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, 360), new Vector2(200, 30));
        MakeText(ph, "Title", "CONTACTS", 40, TextAnchor.MiddleCenter, gold, C, new Vector2(0, 305), new Vector2(400, 50));
        phoneTask = MakeText(ph, "Task", "", 24, TextAnchor.MiddleCenter, new Color(0.6f, 0.85f, 1f), C, new Vector2(0, 245), new Vector2(400, 60));
        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            contactBtns[i] = MakeButton(ph, "Contact" + i, "", blue, C, new Vector2(0, 150 - i * 90), new Vector2(400, 76), () => OnContact(idx), 28);
            contactTexts[i] = contactBtns[i].GetComponentInChildren<Text>();
        }
        phoneStatus = MakeText(ph, "Status", "", 26, TextAnchor.MiddleCenter, gold, C, new Vector2(0, -290), new Vector2(400, 70));
        MakeButton(ph, "Hang", "CLOSE", new Color(0.7f, 0.1f, 0.1f), C, new Vector2(0, -355), new Vector2(300, 56), ClosePhone, 26);
        phonePanel.SetActive(false);

        // ---- questioning panel
        RectTransform q = MakeFramedPanel(canvasT, "QuestionPanel", C, Vector2.zero, new Vector2(1220, 740), 6f);
        qPanel = q.parent.gameObject;
        MakeText(q, "Title", "QUESTION THE DRIVER", 44, TextAnchor.MiddleCenter, redText, C, new Vector2(0, 320), new Vector2(800, 60));
        MakeText(q, "Head", "ASK A QUESTION", 24, TextAnchor.MiddleCenter, gold, C, new Vector2(-330, 255), new Vector2(560, 30));
        for (int i = 0; i < 7; i++)
        {
            int idx = i;
            qButtons[i] = MakeButton(q, "Q" + i, qTexts[qOrder[i]], blue, C, new Vector2(-330, 195 - i * 72), new Vector2(560, 64), () => OnQuestion(idx), 24);
            qImgs[i] = qButtons[i].GetComponent<Image>();
            qTextsUI[i] = qButtons[i].GetComponentInChildren<Text>();
        }
        MakeText(q, "DriverLabel", "THE DRIVER", 24, TextAnchor.MiddleCenter, gold, C, new Vector2(340, 280), new Vector2(300, 30));
        BuildFace(q, new Vector2(340, 140), 240f, new Color(0.95f, 0.78f, 0.65f), new Color(0.08f, 0.06f, 0.05f), 1.05f, false, false,
                  new Color(0.2f, 0.35f, 0.65f), new Color(0.85f, 0.9f, 0.95f));
        RectTransform bubble = MakeRect("Bubble", q, C, new Vector2(340, -95), new Vector2(500, 240));
        bubble.gameObject.AddComponent<Image>().color = new Color(0.97f, 0.95f, 0.86f);
        qAnswerText = MakeText(bubble, "Answer", "", 28, TextAnchor.MiddleCenter, new Color(0.1f, 0.12f, 0.25f), C, Vector2.zero, new Vector2(460, 210));
        qAnswerText.GetComponent<Shadow>().enabled = false;
        qProgress = MakeText(q, "Progress", "", 26, TextAnchor.MiddleCenter, Color.white, C, new Vector2(-330, -300), new Vector2(560, 36));
        Button chk = MakeButton(q, "CheckLic", "CHECK HIS LICENSE", new Color(0.7f, 0.1f, 0.1f), C, new Vector2(340, -300), new Vector2(500, 70), OnCheckLicense, 30);
        checkLicBtn = chk.gameObject;
        checkLicBtn.SetActive(false);
        MakeButton(q, "CloseQ", "X", new Color(0.7f, 0.1f, 0.1f), C, new Vector2(560, 320), new Vector2(60, 60), CloseQuestions, 30);
        qPanel.SetActive(false);

        // ---- license check panel
        RectTransform l = MakeFramedPanel(canvasT, "LicensePanel", C, Vector2.zero, new Vector2(1100, 660), 6f);
        licPanel = l.parent.gameObject;
        MakeText(l, "Title", "LICENSE CHECK", 46, TextAnchor.MiddleCenter, redText, C, new Vector2(0, 285), new Vector2(800, 60));
        RectTransform card = MakeRect("Card", l, C, new Vector2(-260, 85), new Vector2(560, 330));
        card.gameObject.AddComponent<Image>().color = new Color(0.96f, 0.93f, 0.82f);
        RectTransform head = MakeRect("Head", card, C, new Vector2(0, 140), new Vector2(560, 50));
        head.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.25f, 0.6f);
        MakeText(head, "HT", "DRIVING LICENSE", 28, TextAnchor.MiddleCenter, Color.white, C, Vector2.zero, new Vector2(560, 50));
        BuildFace(card, new Vector2(-175, -20), 190f, new Color(0.78f, 0.6f, 0.45f), new Color(0.65f, 0.65f, 0.68f), 0.78f, true, true,
                  new Color(0.4f, 0.35f, 0.3f), new Color(0.7f, 0.8f, 0.9f));
        Color ink = new Color(0.1f, 0.1f, 0.2f);
        string[] lines = { "NAME:  ADNAN QURESHI", "DOB:  03 NOV 1978", "LIC NO:  LHR-48291-77", "EXPIRY:  14 AUG 2029", "CLASS:  LTV" };
        for (int i = 0; i < lines.Length; i++)
        {
            Text lt = MakeText(card, "L" + i, lines[i], 22, TextAnchor.MiddleLeft, ink, C, new Vector2(100, 65 - i * 42), new Vector2(330, 36));
            lt.GetComponent<Shadow>().enabled = false;
        }
        MakeText(l, "DriverLabel", "THE DRIVER (in front of you)", 24, TextAnchor.MiddleCenter, gold, C, new Vector2(335, 270), new Vector2(380, 30));
        RectTransform frame = MakeRect("DriverFrame", l, C, new Vector2(335, 130), new Vector2(246, 246));
        frame.gameObject.AddComponent<Image>().color = new Color(0.85f, 0.1f, 0.1f);
        BuildFace(l, new Vector2(335, 130), 236f, new Color(0.95f, 0.78f, 0.65f), new Color(0.08f, 0.06f, 0.05f), 1.05f, false, false,
                  new Color(0.2f, 0.35f, 0.65f), new Color(0.85f, 0.9f, 0.95f));
        MakeText(l, "Says", "He told you his name is \"Bilal Ahmed\".", 24, TextAnchor.MiddleCenter, new Color(0.6f, 0.85f, 1f), C, new Vector2(335, -15), new Vector2(380, 70));
        MakeText(l, "Ask", "Does the photo on the license match the driver?", 32, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, -115), new Vector2(1000, 50));
        MakeButton(l, "Yes", "YES - it matches", blue, C, new Vector2(-260, -195), new Vector2(480, 80), () => OnLicenseChoice(true), 30);
        MakeButton(l, "No", "NO - it is a FAKE license!", blue, C, new Vector2(260, -195), new Vector2(480, 80), () => OnLicenseChoice(false), 30);
        licHint = MakeText(l, "Hint", "", 26, TextAnchor.MiddleCenter, orange, C, new Vector2(0, -270), new Vector2(1000, 60));
        MakeButton(l, "CloseL", "X", new Color(0.7f, 0.1f, 0.1f), C, new Vector2(510, 290), new Vector2(60, 60), CloseLicense, 30);
        licPanel.SetActive(false);

        // ---- end panel (win / fail)
        RectTransform e = MakeFramedPanel(canvasT, "EndPanel", C, Vector2.zero, new Vector2(820, 460), 6f);
        endPanel = e.parent.gameObject;
        endTitle = MakeText(e, "EndTitle", "", 60, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, 135), new Vector2(740, 90));
        endBody = MakeText(e, "EndBody", "", 32, TextAnchor.MiddleCenter, Color.white, C, new Vector2(0, 10), new Vector2(740, 160));
        endButton = MakeButton(e, "EndButton", "OK", new Color(0.7f, 0.1f, 0.1f), C, new Vector2(0, -150), new Vector2(380, 90), () => { }, 32);
        endPanel.SetActive(false);

        // ---- cinematic bars + title card
        barTop = MakeStretchBar("BarTop", true);
        barBottom = MakeStretchBar("BarBottom", false);

        RectTransform fade = MakeRect("TitleCard", canvasT, C, Vector2.zero, new Vector2(100, 100));
        fade.anchorMin = Vector2.zero;
        fade.anchorMax = Vector2.one;
        fade.offsetMin = Vector2.zero;
        fade.offsetMax = Vector2.zero;
        fadeImg = fade.gameObject.AddComponent<Image>();
        fadeImg.color = Color.black;
        fadeImg.raycastTarget = false;
        fadeSub = MakeText(fade, "Sub", "EMERGENCY SQUAD  -  LEVEL 2", 36, TextAnchor.MiddleCenter, gold, C, new Vector2(0, 60), new Vector2(1000, 50));
        fadeTitle = MakeText(fade, "Name", "ROAD ACCIDENT", 96, TextAnchor.MiddleCenter, redText, C, new Vector2(0, -20), new Vector2(1400, 120));
        fadeStart = Time.time;
    }

    GameObject MakeStretchBar(string name, bool top)
    {
        RectTransform rt = MakeRect(name, canvasT, new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, new Vector2(0, 110));
        rt.anchorMin = new Vector2(0, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = new Vector2(0, 110);
        rt.anchoredPosition = Vector2.zero;
        Image im = rt.gameObject.AddComponent<Image>();
        im.color = Color.black;
        im.raycastTarget = false;
        return rt.gameObject;
    }

    // ------------------------------------------------------------ FACE DRAWING (license photo / driver portrait)

    Image Dot(Transform parent, float w, float h, float x, float y, Color col)
    {
        RectTransform rt = MakeRect("Dot", parent, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h));
        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = circleSprite;
        im.color = col;
        im.raycastTarget = false;
        return im;
    }

    Image Box(Transform parent, float w, float h, float x, float y, Color col)
    {
        RectTransform rt = MakeRect("Box", parent, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h));
        Image im = rt.gameObject.AddComponent<Image>();
        im.color = col;
        im.raycastTarget = false;
        return im;
    }

    void BuildFace(Transform parent, Vector2 pos, float s, Color skin, Color hair, float hairScale, bool beard, bool glasses, Color shirt, Color bg)
    {
        RectTransform root = MakeRect("Face", parent, new Vector2(0.5f, 0.5f), pos, new Vector2(s, s));
        Image bgI = root.gameObject.AddComponent<Image>();
        bgI.color = bg;
        bgI.raycastTarget = false;
        root.gameObject.AddComponent<RectMask2D>();

        Color skinDark = skin * 0.88f;
        skinDark.a = 1f;
        Color dark = new Color(0.08f, 0.07f, 0.07f);

        Dot(root, 0.95f * s, 0.8f * s, 0, -0.52f * s, shirt);                          // shoulders
        Box(root, 0.2f * s, 0.24f * s, 0, -0.2f * s, skinDark);                          // neck
        Dot(root, 0.62f * s * hairScale, 0.66f * s * hairScale, 0, 0.1f * s, hair);      // hair
        Dot(root, 0.08f * s, 0.14f * s, -0.29f * s, 0.03f * s, skinDark);                // ears
        Dot(root, 0.08f * s, 0.14f * s, 0.29f * s, 0.03f * s, skinDark);
        Dot(root, 0.56f * s, 0.66f * s, 0, 0f, skin);                                    // head
        if (beard) Dot(root, 0.5f * s, 0.34f * s, 0, -0.16f * s, hair);                  // beard
        Box(root, 0.13f * s, 0.022f * s, -0.12f * s, 0.18f * s, hair);                   // eyebrows
        Box(root, 0.13f * s, 0.022f * s, 0.12f * s, 0.18f * s, hair);
        if (glasses)
        {
            Dot(root, 0.2f * s, 0.17f * s, -0.12f * s, 0.08f * s, dark);
            Dot(root, 0.2f * s, 0.17f * s, 0.12f * s, 0.08f * s, dark);
            Box(root, 0.06f * s, 0.015f * s, 0, 0.09f * s, dark);
        }
        Dot(root, 0.14f * s, 0.1f * s, -0.12f * s, 0.08f * s, Color.white);              // eyes
        Dot(root, 0.14f * s, 0.1f * s, 0.12f * s, 0.08f * s, Color.white);
        Dot(root, 0.05f * s, 0.05f * s, -0.12f * s, 0.08f * s, dark);
        Dot(root, 0.05f * s, 0.05f * s, 0.12f * s, 0.08f * s, dark);
        Dot(root, 0.07f * s, 0.09f * s, 0, -0.03f * s, skinDark);                        // nose
        Box(root, 0.17f * s, 0.025f * s, 0, -0.14f * s, new Color(0.55f, 0.15f, 0.15f)); // mouth
    }

    // ------------------------------------------------------------ SPRITES + BASIC UI PIECES

    RectTransform BuildEnvelope(Transform parent, string name, Vector2 anchor, Vector2 pos, float w, bool open)
    {
        float h = w * 0.7f;
        Vector2 c0 = new Vector2(0.5f, 0.5f);
        Color cream = new Color(0.96f, 0.92f, 0.80f);
        Color shade = new Color(0.86f, 0.80f, 0.64f);

        RectTransform root = MakeRect(name, parent, anchor, pos, new Vector2(w, h));
        root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.003f);

        if (open)
        {
            RectTransform flap = MakeRect("Flap", root, c0, new Vector2(0, h * 0.38f), new Vector2(w, h * 0.55f));
            Image fi = flap.gameObject.AddComponent<Image>();
            fi.sprite = triSprite;
            fi.color = shade;
            flap.localRotation = Quaternion.Euler(0, 0, 180);

            RectTransform paper = MakeRect("Paper", root, c0, new Vector2(0, h * 0.18f), new Vector2(w * 0.8f, h * 0.8f));
            paper.gameObject.AddComponent<Image>().color = new Color(0.98f, 0.98f, 0.98f);
            for (int i = 0; i < 3; i++)
            {
                RectTransform ln = MakeRect("Line" + i, paper, c0, new Vector2(0, h * 0.22f - i * h * 0.16f), new Vector2(w * 0.55f, h * 0.04f));
                ln.gameObject.AddComponent<Image>().color = new Color(0.75f, 0.75f, 0.8f);
            }

            RectTransform front = MakeRect("Front", root, c0, new Vector2(0, -h * 0.2f), new Vector2(w, h * 0.6f));
            front.gameObject.AddComponent<Image>().color = cream;
        }
        else
        {
            RectTransform body = MakeRect("Body", root, c0, Vector2.zero, new Vector2(w, h));
            body.gameObject.AddComponent<Image>().color = cream;

            RectTransform flap = MakeRect("Flap", root, c0, new Vector2(0, h * 0.22f), new Vector2(w, h * 0.56f));
            Image fi = flap.gameObject.AddComponent<Image>();
            fi.sprite = triSprite;
            fi.color = shade;

            RectTransform seal = MakeRect("Seal", root, c0, new Vector2(0, -h * 0.04f), new Vector2(w * 0.2f, w * 0.2f));
            Image si = seal.gameObject.AddComponent<Image>();
            si.sprite = circleSprite;
            si.color = new Color(0.8f, 0.1f, 0.1f);
        }
        return root;
    }

    Sprite MakeTriangleSprite()
    {
        int w = 128, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float half = (y + 0.5f) / h * (w * 0.5f);
                bool inside = Mathf.Abs(x + 0.5f - w * 0.5f) <= half;
                px[y * w + x] = inside ? Color.white : new Color(1, 1, 1, 0);
            }
        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite MakeCircleSprite()
    {
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Color[] px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s * 0.5f, s * 0.5f));
                px[y * s + x] = new Color(1, 1, 1, Mathf.Clamp01(s * 0.5f - dist));
            }
        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    Text MakeText(Transform parent, string name, string content, int size, TextAnchor align, Color color,
                  Vector2 anchor, Vector2 pos, Vector2 sz)
    {
        RectTransform rt = MakeRect(name, parent, anchor, pos, sz);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Shadow sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.8f);
        sh.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    Button MakeButton(Transform parent, string name, string label, Color col, Vector2 anchor,
                      Vector2 pos, Vector2 sz, UnityAction onClick, int fontSize)
    {
        RectTransform rt = MakeRect(name, parent, anchor, pos, sz);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = col;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);

        Text t = MakeText(rt, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, sz);
        RectTransform tr = t.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(8, 0);
        tr.offsetMax = new Vector2(-8, 0);
        return b;
    }

    // a big answer "card" with a numbered badge (like the choice cards in Level 1)
    Button MakeCardButton(Transform parent, string name, int number, Vector2 pos, Vector2 sz, out Text label, out Image bg)
    {
        Vector2 c0 = new Vector2(0.5f, 0.5f);
        RectTransform rt = MakeRect(name, parent, c0, pos, sz);
        bg = rt.gameObject.AddComponent<Image>();
        bg.color = blue;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;

        RectTransform badge = MakeRect("Badge", rt, c0, new Vector2(-sz.x * 0.5f + 45f, 0), new Vector2(52, 52));
        Image bi = badge.gameObject.AddComponent<Image>();
        bi.sprite = circleSprite;
        bi.color = new Color(0.85f, 0.1f, 0.1f);
        bi.raycastTarget = false;
        MakeText(badge, "N", number.ToString(), 30, TextAnchor.MiddleCenter, Color.white, c0, Vector2.zero, new Vector2(52, 52));

        label = MakeText(rt, "Label", "", 28, TextAnchor.MiddleLeft, Color.white, c0, new Vector2(30, 0), new Vector2(sz.x - 130, sz.y - 10));
        return b;
    }

    RectTransform MakeFramedPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 sz, float border)
    {
        return MakeFramedPanel(parent, name, anchor, pos, sz, border, new Color(0.85f, 0.1f, 0.1f));
    }

    RectTransform MakeFramedPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 sz, float border, Color borderColor)
    {
        RectTransform outer = MakeRect(name, parent, anchor, pos, sz);
        outer.gameObject.AddComponent<Image>().color = borderColor;
        RectTransform inner = MakeRect("Inner", outer, new Vector2(0.5f, 0.5f), Vector2.zero, sz);
        inner.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.18f, 0.95f);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(border, border);
        inner.offsetMax = new Vector2(-border, -border);
        return inner;
    }

    RectTransform MakeBar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, out RectTransform fill)
    {
        RectTransform bg = MakeRect(name, parent, anchor, pos, size);
        bg.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
        fill = MakeRect("Fill", bg, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        fill.gameObject.AddComponent<Image>().color = fillColor;
        fill.anchorMin = new Vector2(0, 0);
        fill.anchorMax = new Vector2(1, 1);
        fill.pivot = new Vector2(0, 0.5f);
        fill.offsetMin = new Vector2(3, 3);
        fill.offsetMax = new Vector2(-3, -3);
        return bg;
    }
}