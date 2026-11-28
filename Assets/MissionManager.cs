
using UnityEngine;
using UnityEngine.SceneManagement;

public class MissionManager : MonoBehaviour
{
    public enum State { Waiting, Call, GoToFire, Complete }

    public static MissionManager Instance;

    public string missionTitle = "House Fire";
    public string location = "Residential Area";
    public float callDelay = 3f;

    public Transform player;
    public Transform fireLocation;

    [HideInInspector] public State state = State.Waiting;

    private float timer;

    void Awake()
    {
        Instance = this;
        state = State.Waiting;
        timer = 0f;
    }

    void Update()
    {
        if (state == State.Waiting)
        {
            timer += Time.deltaTime;

            if (timer >= callDelay)
                state = State.Call;
        }
        else if (state == State.Call && EnterPressed())
        {
            state = State.GoToFire;
        }
        else if (state == State.Complete && Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void FireOut()
    {
        state = State.Complete;
    }

    public static bool EnterPressed()
    {
        return Input.GetKeyDown(KeyCode.Return) ||
               Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    public static bool EnterHeld()
    {
        return Input.GetKey(KeyCode.Return) ||
               Input.GetKey(KeyCode.KeypadEnter);
    }

    void OnGUI()
    {
        GUIStyle title = new GUIStyle(GUI.skin.label);
        title.fontSize = 28;
        title.fontStyle = FontStyle.Bold;
        title.alignment = TextAnchor.MiddleCenter;
        title.wordWrap = true;
        title.normal.textColor = Color.white;

        GUIStyle body = new GUIStyle(GUI.skin.label);
        body.fontSize = 20;
        body.alignment = TextAnchor.MiddleCenter;
        body.wordWrap = true;
        body.normal.textColor = Color.white;

        float w = 640f;
        float x = (Screen.width - w) / 2f;
        float cy = Screen.height / 2f;

        if (state == State.Call)
        {
            GUI.Box(new Rect(x, cy - 130, w, 260), "");
            GUI.Label(new Rect(x, cy - 120, w, 50),
                "EMERGENCY CALL", title);

            GUI.Label(new Rect(x + 20, cy - 60, w - 40, 100),
                missionTitle + " reported at: " + location +
                "\nDepartment: Fire Brigade", body);

            GUI.Label(new Rect(x, cy + 60, w, 40),
                "Press ENTER to accept", body);
        }
        else if (state == State.GoToFire)
        {
            if (player != null && fireLocation != null)
            {
                float d = Vector3.Distance(
                    player.position, fireLocation.position);

                GUI.Box(new Rect(x, 15, w, 100), "");
                GUI.Label(new Rect(x, 20, w, 30),
                    "MISSION: " + missionTitle, title);

                GUI.Label(new Rect(x + 10, 55, w - 20, 60),
                    "Go to the house fire and HOLD ENTER to spray water\n" +
                    "Distance: " + Mathf.RoundToInt(d) + " m", body);
            }
        }
        else if (state == State.Complete)
        {
            GUI.Box(new Rect(x, cy - 90, w, 180), "");
            GUI.Label(new Rect(x, cy - 70, w, 60),
                "MISSION COMPLETE", title);
            GUI.Label(new Rect(x, cy, w, 40),
                "The fire is out. Press R to restart.", body);
        }
    }
}
