using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;
using ILGPU;
using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Kernels
{
    public static class GpuRenderKernel
    {

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 TraceRay(GpuRay ray, GpuSceneBufferViews scene, int maxDepth, int useBvh, ref uint rngState)
        {
            GpuFloat32Vector3 accumulatedColor = GpuFloat32Vector3.Zero;
            GpuFloat32Vector3 throughput = GpuFloat32Vector3.One;

            GpuRay currentRay = ray;
            bool lastBounceSpecular = true;

            for (int depth = 0; depth < maxDepth; depth++)
            {
                GpuRayHitRecord rec = default;
                rec.T = 1e10f;

                // Use BVH or linear scan
                if (GpuInt32.IsTrue(useBvh))
                    GpuIntersection.IntersectBvh(currentRay, scene, ref rec);
                else
                    GpuIntersection.IntersectLinear(currentRay, scene, ref rec);

                if (GpuInt32.IsFalse(rec.DidHit))
                {
                    accumulatedColor += throughput * SkyColor(currentRay.Direction);
                    break;
                }

                GpuMaterial mat = scene.Materials[rec.MaterialIndex];

                GpuFloat32Vector3 albedo = mat.Albedo;
                if (mat.AlbedoTexIndex >= 0)
                    albedo = GpuTextureSampler.SampleTexture(scene.TextureAtlas, scene.TextureInfos, mat.AlbedoTexIndex, rec.Uv);

                if (mat.Type == 3) // Emissive
                {
                    GpuFloat32Vector3 emission = mat.Emission;
                    if (mat.EmissionTexIndex >= 0)
                        emission *= GpuTextureSampler.SampleTexture(scene.TextureAtlas, scene.TextureInfos, mat.EmissionTexIndex, rec.Uv);

                    if (lastBounceSpecular)
                        accumulatedColor += throughput * emission;
                    break;
                }

                if (SampleBsdf(currentRay.Direction, rec, mat, ref rngState, out GpuFloat32Vector3 wi, out GpuFloat32Vector3 weight, out float pdf))
                {
                    // FIX: Only evaluate NEE for Lambertian (Type 0). 
                    // Metallic (Type 1) relies purely on specular sampling to prevent double counting and wrong BRDF application.
                    if (mat.Type == 0)
                    {
                        // FIX: Pass useBvh downstream so shadows respect the linear pipeline debugging flag.
                        GpuFloat32Vector3 directLight = SampleDirectLighting(rec, scene, mat, useBvh, ref rngState);
                        accumulatedColor += throughput * directLight;
                    }

                    throughput *= weight;
                    currentRay = new GpuRay(rec.Point + rec.Normal * 0.001f, wi);
                    lastBounceSpecular = (mat.Type == 1 || mat.Type == 2);
                }
                else
                {
                    break;
                }

                if (depth > 3)
                {
                    float p = GpuFloat32.Min(1.0f, GpuFloat32.Max(throughput.X, GpuFloat32.Max(throughput.Y, throughput.Z)));

                    // FIX: Added a <= 0.0f guard to prevent division by zero which causes NaN pixel propagation.
                    if (p <= 0.0f || GpuCamera.NextFloat(ref rngState) > p)
                        break;

                    throughput /= p;
                }
            }

            return accumulatedColor;
        }

        public static void MainRenderKernel(Index2D index, ArrayView<GpuFloat32Vector3> frameBuffer, GpuSceneBufferViews scene, GpuRenderParameters lp)
        {
            int x = index.X;
            int y = index.Y;
            if (x >= lp.Width || y >= lp.Height) return;

            uint initialSeed = (uint)((y * lp.Width + x) ^ (lp.FrameIndex * 71307));
            uint rngState = GpuCamera.WangHash(initialSeed);

            GpuFloat32Vector3 accumulatedColor = GpuFloat32Vector3.Zero;

            for (int s = 0; s < lp.SamplesPerPixel; s++)
            {
                float u = (x + GpuCamera.NextFloat(ref rngState)) / lp.Width;
                float v = (y + GpuCamera.NextFloat(ref rngState)) / lp.Height;

                GpuRay ray = GpuCamera.GetCameraRay(lp.Camera, u, v, ref rngState);
                accumulatedColor += TraceRay(ray, scene, lp.MaxDepth, lp.UseBvh, ref rngState);
            }

            accumulatedColor /= lp.SamplesPerPixel;
            
            // FIX: Clamp color to zero before applying gamma correction to prevent NaN poisoning
            accumulatedColor = GpuFloat32Vector3.Max(accumulatedColor, GpuFloat32Vector3.Zero);
            
            accumulatedColor = new GpuFloat32Vector3(
                GpuFloat32.Power(accumulatedColor.X, 1.0f / 2.2f),
                GpuFloat32.Power(accumulatedColor.Y, 1.0f / 2.2f),
                GpuFloat32.Power(accumulatedColor.Z, 1.0f / 2.2f)
            );

            int pixelIdx = y * lp.Width + x;
            frameBuffer[pixelIdx] = accumulatedColor;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 SkyColor(GpuFloat32Vector3 d)
        {
            float t = 0.5f * (d.Y + 1.0f);
            return new GpuFloat32Vector3(1.0f) * (1.0f - t) + new GpuFloat32Vector3(0.5f, 0.7f, 1.0f) * t;
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool SampleBsdf(
            GpuFloat32Vector3 incident, // FIX: Changed from 'wo' (pointing away) to 'incident' (pointing in)
            GpuRayHitRecord hit, 
            GpuMaterial mat, 
            ref uint seed, 
            out GpuFloat32Vector3 wi, 
            out GpuFloat32Vector3 weight, 
            out float pdf)
        {
            wi = GpuFloat32Vector3.Zero;
            weight = GpuFloat32Vector3.Zero;
            pdf = 0.0f;

            if (mat.Type == 0) // Lambertian Diffuse
            {
                GpuFloat32Vector3 randomDir = GpuCamera.RandomUnitVector(ref seed);
                wi = GpuFloat32Vector3.Normalize(hit.Normal + randomDir);
                
                float cosTheta = GpuFloat32.Max(0.0f, GpuFloat32Vector3.Dot(wi, hit.Normal));
                pdf = cosTheta / 3.14159265f;
                weight = mat.Albedo;
                return true;
            }

            if (mat.Type == 1) // Rough Metallic
            {
                // FIX: Uses correct mathematical incident vector for reflection
                GpuFloat32Vector3 reflected = GpuFloat32Vector3.Normalize(incident - hit.Normal * 2.0f * GpuFloat32Vector3.Dot(incident, hit.Normal));
                GpuFloat32Vector3 randomDir = GpuCamera.RandomUnitVector(ref seed) * mat.Roughness;
                wi = GpuFloat32Vector3.Normalize(reflected + randomDir);
                
                if (GpuFloat32Vector3.Dot(wi, hit.Normal) > 0.0f)
                {
                    weight = mat.Albedo;
                    pdf = 1.0f;
                    return true;
                }
                return false;
            }

            if (mat.Type == 2) // Dielectric (Glass)
            {
                float refractionRatio = hit.IsFrontFace != 0 ? (1.0f / mat.IOR) : mat.IOR;
                
                // FIX: incident points inward, so -incident points outward (needed for cosTheta)
                float cosTheta = GpuFloat32.Min(GpuFloat32Vector3.Dot(-incident, hit.Normal), 1.0f);
                float sinTheta = GpuFloat32.Sqrt(1.0f - cosTheta * cosTheta);

                bool cannotRefract = refractionRatio * sinTheta > 1.0f;
                
                float r0 = (1.0f - refractionRatio) / (1.0f + refractionRatio);
                r0 = r0 * r0;
                float fresnel = r0 + (1.0f - r0) * GpuFloat32.Power(1.0f - cosTheta, 5.0f);

                if (cannotRefract || fresnel > GpuCamera.NextFloat(ref seed))
                {
                    // FIX: Standard reflection using incident vector
                    wi = GpuFloat32Vector3.Normalize(incident - hit.Normal * 2.0f * GpuFloat32Vector3.Dot(incident, hit.Normal));
                }
                else
                {
                    GpuFloat32Vector3 rOutPerp = (incident + hit.Normal * cosTheta) * refractionRatio;
                    GpuFloat32Vector3 rOutParallel = hit.Normal * -GpuFloat32.Sqrt(GpuFloat32.Abs(1.0f - GpuFloat32Vector3.Dot(rOutPerp, rOutPerp)));
                    wi = GpuFloat32Vector3.Normalize(rOutPerp + rOutParallel);
                }

                weight = GpuFloat32Vector3.One;
                pdf = 1.0f;
                return true;
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // FIX: Added 'int useBvh' to the method signature.
        public static GpuFloat32Vector3 SampleDirectLighting(GpuRayHitRecord hit, GpuSceneBufferViews scene, GpuMaterial mat, int useBvh, ref uint seed)
        {
            GpuFloat32Vector3 directLight = GpuFloat32Vector3.Zero;
            for (int i = 0; i < scene.Lights.Length; i++)
            {
                GpuLight light = scene.Lights[i];
                GpuFloat32Vector3 lightDir;
                float lightDist;

                if (light.Type == 0) // Point Light
                {
                    GpuFloat32Vector3 toLight = light.Position - hit.Point;
                    lightDist = GpuFloat32Vector3.Distance(light.Position, hit.Point);
                    lightDir = GpuFloat32Vector3.Normalize(toLight);
                }
                else // Directional Light
                {
                    lightDir = -light.Direction;
                    lightDist = 1e9f;
                }

                float cosTheta = GpuFloat32Vector3.Dot(hit.Normal, lightDir);
                if (cosTheta > 0.0f)
                {
                    GpuRay shadowRay = new GpuRay(hit.Point + hit.Normal * 0.001f, lightDir);
                    GpuRayHitRecord shadowRec = default;
                    shadowRec.T = lightDist - 0.002f;

                    // FIX: Respect the global UseBvh parameter so shadow rays don't blindly fail during linear testing.
                    if (GpuInt32.IsTrue(useBvh))
                        GpuIntersection.IntersectBvh(shadowRay, scene, ref shadowRec);
                    else
                        GpuIntersection.IntersectLinear(shadowRay, scene, ref shadowRec);

                    bool isOccluded = GpuInt32.IsTrue(shadowRec.DidHit);

                    if (isOccluded)
                    {
                        GpuMaterial shadowMat = scene.Materials[shadowRec.MaterialIndex];
                        if (shadowMat.Type == 3) // Ignore emissive objects blocking the analytical light
                        {
                            isOccluded = false;
                        }
                    }

                    if (!isOccluded)
                    {
                        float attenuation = 1.0f;
                        if (light.Type == 0)
                        {
                            attenuation = 1.0f / (lightDist * lightDist);
                        }

                        GpuFloat32Vector3 radiance = light.Color * light.Intensity * attenuation;
                        directLight += mat.Albedo * (cosTheta / 3.14159265f) * radiance;
                    }
                }
            }

            return directLight;
        }
    }
}