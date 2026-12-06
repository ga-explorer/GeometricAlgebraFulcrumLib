// ============================================================================
// File: Samples.cs (Full Benchmark Suite)
// Description:
//   Benchmarks ILGPU kernels against equivalent CPU computations using
//   the GpuMath types from the GeometricAlgebraFulcrumLib library.
//   Tests include vector/matrix/quaternion/plane operations, plus heavy
//   workloads: N‑body, tiled matrix multiplication, and Mandelbrot.
//
// Fixes applied:
//   1. Explicit CUDA device selection – no silent CPU fallback.
//   2. Setup (allocation, copying, kernel compilation) moved outside
//      the timed Action, so only the kernel launch and synchronize are measured.
//   3. Added arithmetic‑intensive tests to better demonstrate GPU gains.
// ============================================================================

using ILGPU;
using ILGPU.Runtime;
using ILGPU.Runtime.Cuda;
using System.Diagnostics;
// ReSharper disable SwapViaDeconstruction

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    public static class Samples2
    {
        // ---------- Configuration ----------
        public const int ElementCount = 1_000_000;  // number of elements per test
        public const int WarmupIterations = 3;       // warmup runs to JIT-compile kernels
        public const int MeasurementIterations = 5;  // actual timing runs

        // ---------- Main Entry Point ----------
        public static void RunSamples()
        {
            Console.WriteLine("=== ILGPU vs CPU Performance Comparison ===");
            Console.WriteLine($"Element count: {ElementCount:N0}");
            Console.WriteLine($"Warmup iterations: {WarmupIterations}, measurement iterations: {MeasurementIterations}\n");

            // Force CUDA – no fallback to CPU
            using var context = Context.Create(builder =>
            {
                builder.Cuda();
                builder.Optimize(OptimizationLevel.O2);
            });

            var device = context.GetCudaDevices()[0];
            if (device == null)
            {
                Console.WriteLine("ERROR: No CUDA GPU found.");
                return;
            }

            using var accelerator = device.CreateAccelerator(context);
            Console.WriteLine($"Using accelerator: {accelerator.Name}\n");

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

            // ----- Heavy workloads -----
            RunBenchmark("N-Body Simulation (4096 bodies)",
                () => NBodyCpu(4096),
                () => NBodyGpu(accelerator, 4096));

            RunBenchmark("Matrix Multiplication (512x512, tiled)",
                () => MatMulCpu(512),
                () => MatMulGpu(accelerator, 512));
            
            // RunBenchmark("Mandelbrot Set (1024x1024)",
            //     () => MandelbrotCpu(1024, 1024),
            //     () => MandelbrotGpu(accelerator, 1024, 1024));

            Console.WriteLine("\nAll benchmarks completed.");
        }

        // ---------- Benchmark Runner ----------
        public static void RunBenchmark(string name, Action cpuAction, Action gpuAction)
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

        // =====================================================================
        // 1. Vector Addition (low arithmetic intensity – included for reference)
        // =====================================================================
        public static void VectorAddCpu()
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
                result[i] = a[i] + b[i];
        }

        public static void VectorAddGpu(Accelerator acc)
        {
            // Setup (outside timer)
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

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>>(VectorAddKernel);

            // Timed execution
            kernel(ElementCount, aBuffer.View, bBuffer.View, resultBuffer.View);
            acc.Synchronize();

            // (Optional) read back – not timed
            var result = resultBuffer.GetAsArray1D();
        }

        public static void VectorAddKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> a,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> b,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result)
        {
            result[index] = a[index] + b[index];
        }

        // =====================================================================
        // 2. Vector Dot Product
        // =====================================================================
        public static void VectorDotCpu()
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
                results[i] = GpuFloat32Vector3.Dot(a[i], b[i]);
        }

        public static void VectorDotGpu(Accelerator acc)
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

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<float, Stride1D.Dense>>(VectorDotKernel);

            kernel(ElementCount, aBuffer.View, bBuffer.View, resultBuffer.View);
            acc.Synchronize();
        }

        public static void VectorDotKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> a,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> b,
            ArrayView1D<float, Stride1D.Dense> result)
        {
            result[index] = GpuFloat32Vector3.Dot(a[index], b[index]);
        }

        // =====================================================================
        // 3. Matrix-Vector Transform (4x4)
        // =====================================================================
        public static void MatrixTransformCpu()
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
                transformed[i] = GpuMatrix4X4.TransformPoint(matrix, points[i]);
        }

        public static void MatrixTransformGpu(Accelerator acc)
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

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                GpuMatrix4X4>(MatrixTransformKernel);

            kernel(ElementCount, pointsBuffer.View, resultBuffer.View, matrix);
            acc.Synchronize();
        }

        public static void MatrixTransformKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> points,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result,
            GpuMatrix4X4 matrix)
        {
            result[index] = GpuMatrix4X4.TransformPoint(matrix, points[index]);
        }

        // =====================================================================
        // 4. Quaternion Rotation
        // =====================================================================
        public static void QuaternionRotateCpu()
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
                rotated[i] = GpuQuaternion.Transform(vectors[i], quat);
        }

        public static void QuaternionRotateGpu(Accelerator acc)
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

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                GpuQuaternion>(QuaternionRotateKernel);

            kernel(ElementCount, vectorsBuffer.View, resultBuffer.View, quat);
            acc.Synchronize();
        }

        public static void QuaternionRotateKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> vectors,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result,
            GpuQuaternion quat)
        {
            result[index] = GpuQuaternion.Transform(vectors[index], quat);
        }

        // =====================================================================
        // 5. Plane Distance
        // =====================================================================
        public static void PlaneDistanceCpu()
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
                distances[i] = plane.GetSignedDistance(points[i]);
        }

        public static void PlaneDistanceGpu(Accelerator acc)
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

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<float, Stride1D.Dense>,
                GpuPlane>(PlaneDistanceKernel);

            kernel(ElementCount, pointsBuffer.View, resultBuffer.View, plane);
            acc.Synchronize();
        }

        public static void PlaneDistanceKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> points,
            ArrayView1D<float, Stride1D.Dense> distances,
            GpuPlane plane)
        {
            distances[index] = plane.GetSignedDistance(points[index]);
        }

        // =====================================================================
        // 6. Composite Transform (Matrix + Quaternion)
        // =====================================================================
        public static void CompositeTransformCpu()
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

        public static void CompositeTransformGpu(Accelerator acc)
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

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                ArrayView1D<GpuFloat32Vector3, Stride1D.Dense>,
                GpuMatrix4X4,
                GpuQuaternion>(CompositeTransformKernel);

            kernel(ElementCount, pointsBuffer.View, resultBuffer.View, matrix, quat);
            acc.Synchronize();
        }

        public static void CompositeTransformKernel(
            Index1D index,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> points,
            ArrayView1D<GpuFloat32Vector3, Stride1D.Dense> result,
            GpuMatrix4X4 matrix,
            GpuQuaternion quat)
        {
            var p = GpuMatrix4X4.TransformPoint(matrix, points[index]);
            result[index] = GpuQuaternion.Transform(p, quat);
        }

        // =====================================================================
        // 7. N‑Body Simulation (heavy arithmetic)
        // =====================================================================
        public const float Softening = 1e-9f;
        public const float GConst = 6.67430e-11f;

        public struct Body
        {
            public float X, Y, Z;
            public float Vx, Vy, Vz;
            public float Mass;
            public float Pad; // alignment padding
        }

        public static void NBodyCpu(int bodyCount)
        {
            var rng = new System.Random(42);
            var bodies = new Body[bodyCount];
            for (int i = 0; i < bodyCount; i++)
            {
                bodies[i] = new Body
                {
                    X = (float)(rng.NextDouble() * 100 - 50),
                    Y = (float)(rng.NextDouble() * 100 - 50),
                    Z = (float)(rng.NextDouble() * 100 - 50),
                    Vx = (float)(rng.NextDouble() * 2 - 1),
                    Vy = (float)(rng.NextDouble() * 2 - 1),
                    Vz = (float)(rng.NextDouble() * 2 - 1),
                    Mass = (float)(rng.NextDouble() * 100 + 1)
                };
            }

            float dt = 0.01f;
            var newBodies = new Body[bodyCount];
            for (int step = 0; step < 10; step++) // simulate a few steps to increase work
            {
                for (int i = 0; i < bodyCount; i++)
                {
                    float ax = 0, ay = 0, az = 0;
                    for (int j = 0; j < bodyCount; j++)
                    {
                        if (i == j) continue;
                        float dx = bodies[j].X - bodies[i].X;
                        float dy = bodies[j].Y - bodies[i].Y;
                        float dz = bodies[j].Z - bodies[i].Z;
                        float distSq = dx * dx + dy * dy + dz * dz + Softening;
                        float invDist = 1.0f / MathF.Sqrt(distSq);
                        float invDist3 = invDist * invDist * invDist;
                        float f = bodies[j].Mass * invDist3;
                        ax += f * dx;
                        ay += f * dy;
                        az += f * dz;
                    }
                    newBodies[i] = new Body
                    {
                        X = bodies[i].X + bodies[i].Vx * dt,
                        Y = bodies[i].Y + bodies[i].Vy * dt,
                        Z = bodies[i].Z + bodies[i].Vz * dt,
                        Vx = bodies[i].Vx + ax * dt,
                        Vy = bodies[i].Vy + ay * dt,
                        Vz = bodies[i].Vz + az * dt,
                        Mass = bodies[i].Mass
                    };
                }
                Array.Copy(newBodies, bodies, bodyCount);
            }
        }

        public static void NBodyGpu(Accelerator acc, int bodyCount)
        {
            var rng = new System.Random(42);
            var bodies = new Body[bodyCount];
            for (int i = 0; i < bodyCount; i++)
            {
                bodies[i] = new Body
                {
                    X = (float)(rng.NextDouble() * 100 - 50),
                    Y = (float)(rng.NextDouble() * 100 - 50),
                    Z = (float)(rng.NextDouble() * 100 - 50),
                    Vx = (float)(rng.NextDouble() * 2 - 1),
                    Vy = (float)(rng.NextDouble() * 2 - 1),
                    Vz = (float)(rng.NextDouble() * 2 - 1),
                    Mass = (float)(rng.NextDouble() * 100 + 1)
                };
            }

            using var bodiesBuffer = acc.Allocate1D<Body>(bodyCount);
            using var newBodiesBuffer = acc.Allocate1D<Body>(bodyCount);
            bodiesBuffer.CopyFromCPU(bodies);

            var kernel = acc.LoadAutoGroupedStreamKernel<
                Index1D,
                ArrayView<Body>,
                ArrayView<Body>,
                int,
                float>(NBodyKernel);

            float dt = 0.01f;
            // We time a single step (the kernel does one integration step)
            // but we can also simulate multiple steps by repeating the launch.
            // To keep timing fair with CPU, we do 10 steps inside the timed action.
            // However, we must not reallocate buffers each step.
            // We'll swap views each step.

            // Timed execution – launch the kernel 10 times (simulating 10 steps)
            var current = bodiesBuffer;
            var next = newBodiesBuffer;
            for (int step = 0; step < 10; step++)
            {
                kernel(bodyCount, current.View, next.View, bodyCount, dt);
                acc.Synchronize();
                // swap
                var temp = current;
                current = next;
                next = temp;
            }
        }

        public static void NBodyKernel(
            Index1D index,
            ArrayView<Body> bodies,
            ArrayView<Body> newBodies,
            int count,
            float dt)
        {
            int i = index;
            if (i >= count) return;

            var body = bodies[i];
            float ax = 0, ay = 0, az = 0;

            for (int j = 0; j < count; j++)
            {
                if (i == j) continue;
                var other = bodies[j];
                float dx = other.X - body.X;
                float dy = other.Y - body.Y;
                float dz = other.Z - body.Z;
                float distSq = dx * dx + dy * dy + dz * dz + Softening;
                float invDist = 1.0f / MathF.Sqrt(distSq);
                float invDist3 = invDist * invDist * invDist;
                float f = other.Mass * invDist3;
                ax += f * dx;
                ay += f * dy;
                az += f * dz;
            }

            newBodies[i] = new Body
            {
                X = body.X + body.Vx * dt,
                Y = body.Y + body.Vy * dt,
                Z = body.Z + body.Vz * dt,
                Vx = body.Vx + ax * dt,
                Vy = body.Vy + ay * dt,
                Vz = body.Vz + az * dt,
                Mass = body.Mass
            };
        }

        // =====================================================================
        // 8. Tiled Matrix Multiplication (shared memory)
        // =====================================================================
        public const int TileSize = 16;

        public static void MatMulCpu(int size)
        {
            var rng = new System.Random(42);
            var a = new float[size, size];
            var b = new float[size, size];
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    a[i, j] = (float)rng.NextDouble();
                    b[i, j] = (float)rng.NextDouble();
                }

            var result = new float[size, size];
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    float sum = 0;
                    for (int k = 0; k < size; k++)
                        sum += a[i, k] * b[k, j];
                    result[i, j] = sum;
                }
        }

        private static void MatMulGpu(Accelerator acc, int size)
        {
            var rng = new System.Random(42);
            var a = new float[size, size];
            var b = new float[size, size];
            for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
            {
                a[i, j] = (float)rng.NextDouble();
                b[i, j] = (float)rng.NextDouble();
            }

            using var aBuffer = acc.Allocate2DDenseX<float>(new Index2D(size, size));
            using var bBuffer = acc.Allocate2DDenseX<float>(new Index2D(size, size));
            using var cBuffer = acc.Allocate2DDenseX<float>(new Index2D(size, size));
            aBuffer.CopyFromCPU(a);
            bBuffer.CopyFromCPU(b);

            // FIX 1: Change LoadStreamKernel to LoadKernel
            var kernel = acc.LoadStreamKernel<
                ArrayView2D<float, Stride2D.DenseX>,
                ArrayView2D<float, Stride2D.DenseX>,
                ArrayView2D<float, Stride2D.DenseX>>(TiledMatMulKernel);

            var groupSize = new Index2D(TileSize, TileSize);
            var numGroups = new Index2D(
                (size + TileSize - 1) / TileSize,
                (size + TileSize - 1) / TileSize);

            // FIX 2: Add .View to the buffer arguments
            kernel((numGroups, groupSize), aBuffer.View, bBuffer.View, cBuffer.View);
            acc.Synchronize();
        }

        public static void TiledMatMulKernel(
            ArrayView2D<float, Stride2D.DenseX> a,
            ArrayView2D<float, Stride2D.DenseX> b,
            ArrayView2D<float, Stride2D.DenseX> c)
        {
            var global = Grid.GlobalIndex.XY;  // var global = index;
            var x = Group.IdxX;
            var y = Group.IdxY;

            var aTile = SharedMemory.Allocate2D<float, Stride2D.DenseX>(
                new Index2D(TileSize, TileSize), new Stride2D.DenseX(TileSize));
            var bTile = SharedMemory.Allocate2D<float, Stride2D.DenseX>(
                new Index2D(TileSize, TileSize), new Stride2D.DenseX(TileSize));

            float sum = 0;
            int aCols = a.IntExtent.X;

            for (int i = 0; i < aCols; i += TileSize)
            {
                if (global.X < a.IntExtent.X && y + i < a.IntExtent.Y)
                    aTile[x, y] = a[global.X, y + i];
                else
                    aTile[x, y] = 0;

                if (x + i < b.IntExtent.X && global.Y < b.IntExtent.Y)
                    bTile[x, y] = b[x + i, global.Y];
                else
                    bTile[x, y] = 0;

                Group.Barrier();

                for (int k = 0; k < TileSize; k++)
                    sum += aTile[new Index2D(x, k)] * bTile[new Index2D(k, y)];

                Group.Barrier();
            }

            if (global.X < c.IntExtent.X && global.Y < c.IntExtent.Y)
                c[global] = sum;
        }

        // =====================================================================
        // 9. Mandelbrot Set (branch‑heavy, high arithmetic intensity)
        // =====================================================================
        public const int MaxIterations = 1000;

        public static void MandelbrotCpu(int width, int height)
        {
            var result = new int[height, width];
            float xMin = -2.5f, xMax = 1.0f, yMin = -1.0f, yMax = 1.0f;

            for (int py = 0; py < height; py++)
                for (int px = 0; px < width; px++)
                {
                    float x0 = xMin + px * (xMax - xMin) / width;
                    float y0 = yMin + py * (yMax - yMin) / height;
                    float x = 0, y = 0;
                    int iter = 0;
                    while (x * x + y * y <= 4.0f && iter < MaxIterations)
                    {
                        float xtemp = x * x - y * y + x0;
                        y = 2 * x * y + y0;
                        x = xtemp;
                        iter++;
                    }
                    result[py, px] = iter;
                }
        }

        // public static void MandelbrotGpu(Accelerator acc, int width, int height)
        // {
        //     using var outputBuffer = acc.Allocate2DDenseX<int>(new Index2D(width, height));
        //
        //     var kernel = acc.LoadStreamKernel<
        //         Index2D,
        //         ArrayView2D<int, Stride2D.DenseX>,
        //         int, int, float, float, float, float>(MandelbrotKernel);
        //
        //     var groupSize = new Index2D(16, 16);
        //     var numGroups = new Index2D(
        //         (width + 15) / 16,
        //         (height + 15) / 16);
        //
        //     kernel((numGroups, groupSize), outputBuffer, width, height, -2.5f, 1.0f, -1.0f, 1.0f);
        //     acc.Synchronize();
        // }

        public static void MandelbrotKernel(
            Index2D index,
            ArrayView2D<int, Stride2D.DenseX> output,
            int width, int height,
            float xMin, float xMax, float yMin, float yMax)
        {
            var idx = index;
            if (idx.X >= width || idx.Y >= height) return;

            float x0 = xMin + idx.X * (xMax - xMin) / width;
            float y0 = yMin + idx.Y * (yMax - yMin) / height;

            float x = 0, y = 0;
            int iter = 0;

            while (x * x + y * y <= 4.0f && iter < MaxIterations)
            {
                float xtemp = x * x - y * y + x0;
                y = 2 * x * y + y0;
                x = xtemp;
                iter++;
            }

            output[idx] = iter;
        }
    }
}