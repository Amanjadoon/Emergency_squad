using UnityEngine;

public static class CursorUtil
{
    // ui = true shows the mouse for buttons. If your camera doesn't need a locked cursor,
    // change CursorLockMode.Locked to CursorLockMode.None.
    public static void Show(bool ui)
    {
        Cursor.visible = ui;
        Cursor.lockState = ui ? CursorLockMode.None : CursorLockMode.Locked;
    }
}