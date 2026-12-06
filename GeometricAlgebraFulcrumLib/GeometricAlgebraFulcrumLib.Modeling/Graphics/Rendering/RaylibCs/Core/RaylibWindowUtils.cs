using System.Numerics;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core
{
    /// <summary>
    /// Safe C# wrapper for raylib window, monitor, cursor, and clipboard functions.
    /// All methods map directly to the underlying Raylib API, using standard C# types
    /// (string, bool, IntPtr, Vector2, Image, etc.) instead of unsafe pointers or CBool.
    /// </summary>
    public static class RaylibWindowUtils
    {
        // ========================================================================
        // Window Initialization & Lifecycle
        // ========================================================================

        /// <summary>
        /// Initialize window and OpenGL context.
        /// </summary>
        public static unsafe void Initialize(int width, int height, string title)
        {
            if (string.IsNullOrEmpty(title)) title = "";
            byte[] bytes = Encoding.UTF8.GetBytes(title + "\0");
            fixed (byte* ptr = bytes)
            {
                Raylib.InitWindow(width, height, (sbyte*)ptr);
            }
        }

        /// <summary>
        /// Check if KEY_ESCAPE pressed or Close icon pressed.
        /// </summary>
        public static bool ShouldClose()
        {
            return Raylib.WindowShouldClose();
        }

        /// <summary>
        /// Close window and unload OpenGL context.
        /// </summary>
        public static void Close()
        {
            Raylib.CloseWindow();
        }

        // ========================================================================
        // Window State Queries (bool)
        // ========================================================================

        public static bool IsReady()
        {
            return Raylib.IsWindowReady();
        }

        public static bool IsFullscreen()
        {
            return Raylib.IsWindowFullscreen();
        }

        public static bool IsHidden()
        {
            return Raylib.IsWindowHidden();
        }

        public static bool IsMinimized()
        {
            return Raylib.IsWindowMinimized();
        }

        public static bool IsMaximized()
        {
            return Raylib.IsWindowMaximized();
        }

        public static bool IsFocused()
        {
            return Raylib.IsWindowFocused();
        }

        public static bool IsResized()
        {
            return Raylib.IsWindowResized();
        }

        public static bool IsInState(ConfigFlags flag)
        {
            return Raylib.IsWindowState(flag);
        }

        // ========================================================================
        // Window Configuration
        // ========================================================================

        public static void SetState(ConfigFlags flag)
        {
            Raylib.SetWindowState(flag);
        }

        public static void ClearState(ConfigFlags flag)
        {
            Raylib.ClearWindowState(flag);
        }

        public static void ToggleFullscreen()
        {
            Raylib.ToggleFullscreen();
        }

        public static void ToggleBorderlessWindowed()
        {
            Raylib.ToggleBorderlessWindowed();
        }

        public static void Maximize()
        {
            Raylib.MaximizeWindow();
        }

        public static void Minimize()
        {
            Raylib.MinimizeWindow();
        }

        public static void Restore()
        {
            Raylib.RestoreWindow();
        }

        /// <summary>
        /// Set icon for window (single image, RGBA 32bit).
        /// </summary>
        public static void SetIcon(Image image)
        {
            Raylib.SetWindowIcon(image);
        }

        /// <summary>
        /// Set icon for window (multiple images, RGBA 32bit).
        /// </summary>
        public static unsafe void SetIcons(Image[] images)
        {
            if (images.Length == 0) return;
            fixed (Image* ptr = images)
            {
                Raylib.SetWindowIcons(ptr, images.Length);
            }
        }

        /// <summary>
        /// Set title for window.
        /// </summary>
        public static unsafe void SetTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) title = "";
            byte[] bytes = Encoding.UTF8.GetBytes(title + "\0");
            fixed (byte* ptr = bytes)
            {
                Raylib.SetWindowTitle((sbyte*)ptr);
            }
        }

        public static void SetPosition(int x, int y)
        {
            Raylib.SetWindowPosition(x, y);
        }

        public static void SetMonitor(int monitor)
        {
            Raylib.SetWindowMonitor(monitor);
        }

        public static void SetMinSize(int width, int height)
        {
            Raylib.SetWindowMinSize(width, height);
        }

        public static void SetMaxSize(int width, int height)
        {
            Raylib.SetWindowMaxSize(width, height);
        }

        public static void SetSize(int width, int height)
        {
            Raylib.SetWindowSize(width, height);
        }

        public static void SetOpacity(float opacity)
        {
            Raylib.SetWindowOpacity(opacity);
        }

        public static void SetFocused()
        {
            Raylib.SetWindowFocused();
        }

        /// <summary>
        /// Get native window handle as IntPtr.
        /// </summary>
        public static unsafe IntPtr GetHandle()
        {
            return (IntPtr)Raylib.GetWindowHandle();
        }

        // ========================================================================
        // Screen & Render Dimensions
        // ========================================================================

        public static int GetScreenWidth()
        {
            return Raylib.GetScreenWidth();
        }

        public static int GetScreenHeight()
        {
            return Raylib.GetScreenHeight();
        }

        public static int GetRenderWidth()
        {
            return Raylib.GetRenderWidth();
        }

        public static int GetRenderHeight()
        {
            return Raylib.GetRenderHeight();
        }

        // ========================================================================
        // Monitor Information
        // ========================================================================

        public static int GetMonitorCount()
        {
            return Raylib.GetMonitorCount();
        }

        public static int GetCurrentMonitor()
        {
            return Raylib.GetCurrentMonitor();
        }

        public static Vector2 GetMonitorPosition(int monitor)
        {
            return Raylib.GetMonitorPosition(monitor);
        }

        public static int GetMonitorWidth(int monitor)
        {
            return Raylib.GetMonitorWidth(monitor);
        }

        public static int GetMonitorHeight(int monitor)
        {
            return Raylib.GetMonitorHeight(monitor);
        }

        public static int GetMonitorPhysicalWidth(int monitor)
        {
            return Raylib.GetMonitorPhysicalWidth(monitor);
        }

        public static int GetMonitorPhysicalHeight(int monitor)
        {
            return Raylib.GetMonitorPhysicalHeight(monitor);
        }

        public static int GetMonitorRefreshRate(int monitor)
        {
            return Raylib.GetMonitorRefreshRate(monitor);
        }

        public static Vector2 GetPosition()
        {
            return Raylib.GetWindowPosition();
        }

        public static Vector2 GetScaleDpi()
        {
            return Raylib.GetWindowScaleDPI();
        }

        /// <summary>
        /// Get the human-readable, UTF-8 encoded name of the specified monitor.
        /// The returned string is from an internal buffer; do not free.
        /// </summary>
        public static unsafe string GetMonitorName(int monitor)
        {
            sbyte* name = Raylib.GetMonitorName(monitor);
            return RaylibUtils.SBytePtrToString(name);
        }

        // ========================================================================
        // Clipboard
        // ========================================================================

        /// <summary>
        /// Get clipboard text content. The returned string is from an internal buffer; do not free.
        /// </summary>
        public static unsafe string GetClipboardText()
        {
            sbyte* text = Raylib.GetClipboardText();
            return RaylibUtils.SBytePtrToString(text);
        }

        /// <summary>
        /// Get clipboard image content (only works on Windows).
        /// </summary>
        public static Image GetClipboardImage()
        {
            return Raylib.GetClipboardImage();
        }

        /// <summary>
        /// Set clipboard text content.
        /// </summary>
        public static unsafe void SetClipboardText(string text)
        {
            if (string.IsNullOrEmpty(text)) text = "";
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
            fixed (byte* ptr = bytes)
            {
                Raylib.SetClipboardText((sbyte*)ptr);
            }
        }

        // ========================================================================
        // Event Waiting
        // ========================================================================

        public static void EnableEventWaiting()
        {
            Raylib.EnableEventWaiting();
        }

        public static void DisableEventWaiting()
        {
            Raylib.DisableEventWaiting();
        }

        // ========================================================================
        // Custom Frame Control (advanced)
        // ========================================================================

        public static void SwapScreenBuffer()
        {
            Raylib.SwapScreenBuffer();
        }

        public static void PollInputEvents()
        {
            Raylib.PollInputEvents();
        }

        public static void WaitTime(double seconds)
        {
            Raylib.WaitTime(seconds);
        }

        // ========================================================================
        // Cursor Control
        // ========================================================================

        public static void ShowCursor()
        {
            Raylib.ShowCursor();
        }

        public static void HideCursor()
        {
            Raylib.HideCursor();
        }

        public static bool IsCursorHidden()
        {
            return Raylib.IsCursorHidden();
        }

        public static void EnableCursor()
        {
            Raylib.EnableCursor();
        }

        public static void DisableCursor()
        {
            Raylib.DisableCursor();
        }

        public static bool IsCursorOnScreen()
        {
            return Raylib.IsCursorOnScreen();
        }
    }
}