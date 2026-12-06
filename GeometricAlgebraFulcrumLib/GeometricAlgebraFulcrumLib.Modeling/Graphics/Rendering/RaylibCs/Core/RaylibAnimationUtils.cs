using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core
{
    /// <summary>
    /// Safe C# wrapper for raylib model animation loading, updating, and unloading functions.
    /// All methods map directly to the underlying Raylib API, using standard C# types
    /// (string, bool, float) while exposing raw pointers for animation data management.
    /// </summary>
    public static class RaylibAnimationUtils
    {
        // ========================================================================
        // Model Animation Loading / Unloading
        // ========================================================================

        /// <summary>
        /// Load model animations from a file.
        /// </summary>
        /// <param name="fileName">Path to the animation file (e.g., .iqm, .glb).</param>
        /// <param name="nativeHandle">Output: an opaque handle to the unmanaged memory block.
        /// Must be passed to <see cref="Unload"/> when the returned array is no longer needed.</param>
        /// <returns>An array of <see cref="ModelAnimation"/> structs. The array is a shallow copy;
        /// the internal pointers (bones, framePoses) reference the unmanaged memory.
        /// <strong>Do not use the array after calling <see cref="Unload"/></strong>.</returns>
        public static ModelAnimation[] LoadFromFile(string fileName, out IntPtr nativeHandle)
        {
            nativeHandle = IntPtr.Zero;
            if (string.IsNullOrEmpty(fileName)) return [];

            int count = 0;
            byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
            
            unsafe
            {
                fixed (byte* ptr = bytes)
                {
                    ModelAnimation* anims = Raylib.LoadModelAnimations((sbyte*)ptr, &count);
                    if (anims == null || count == 0) return [];

                    ModelAnimation[] result = new ModelAnimation[count];
                    for (int i = 0; i < count; i++)
                        result[i] = anims[i];

                    nativeHandle = (IntPtr)anims;
                    return result;
                }
            }
        }

        /// <summary>
        /// Unload an array of model animations previously loaded with <see cref="LoadFromFile"/>.
        /// </summary>
        /// <param name="nativeHandle">The handle returned by <see cref="LoadFromFile"/>.</param>
        /// <param name="animCount">The number of animations in the array.</param>
        public static void Unload(IntPtr nativeHandle, int animCount)
        {
            if (nativeHandle == IntPtr.Zero || animCount <= 0) return;
            
            unsafe
            {
                Raylib.UnloadModelAnimations((ModelAnimation*)nativeHandle, animCount);
            }
        }

        
    }
}