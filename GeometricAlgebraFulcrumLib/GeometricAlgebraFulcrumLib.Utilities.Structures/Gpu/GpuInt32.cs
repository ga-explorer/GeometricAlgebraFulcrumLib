using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

public static class GpuInt32
{
    public const int True = ~0;
    
    public const int False = 0;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsTrue(int value) => value != 0;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFalse(int value) => value == 0;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int IsInt32True(int value) => value == 0 ? 0 : -1;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int IsInt32False(int value) => value == 0 ? -1 : 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Min(int value1, int value2) => value1 < value2 ? value1 : value2; 

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Max(int value1, int value2) => value1 > value2 ? value1 : value2; 
}