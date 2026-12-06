using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core
{
    [StructLayout(LayoutKind.Sequential)]
    public struct GpuCamera
    {
        public GpuFloat32Vector3 Origin;
        public GpuFloat32Vector3 U;
        public GpuFloat32Vector3 V;
        public GpuFloat32Vector3 W;
        public GpuFloat32Vector3 Horizontal;
        public GpuFloat32Vector3 Vertical;
        public GpuFloat32Vector3 LowerLeftCorner;
        public float LensRadius;
        public int Orthographic;

        // Precomputed basis
        public float HalfHeight, HalfWidth;

        // Factory method to run once on the CPU before sending to the GPU
        public static GpuCamera CreateCamera(
            GpuFloat32Vector3 origin, 
            GpuFloat32Vector3 lookAt, 
            GpuFloat32Vector3 up, 
            float fov, 
            float aspect, 
            float aperture, 
            float focusDist, 
            bool orthographic)
        {
            float lensRadius = aperture * 0.5f;
            float theta = fov * (float)Math.PI / 180.0f;
            float h = (float)Math.Tan(theta * 0.5f);
            float viewportHeight = 2.0f * h;
            float viewportWidth = aspect * viewportHeight;

            GpuFloat32Vector3 w = GpuFloat32Vector3.Normalize(origin - lookAt);
            GpuFloat32Vector3 u = GpuFloat32Vector3.Normalize(GpuFloat32Vector3.Cross(up, w));
            GpuFloat32Vector3 v = GpuFloat32Vector3.Cross(w, u);

            GpuFloat32Vector3 horizontal = u * viewportWidth * focusDist;
            GpuFloat32Vector3 vertical = v * viewportHeight * focusDist;
            GpuFloat32Vector3 lowerLeftCorner = orthographic 
                ? origin - horizontal * 0.5f - vertical * 0.5f 
                : origin - horizontal * 0.5f - vertical * 0.5f - w * focusDist;

            return new GpuCamera
            {
                Origin = origin,
                U = u,
                V = v,
                W = w,
                Horizontal = horizontal,
                Vertical = vertical,
                LowerLeftCorner = lowerLeftCorner,
                LensRadius = lensRadius,
                Orthographic = orthographic ? -1 : 0
            };
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint WangHash(uint seed)
        {
            seed = (seed ^ 61) ^ (seed >> 16);
            seed *= 9;
            seed = seed ^ (seed >> 4);
            seed *= 0x27d4eb2d;
            seed = seed ^ (seed >> 15);
            return seed;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuRay GetCameraRay(GpuCamera camera, float u, float v, ref uint rngState)
        {
            if (camera.Orthographic != 0)
            {
                GpuFloat32Vector3 origin = camera.LowerLeftCorner + camera.Horizontal * u + camera.Vertical * v;
                return new GpuRay(origin, -camera.W);
            }
            else
            {
                GpuFloat32Vector3 rd = RandomInUnitDisk(ref rngState) * camera.LensRadius;
                GpuFloat32Vector3 offset = camera.U * rd.X + camera.V * rd.Y;
                GpuFloat32Vector3 origin = camera.Origin + offset;
                GpuFloat32Vector3 direction = GpuFloat32Vector3.Normalize(
                    camera.LowerLeftCorner + camera.Horizontal * u + camera.Vertical * v - origin
                );
                return new GpuRay(origin, direction);
            }
        }
        
        public static float NextFloat(ref uint seed)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed & 0x7FFFFFFF) / 2147483648.0f;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 RandomInUnitDisk(ref uint state)
        {
            float r = GpuFloat32.Sqrt(NextFloat(ref state));
            float theta = 2.0f * 3.14159265f * NextFloat(ref state);
            return new GpuFloat32Vector3(r * GpuFloat32.Cos(theta), r * GpuFloat32.Sin(theta), 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 RandomUnitVector(ref uint state)
        {
            float z = NextFloat(ref state) * 2.0f - 1.0f;
            float phi = 2.0f * 3.14159265f * NextFloat(ref state);
            float r = GpuFloat32.Sqrt(GpuFloat32.Max(0.0f, 1.0f - z * z));
            return new GpuFloat32Vector3(r * GpuFloat32.Cos(phi), r * GpuFloat32.Sin(phi), z);
        }
        
    }
}