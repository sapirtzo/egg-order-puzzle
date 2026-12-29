using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Window control actions for the corner buttons. Put this on one GameObject in each scene
/// (Menu and Game) and wire UI buttons' OnClick to these methods:
///   X icon        -> QuitGame()
///   minimize icon -> MinimizeWindow()
///   window icon   -> ToggleWindowMode()
/// </summary>
public class WindowControls : MonoBehaviour
{
    [Tooltip("Resolution used when switching to windowed mode.")]
    public Vector2Int windowedResolution = new Vector2Int(1280, 720);

    /// <summary>Quit the game (stops Play mode in the editor).</summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Toggle between fullscreen and a smaller windowed resolution.</summary>
    public void ToggleWindowMode()
    {
        if (Screen.fullScreen)
        {
            // Go windowed at the smaller resolution.
            Screen.SetResolution(windowedResolution.x, windowedResolution.y, FullScreenMode.Windowed);
        }
        else
        {
            // Go back to fullscreen at the monitor's native resolution.
            Resolution max = Screen.currentResolution;
            Screen.SetResolution(max.width, max.height, FullScreenMode.FullScreenWindow);
        }
    }

    /// <summary>
    /// Minimize the window. Only works in a Windows standalone build (no-op elsewhere,
    /// since Unity has no cross-platform minimize API).
    /// </summary>
    public void MinimizeWindow()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        ShowWindow(GetActiveWindow(), SW_MINIMIZE);
#else
        Debug.Log("MinimizeWindow: only supported in a Windows standalone build.");
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    const int SW_MINIMIZE = 6;
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
#endif
}
