// ============================================================================
// File: ILGPU_CPU_Comparison.cs
// Description: 
//   Benchmarks ILGPU GPU kernels against equivalent CPU computations using
//   the GpuMath types from the GeometricAlgebraFulcrumLib library.
//   Tests include vector operations, matrix transformations, quaternion
//   rotations, and plane distance calculations.
// 
// Requirements:
//   - ILGPU NuGet package (>= 1.5.0)
//   - Reference to your GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
//   - .NET 6.0+ (for Stopwatch and DefaultInterpolatedStringHandler)
// ============================================================================

using ILGPU;
using ILGPU.Runtime;
using ILGPU.Runtime.Cuda;
using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    public static class Samples1
    {
        // ---------- Configuration ----------
        private const int ElementCount = 1_000_000;  // number of elements per test
        private const int WarmupIterations = 3;       // warmup runs to JIT-compile kernels
        private const int MeasurementIterations = 5;  // actual timing runs

        // ---------- Main Entry Point ----------
        public static void Example1()
        {
            Console.WriteLine("=== ILGPU vs CPU Performance Comparison ===");
            Console.WriteLine($"Element count: {ElementCount:N0}");
            Console.WriteLine($"Warmup iterations: {WarmupIterations}, measurement iterations: {MeasurementIterations}\n");

            // Use the default accelerator (CUDA if available, otherwise CPU).
            using var context = Context.Create(builder =>
            {
                builder.Cuda(); // Add OpenCL() if using AMD
                builder.Optimize(OptimizationLevel.O2);
            });

            // Force CUDA, do not fall back to CPU silently
            var device = context.GetCudaDevices()[0];
            if (device == null)
            {
                Console.WriteLine("ERROR: No CUDA GPU found.");
                return;
            }

            using var accelerator = device.CreateAccelerator(context);
            Console.WriteLine($"Using accelerator: {accelerator.Name}");

            // Run all benchmarks
            RunBenchmark("Vector Addition",
                () => VectorAddCpu(),
                () => VectorAddGpu(accelerator));

            RunBenchmark("Vector Dot Product",
                () => VectorDotCpu(),
                () => VectorDotGpu(accelerator));

            RunBenchmark("Matrix-Vector Transform (4x4)",
                () => MatrixTransformCpu(),
                () => MatrixTransformGpu(accelerator));

            RunBenchmark("Quaternion Rotation",
                () => QuaternionRotateCpu(),
                () => QuaternionRotateGpu(accelerator));

            RunBenchmark("Plane Distance",
                () => PlaneDistanceCpu(),
                () => PlaneDistanceGpu(accelerator));

            RunBenchmark("Composite Transform (Matrix + Quaternion)",
                () => CompositeTransformCpu(),
                () => CompositeTransformGpu(accelerator));

            Console.WriteLine("\nAll benchmarks completed.");
        }

        // ---------- Benchmark Runner ----------
        private static void RunBenchmark(string name, Action cpuAction, Action gpuAction)
        {
            Console.WriteLine($"\n--- {name} ---");

            // Warmup
            for (int i = 0; i < WarmupIterations; i++)
            {
                cpuAction();
                gpuAction();
            }

            // Measure CPU
            var cpuTimes = new List<long>();
            for (int i = 0; i < MeasurementIterations; i++)
            {
                var sw = Stopwatch.StartNew();
                cpuAction();
                sw.Stop();
                cpuTimes.Add(sw.ElapsedMilliseconds);
            }
            double cpuAvg = cpuTimes.Average();

            // Measure GPU
            var gpuTimes = new List<long>();
            for (int i = 0; i < MeasurementIterations; i++)
            {
                var sw = Stopwatch.StartNew();
                gpuAction();
                sw.Stop();
                gpuTimes.Add(sw.ElapsedMilliseconds);
            }
            double gpuAvg = gpuTimes.Average();

            Console.WriteLine($"CPU avg: {cpuAvg:F2} ms");
            Console.WriteLine($"GPU avg: {gpuAvg:F2} ms");
            Console.WriteLine($"Speedup: {cpuAvg / gpuAvg:F2}x");
        }

        // ---------- Test 1: Vector Addition ----------
        private static void VectorAddCpu()
        {
            var a = new GpuFloat32Vector3[ElementCount];
            var b = new GpuFloat32Vector3[ElementCount];
            var result = new GpuFloat32Vector3[ElementCount];
            
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                a[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
                b[i] = new GpuFloat32Vector3(f * 4, f * 5, f * 6);
            }
            for (int i = 0; i < ElementCount; i++)
            {
                result[i] = a[i] + b[i];
            }
        }

        private static void VectorAddGpu(Accelerator acc)
        {
            var a = new GpuFloat32Vector3[ElementCount];
            var b = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                a[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
                b[i] = new GpuFloat32Vector3(f * 4, f * 5, f * 6);
            }

            using var aBuffer = acc.Allocate1D(a);
            using var bBuffer = acc.Allocate1D(b);
            using var resultBuffer = acc.Allocate1D<GpuFloat32Vector3>(ElementCount);

            // FIXED: Added Index1D and used LoadAutoGroupedStreamKernel
            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D, 
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>>(VectorAddKernel);

            kernel(ElementCount, aBuffer.View, bBuffer.View, resultBuffer.View);
            acc.Synchronize();
            var result = resultBuffer.GetAsArray1D();
        }

        private static void VectorAddKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> a,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> b,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result)
        {
            result[index] = a[index] + b[index];
        }

        // ---------- Test 2: Vector Dot Product ----------
        private static void VectorDotCpu()
        {
            var a = new GpuFloat32Vector3[ElementCount];
            var b = new GpuFloat32Vector3[ElementCount];
            var results = new float[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                a[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
                b[i] = new GpuFloat32Vector3(f * 4, f * 5, f * 6);
            }
            for (int i = 0; i < ElementCount; i++)
            {
                results[i] = GpuFloat32Vector3.Dot(a[i], b[i]);
            }
        }

        private static void VectorDotGpu(Accelerator acc)
        {
            var a = new GpuFloat32Vector3[ElementCount];
            var b = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                a[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
                b[i] = new GpuFloat32Vector3(f * 4, f * 5, f * 6);
            }

            using var aBuffer = acc.Allocate1D(a);
            using var bBuffer = acc.Allocate1D(b);
            using var resultBuffer = acc.Allocate1D<float>(ElementCount);

            // FIXED: Added Index1D and used LoadAutoGroupedStreamKernel
            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D, 
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<float, Stride1D.Dense>>(VectorDotKernel);
                
            kernel(ElementCount, aBuffer.View, bBuffer.View, resultBuffer.View);
            acc.Synchronize();
        }

        private static void VectorDotKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> a,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> b,
            ArrayView1D<float, Stride1D.Dense> result)
        {
            result[index] = GpuFloat32Vector3.Dot(a[index], b[index]);
        }

        // ---------- Test 3: Matrix-Vector Transform (4x4) ----------
        private static void MatrixTransformCpu()
        {
            var points = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                points[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var rotation = GpuQuaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f);
            var matrix = GpuMatrix4X4.CreateFromQuaternion(rotation);
            matrix = GpuMatrix4X4.CreateScale(2.0f) * matrix;
            matrix = GpuMatrix4X4.CreateTranslation(new GpuFloat32Vector3(1, 2, 3)) * matrix;

            var transformed = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                transformed[i] = GpuMatrix4X4.TransformPoint(matrix, points[i]);
            }
        }

        private static void MatrixTransformGpu(Accelerator acc)
        {
            var points = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                points[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var rotation = GpuQuaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f);
            var matrix = GpuMatrix4X4.CreateFromQuaternion(rotation);
            matrix = GpuMatrix4X4.CreateScale(2.0f) * matrix;
            matrix = GpuMatrix4X4.CreateTranslation(new GpuFloat32Vector3(1, 2, 3)) * matrix;

            using var pointsBuffer = acc.Allocate1D(points);
            using var resultBuffer = acc.Allocate1D<GpuFloat32Vector3>(ElementCount);

            // FIXED: Added Index1D and used LoadAutoGroupedStreamKernel
            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D, 
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                GpuMatrix4X4>(MatrixTransformKernel);
                
            kernel(ElementCount, pointsBuffer.View, resultBuffer.View, matrix);
            acc.Synchronize();
        }

        private static void MatrixTransformKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> points,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result,
            GpuMatrix4X4 matrix)
        {
            result[index] = GpuMatrix4X4.TransformPoint(matrix, points[index]);
        }

        // ---------- Test 4: Quaternion Rotation ----------
        private static void QuaternionRotateCpu()
        {
            var vectors = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                vectors[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var quat = GpuQuaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f);
            var rotated = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                rotated[i] = GpuQuaternion.Transform(vectors[i], quat);
            }
        }

        private static void QuaternionRotateGpu(Accelerator acc)
        {
            var vectors = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                vectors[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var quat = GpuQuaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f);

            using var vectorsBuffer = acc.Allocate1D(vectors);
            using var resultBuffer = acc.Allocate1D<GpuFloat32Vector3>(ElementCount);

            // FIXED: Added Index1D and used LoadAutoGroupedStreamKernel
            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D, 
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                GpuQuaternion>(QuaternionRotateKernel);
                
            kernel(ElementCount, vectorsBuffer.View, resultBuffer.View, quat);
            acc.Synchronize();
        }

        private static void QuaternionRotateKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> vectors,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result,
            GpuQuaternion quat)
        {
            result[index] = GpuQuaternion.Transform(vectors[index], quat);
        }

        // ---------- Test 5: Plane Distance ----------
        private static void PlaneDistanceCpu()
        {
            var points = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                points[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var plane = new GpuPlane(new GpuFloat32Vector3(1, 2, 3).Normalize(), 5.0f);
            var distances = new float[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                distances[i] = plane.GetSignedDistance(points[i]);
            }
        }

        private static void PlaneDistanceGpu(Accelerator acc)
        {
            var points = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                points[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var plane = new GpuPlane(new GpuFloat32Vector3(1, 2, 3).Normalize(), 5.0f);

            using var pointsBuffer = acc.Allocate1D(points);
            using var resultBuffer = acc.Allocate1D<float>(ElementCount);

            // FIXED: Added Index1D and used LoadAutoGroupedStreamKernel
            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D, 
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<float, Stride1D.Dense>,
                GpuPlane>(PlaneDistanceKernel);
                
            kernel(ElementCount, pointsBuffer.View, resultBuffer.View, plane);
            acc.Synchronize();
        }

        private static void PlaneDistanceKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> points,
            ArrayView1D<float, Stride1D.Dense> distances,
            GpuPlane plane)
        {
            distances[index] = plane.GetSignedDistance(points[index]);
        }

        // ---------- Test 6: Composite Transform (Matrix + Quaternion) ----------
        private static void CompositeTransformCpu()
        {
            var points = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                points[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var quat = GpuQuaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f);
            var matrix = GpuMatrix4X4.CreateFromQuaternion(quat) *
                         GpuMatrix4X4.CreateScale(2.0f) *
                         GpuMatrix4X4.CreateTranslation(new GpuFloat32Vector3(1, 2, 3));

            var results = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                var p = GpuMatrix4X4.TransformPoint(matrix, points[i]);
                results[i] = GpuQuaternion.Transform(p, quat);
            }
        }

        private static void CompositeTransformGpu(Accelerator acc)
        {
            var points = new GpuFloat32Vector3[ElementCount];
            for (int i = 0; i < ElementCount; i++)
            {
                float f = i * 0.001f;
                points[i] = new GpuFloat32Vector3(f, f * 2, f * 3);
            }

            var quat = GpuQuaternion.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f);
            var matrix = GpuMatrix4X4.CreateFromQuaternion(quat) *
                         GpuMatrix4X4.CreateScale(2.0f) *
                         GpuMatrix4X4.CreateTranslation(new GpuFloat32Vector3(1, 2, 3));

            using var pointsBuffer = acc.Allocate1D(points);
            using var resultBuffer = acc.Allocate1D<GpuFloat32Vector3>(ElementCount);

            // FIXED: Added Index1D and used LoadAutoGroupedStreamKernel
            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D, 
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                GpuMatrix4X4,
                GpuQuaternion>(CompositeTransformKernel);
                
            kernel(ElementCount, pointsBuffer.View, resultBuffer.View, matrix, quat);
            acc.Synchronize();
        }

        private static void CompositeTransformKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> points,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result,
            GpuMatrix4X4 matrix,
            GpuQuaternion quat)
        {
            var p = GpuMatrix4X4.TransformPoint(matrix, points[index]);
            result[index] = GpuQuaternion.Transform(p, quat);
        }
    }
}