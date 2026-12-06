using System.Numerics;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibInputUtils
{
    //------------------------------------------------------------------------------------
    // Keyboard Input Functions
    //------------------------------------------------------------------------------------

    public static bool IsPressed(this KeyboardKey key)
    {
        return Raylib.IsKeyPressed(key);
    }

    public static bool IsPressedRepeat(this KeyboardKey key)
    {
        return Raylib.IsKeyPressedRepeat(key);
    }

    public static bool IsDown(this KeyboardKey key)
    {
        return Raylib.IsKeyDown(key);
    }

    public static bool IsReleased(this KeyboardKey key)
    {
        return Raylib.IsKeyReleased(key);
    }

    public static bool IsUp(this KeyboardKey key)
    {
        return Raylib.IsKeyUp(key);
    }

    public static KeyboardKey GetKeyPressed()
    {
        int key = Raylib.GetKeyPressed();
        return Enum.IsDefined(typeof(KeyboardKey), key) ? (KeyboardKey)key : KeyboardKey.Null;
    }

    public static int GetCharPressed()
    {
        return Raylib.GetCharPressed();
    }

    public static string? GetKeyName(this KeyboardKey key)
    {
        unsafe
        {
            sbyte* ptr = Raylib.GetKeyName(key);
            return ptr == null ? string.Empty : Marshal.PtrToStringUTF8((IntPtr)ptr);
        }
    }

    public static void SetExitKey(this KeyboardKey key)
    {
        Raylib.SetExitKey(key);
    }

    //------------------------------------------------------------------------------------
    // Gamepad Input Functions
    //------------------------------------------------------------------------------------

    public static bool IsGamepadAvailable(int gamepad)
    {
        return Raylib.IsGamepadAvailable(gamepad);
    }

    public static string? GetGamepadName(int gamepad)
    {
        unsafe
        {
            sbyte* ptr = Raylib.GetGamepadName(gamepad);
            return ptr == null ? string.Empty : Marshal.PtrToStringUTF8((IntPtr)ptr);
        }
    }

    public static bool IsGamepadButtonPressed(int gamepad, GamepadButton button)
    {
        return Raylib.IsGamepadButtonPressed(gamepad, button);
    }

    public static bool IsGamepadButtonDown(int gamepad, GamepadButton button)
    {
        return Raylib.IsGamepadButtonDown(gamepad, button);
    }

    public static bool IsGamepadButtonReleased(int gamepad, GamepadButton button)
    {
        return Raylib.IsGamepadButtonReleased(gamepad, button);
    }

    public static bool IsGamepadButtonUp(int gamepad, GamepadButton button)
    {
        return Raylib.IsGamepadButtonUp(gamepad, button);
    }

    public static int GetGamepadButtonPressed()
    {
        return Raylib.GetGamepadButtonPressed();
    }

    public static int GetGamepadAxisCount(int gamepad)
    {
        return Raylib.GetGamepadAxisCount(gamepad);
    }

    public static float GetGamepadAxisMovement(int gamepad, GamepadAxis axis)
    {
        return Raylib.GetGamepadAxisMovement(gamepad, axis);
    }

    public static int SetGamepadMappings(string mappings)
    {
        if (string.IsNullOrEmpty(mappings))
        {
            return 0;
        }

        IntPtr ptr = Marshal.StringToCoTaskMemUTF8(mappings);
        try
        {
            unsafe
            {
                return Raylib.SetGamepadMappings((sbyte*)ptr);
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(ptr);
        }
    }

    public static void SetGamepadVibration(int gamepad, float leftMotor, float rightMotor, float duration)
    {
        Raylib.SetGamepadVibration(gamepad, leftMotor, rightMotor, duration);
    }

    //------------------------------------------------------------------------------------
    // Mouse Input Functions
    //------------------------------------------------------------------------------------

    public static bool IsPressed(this MouseButton button)
    {
        return Raylib.IsMouseButtonPressed(button);
    }

    public static bool IsDown(this MouseButton button)
    {
        return Raylib.IsMouseButtonDown(button);
    }

    public static bool IsReleased(this MouseButton button)
    {
        return Raylib.IsMouseButtonReleased(button);
    }

    public static bool IsUp(this MouseButton button)
    {
        return Raylib.IsMouseButtonUp(button);
    }

    public static int GetMouseX()
    {
        return Raylib.GetMouseX();
    }

    public static int GetMouseY()
    {
        return Raylib.GetMouseY();
    }

    public static Vector2 GetMousePosition()
    {
        return Raylib.GetMousePosition();
    }

    public static Vector2 GetMouseDelta()
    {
        return Raylib.GetMouseDelta();
    }

    public static void SetMousePosition(int x, int y)
    {
        Raylib.SetMousePosition(x, y);
    }

    public static void SetMouseOffset(int offsetX, int offsetY)
    {
        Raylib.SetMouseOffset(offsetX, offsetY);
    }

    public static void SetMouseScale(float scaleX, float scaleY)
    {
        Raylib.SetMouseScale(scaleX, scaleY);
    }

    public static float GetMouseWheelMove()
    {
        return Raylib.GetMouseWheelMove();
    }

    public static Vector2 GetMouseWheelMoveV()
    {
        return Raylib.GetMouseWheelMoveV();
    }

    public static void SetMouseCursor(this MouseCursor cursor)
    {
        Raylib.SetMouseCursor(cursor);
    }

    //------------------------------------------------------------------------------------
    // Touch Input Functions
    //------------------------------------------------------------------------------------

    public static int GetTouchX()
    {
        return Raylib.GetTouchX();
    }

    public static int GetTouchY()
    {
        return Raylib.GetTouchY();
    }

    public static Vector2 GetTouchPosition(int index)
    {
        return Raylib.GetTouchPosition(index);
    }

    public static int GetTouchPointId(int index)
    {
        return Raylib.GetTouchPointId(index);
    }

    public static int GetTouchPointCount()
    {
        return Raylib.GetTouchPointCount();
    }

    //------------------------------------------------------------------------------------
    // Gestures and Touch Handling Functions
    //------------------------------------------------------------------------------------

    public static void SetGesturesEnabled(this Gesture flags)
    {
        Raylib.SetGesturesEnabled(flags);
    }

    public static bool IsDetected(this Gesture gesture)
    {
        return Raylib.IsGestureDetected(gesture);
    }

    public static Gesture GetGestureDetected()
    {
        return Raylib.GetGestureDetected();
    }

    public static float GetGestureHoldDuration()
    {
        return Raylib.GetGestureHoldDuration();
    }

    public static Vector2 GetGestureDragVector()
    {
        return Raylib.GetGestureDragVector();
    }

    public static float GetGestureDragAngle()
    {
        return Raylib.GetGestureDragAngle();
    }

    public static Vector2 GetGesturePinchVector()
    {
        return Raylib.GetGesturePinchVector();
    }

    public static float GetGesturePinchAngle()
    {
        return Raylib.GetGesturePinchAngle();
    }
}