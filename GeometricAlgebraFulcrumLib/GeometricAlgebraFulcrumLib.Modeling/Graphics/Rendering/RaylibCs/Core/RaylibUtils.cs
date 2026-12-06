using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibUtils
{
    // ========================================================================
    // Helpers for String/Byte Conversions
    // ========================================================================

    public static unsafe sbyte* StringToSBytePtr(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        byte[] nullTerminated = new byte[bytes.Length + 1];
        Array.Copy(bytes, nullTerminated, bytes.Length);
        fixed (byte* ptr = nullTerminated)
        {
            return (sbyte*)ptr;
        }
    }

    public static unsafe string SBytePtrToString(sbyte* ptr)
    {
        if (ptr == null) return string.Empty;
        int len = 0;
        while (ptr[len] != 0) len++;
        byte[] bytes = new byte[len];
        for (int i = 0; i < len; i++) bytes[i] = (byte)ptr[i];
        return Encoding.UTF8.GetString(bytes);
    }

    public static unsafe int[] IntPtrToArray(int* ptr, int count)
    {
        if (ptr == null || count == 0) return [];
        int[] result = new int[count];
        for (int i = 0; i < count; i++) result[i] = ptr[i];
        return result;
    }
    
    // ========================================================================
    // Timing Functions
    // ========================================================================

    /// <summary>
    /// Set target FPS (maximum).
    /// </summary>
    public static void SetTargetFps(int fps)
    {
        Raylib.SetTargetFPS(fps);
    }

    /// <summary>
    /// Get current FPS.
    /// </summary>
    public static int GetFps()
    {
        return Raylib.GetFPS();
    }

    /// <summary>
    /// Get time in seconds for the last frame drawn.
    /// </summary>
    public static float GetFrameTime()
    {
        return Raylib.GetFrameTime();
    }

    /// <summary>
    /// Get elapsed time in seconds since InitWindow().
    /// </summary>
    public static double GetTime()
    {
        return Raylib.GetTime();
    }

    // ========================================================================
    // Screenshot
    // ========================================================================

    /// <summary>
    /// Takes a screenshot of the current screen and saves it as a .png file.
    /// </summary>
    /// <param name="fileName">Path to the output file (e.g., "screenshot.png").</param>
    public static unsafe void TakeScreenshotToFile(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return;
        byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
        fixed (byte* ptr = bytes)
        {
            Raylib.TakeScreenshot((sbyte*)ptr);
        }
    }

    // ========================================================================
    // Configuration Flags
    // ========================================================================

    /// <summary>
    /// Setup window configuration flags (see ConfigFlags enum).
    /// Should be called before InitWindow.
    /// </summary>
    public static void SetConfigFlags(ConfigFlags flags)
    {
        Raylib.SetConfigFlags(flags);
    }
}