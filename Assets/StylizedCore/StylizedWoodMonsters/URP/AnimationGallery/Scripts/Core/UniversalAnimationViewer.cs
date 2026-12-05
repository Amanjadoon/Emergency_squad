using UnityEngine;
using StylizedCore.StylizedWoodMonsters.AnimationGallery.Controllers;
using StylizedCore.StylizedWoodMonsters.AnimationGallery.Effects;
using StylizedCore.StylizedWoodMonsters.AnimationGallery.CameraControllers;

namespace StylizedCore.StylizedWoodMonsters.AnimationGallery.Core
{
    /// <summary>
    /// Viewer display modes.
    /// </summary>
    public enum ViewerMode { Simple, Advanced }

/// <summary>
/// Main runtime viewer for animations, skin switching and camera integration.
/// (On-screen help UI removed.)
/// </summary>
public class UniversalAnimationViewer : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private Animator animator;
    [SerializeField] private AnimationEffects animationEffects;
    [SerializeField] private TextureSetController textureSetController;
    [SerializeField] private ViewerCameraController cameraController;

    [Header("CAMERA SETTINGS")]
    /// <summary>
    /// Manual height value used by the camera to adapt to this model.
    /// </summary>
    public float alturaManual = 1.8f;

    /// <summary>
    /// Custom zoom value applied when the camera focuses this model.
    /// </summary>
    public float zoomPersonalizado = 1.8f;

    [Header("CONFIGURATION")]
    /// <summary>
    /// Current viewer mode.
    /// </summary>
    public ViewerMode mode = ViewerMode.Advanced;

    /// <summary>
    /// Animation set containing the exact Animator state names.
    /// </summary>
    public AnimationSet animationSet;

    [Header("INPUT")]
    /// <summary>
    /// Keyboard shortcuts (A, D, SPACE, P, Z, X, L).
    /// Turned OFF so they do not interfere with your game controls.
    /// Tick this in the Inspector if you ever want them back.
    /// </summary>
    public bool enableKeyboardShortcuts = false;

    private bool paused = false;
    private bool showUI = true;
    private bool minimalUI = false;
    private int currentIndex = 0;
    private string currentAnimation = "";

    /// <summary>
    /// Initializes references, validates configuration
    /// and forces the initial camera adaptation.
    /// </summary>
    private void Start()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (animationSet == null || animationSet.animationNames.Length == 0)
        {
            Debug.LogError("❌ UniversalAnimationViewer: No AnimationSet assigned.");
            enabled = false;
            return;
        }

        if (textureSetController == null)
            textureSetController = GetComponentInChildren<TextureSetController>();

        if (animationEffects == null)
            animationEffects = GetComponentInChildren<AnimationEffects>();

        if (cameraController == null)
            cameraController = FindFirstObjectByType<ViewerCameraController>();

        // Force initial camera adaptation
        if (cameraController != null)
        {
            cameraController.SetTarget(this.transform);
            // Ensures camera framing is correct from frame 1
            cameraController.AdaptToModel(alturaManual, zoomPersonalizado);
        }

        PlayAnimation(0);
    }

    /// <summary>
    /// Updates input handling and manages UI visibility
    /// based on camera presentation state.
    /// </summary>
    private void Update()
    {
        if (enableKeyboardShortcuts) HandleInput();

        if (cameraController != null)
        {
            // 1. If the camera is in PRESENTATION mode, UI is always hidden.
            if (cameraController.IsPresenting)
            {
                showUI = false;
                ViewerCameraController.UIHiddenGlobal = false;
            }
            // 2. Otherwise, UI visibility depends on the global H toggle.
            else
            {
                showUI = !ViewerCameraController.UIHiddenGlobal;
            }
        }
    }

    /// <summary>
    /// Handles keyboard input for animation playback,
    /// pause control and texture set switching.
    /// </summary>
    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.A)) PreviousAnimation();
        if (Input.GetKeyDown(KeyCode.D)) NextAnimation();
        if (Input.GetKeyDown(KeyCode.Space)) RestartCurrentAnimation();

        if (Input.GetKeyDown(KeyCode.P))
        {
            paused = !paused;
            if (animator != null) animator.speed = paused ? 0f : 1f;
        }

        if (textureSetController != null)
        {
            if (Input.GetKeyDown(KeyCode.Z)) textureSetController.PreviousSet();
            if (Input.GetKeyDown(KeyCode.X)) textureSetController.NextSet();
        }
        if (Input.GetKeyDown(KeyCode.L))
        {
            minimalUI = !minimalUI;
        }
    }

    /// <summary>
    /// Plays an animation from the AnimationSet by index.
    /// </summary>
    /// <param name="index">Index of the animation to play.</param>
    public void PlayAnimation(int index)
    {
        if (index < 0 || index >= animationSet.animationNames.Length) return;
        if (animationEffects != null) animationEffects.OnAnimationChanged();

        animator.Rebind();
        animator.Update(0f);
        currentIndex = index;
        currentAnimation = animationSet.animationNames[index];
        animator.Play(currentAnimation, 0, 0f);
    }

    /// <summary>
    /// Plays the next animation in the list.
    /// </summary>
    public void NextAnimation() =>
        PlayAnimation((currentIndex + 1) % animationSet.animationNames.Length);

    /// <summary>
    /// Plays the previous animation in the list.
    /// </summary>
    public void PreviousAnimation() =>
        PlayAnimation((currentIndex - 1 + animationSet.animationNames.Length) % animationSet.animationNames.Length);

    /// <summary>
    /// Restarts the currently playing animation.
    /// </summary>
    public void RestartCurrentAnimation() =>
        animator.Play(currentAnimation, 0, 0f);

    /// <summary>
    /// On-screen UI removed on purpose (animation / camera / skin help text).
    /// </summary>
    void OnGUI()
    {
        // nothing is drawn
    }

    /// <summary>
    /// Updates animator, texture controller and camera
    /// when a new enemy is activated.
    /// </summary>
    /// <param name="enemy">Enemy GameObject to activate.</param>
    public void SetActiveEnemy(GameObject enemy)
    {
        animator = enemy.GetComponentInChildren<Animator>();
        textureSetController = enemy.GetComponentInChildren<TextureSetController>();

        UniversalAnimationViewer newViewer = enemy.GetComponentInChildren<UniversalAnimationViewer>();

        if (cameraController != null)
        {
            cameraController.SetTarget(enemy.transform);

            if (newViewer != null)
            {
                cameraController.AdaptToModel(newViewer.alturaManual, newViewer.zoomPersonalizado);
            }
        }

        showUI = true;
        PlayAnimation(0);
    }
}

}