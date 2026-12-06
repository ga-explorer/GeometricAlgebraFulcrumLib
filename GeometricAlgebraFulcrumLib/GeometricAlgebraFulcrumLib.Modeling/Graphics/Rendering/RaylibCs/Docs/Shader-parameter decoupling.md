I made the RaylibShaderWrapper wrapper class and its derived classes to abstract the Raylib_cs Shader struct into an IDisposable class with parametric set methods. I want to make it possible to use the same shader object with several materials but use different shader parameters per material. Give me the full design and production-ready code for the parts that need addition or modification in my code.

To solve this, we need to separate the **GPU Shader Resource** from the **CPU Parameter State**.

Because OpenGL (which Raylib uses under the hood) applies uniforms directly to the active shader program globally, any uniform you set on a `Shader` will remain for all subsequent draw calls using that shader until overwritten.

To use the *same* shader for *multiple* materials with *different* parameters, you need a **Material Instance / Parameter Set** pattern.

1. The **`RaylibShaderWrapper`** manages the GPU resource, caching the program ID and uniform locations.
2. A new **`RaylibMaterialParameterSet`** acts as a CPU-side cache for your material-specific variables.
3. Right before drawing a mesh with a specific material, you call `.Apply()` on the parameter set to upload its specific values to the GPU.

Here is the full design and production-ready code to modify and extend your existing setup.

### 1. The Core Shader Wrapper Modification

Modify your `RaylibShaderWrapper` to stop storing stateful parameter values. Instead, it should strictly handle the GPU lifecycle, location caching, and dispatching.

```csharp
using System;
using System.Collections.Generic;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// Manages the GPU shader resource and uniform location caching. 
/// Inherit from this to load specific shader programs.
/// </summary>
public class RaylibShaderWrapper : IDisposable
{
    public Shader Shader { get; private set; }
    
    // Cache locations to avoid native string lookups every frame
    private readonly Dictionary<string, int> _uniformLocations = new();

    public RaylibShaderWrapper(string vsFileName, string fsFileName)
    {
        Shader = Raylib.LoadShader(vsFileName, fsFileName);
    }

    /// <summary>
    /// Gets and caches the uniform location from the GPU.
    /// </summary>
    public int GetUniformLocation(string uniformName)
    {
        if (_uniformLocations.TryGetValue(uniformName, out int location))
            return location;

        location = Raylib.GetShaderLocation(Shader, uniformName);
        _uniformLocations[uniformName] = location;
        
        return location;
    }

    /// <summary>
    /// Creates a blank parameter set (Material) tied to this shader.
    /// </summary>
    public RaylibMaterialParameterSet CreateMaterial()
    {
        return new RaylibMaterialParameterSet(this);
    }

    public virtual void Dispose()
    {
        Raylib.UnloadShader(Shader);
        GC.SuppressFinalize(this);
    }
}

```

### 2. The Material Parameter Set (New Class)

This class acts as your **Material**. It stores the parametric data on the CPU without boxing or memory allocations. You will use this class to hold the unique data for each object.

```csharp
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// A CPU-side cache of uniform values. Represents a single "Material" instance 
/// that shares a common RaylibShaderWrapper.
/// </summary>
public class RaylibMaterialParameterSet
{
    public RaylibShaderWrapper BaseShader { get; }

    // Strongly-typed dictionaries to prevent boxing and GC allocation per frame
    private readonly Dictionary<int, float> _floats = new();
    private readonly Dictionary<int, int> _ints = new();
    private readonly Dictionary<int, Vector2> _vec2s = new();
    private readonly Dictionary<int, Vector3> _vec3s = new();
    private readonly Dictionary<int, Vector4> _vec4s = new();
    private readonly Dictionary<int, Texture2D> _textures = new();
    private readonly Dictionary<int, float[]> _floatArrays = new();

    public RaylibMaterialParameterSet(RaylibShaderWrapper baseShader)
    {
        BaseShader = baseShader;
    }

    // ========================================================================
    // Parametric Setters
    // ========================================================================

    public void SetValue(string uniformName, float value) => _floats[BaseShader.GetUniformLocation(uniformName)] = value;
    public void SetValue(string uniformName, int value) => _ints[BaseShader.GetUniformLocation(uniformName)] = value;
    public void SetValue(string uniformName, Vector2 value) => _vec2s[BaseShader.GetUniformLocation(uniformName)] = value;
    public void SetValue(string uniformName, Vector3 value) => _vec3s[BaseShader.GetUniformLocation(uniformName)] = value;
    public void SetValue(string uniformName, Vector4 value) => _vec4s[BaseShader.GetUniformLocation(uniformName)] = value;
    public void SetValue(string uniformName, Color color) => _vec4s[BaseShader.GetUniformLocation(uniformName)] = new Vector4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);
    public void SetTexture(string uniformName, Texture2D texture) => _textures[BaseShader.GetUniformLocation(uniformName)] = texture;
    public void SetValue(string uniformName, float[] values) => _floatArrays[BaseShader.GetUniformLocation(uniformName)] = values;

    // ========================================================================
    // Render Execution
    // ========================================================================

    /// <summary>
    /// Uploads all cached parameters to the GPU. 
    /// Call this IMMEDIATELY BEFORE drawing the model/mesh associated with this material.
    /// </summary>
    public unsafe void Apply()
    {
        Shader shader = BaseShader.Shader;

        foreach (var kvp in _floats)
        {
            float val = kvp.Value;
            Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Float);
        }

        foreach (var kvp in _ints)
        {
            int val = kvp.Value;
            Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Int);
        }

        foreach (var kvp in _vec2s)
        {
            Vector2 val = kvp.Value;
            Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Vec2);
        }

        foreach (var kvp in _vec3s)
        {
            Vector3 val = kvp.Value;
            Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Vec3);
        }

        foreach (var kvp in _vec4s)
        {
            Vector4 val = kvp.Value;
            Raylib.SetShaderValue(shader, kvp.Key, &val, ShaderUniformDataType.Vec4);
        }

        foreach (var kvp in _floatArrays)
        {
            fixed (float* ptr = kvp.Value)
            {
                Raylib.SetShaderValueV(shader, kvp.Key, ptr, ShaderUniformDataType.Float, kvp.Value.Length);
            }
        }

        foreach (var kvp in _textures)
        {
            Raylib.SetShaderValueTexture(shader, kvp.Key, kvp.Value);
        }
    }

    /// <summary>
    /// Binds the base shader to a Raylib Material struct, preparing it for DrawModel().
    /// </summary>
    public void AssignToRaylibMaterial(ref Material raylibMaterial)
    {
        raylibMaterial.Shader = BaseShader.Shader;
    }
}

```

### 3. Refactoring Your Derived Classes (Example)

Instead of hardcoding parametric setters on the `RaylibShaderWrapper`, you will now create derived Material Parameter Sets. This provides excellent compile-time safety and IntelliSense for your specific shaders.

```csharp
namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

// 1. The Shader Resource (Loaded ONCE)
public class StandardPbrShader : RaylibShaderWrapper
{
    public StandardPbrShader() : base("pbr.vs", "pbr.fs") 
    { 
        // Can optionally pre-cache locations here
        GetUniformLocation("albedoColor");
        GetUniformLocation("roughness");
    }
}

// 2. The Material Instance (Created MULTIPLE TIMES)
public class PbrMaterial : RaylibMaterialParameterSet
{
    public PbrMaterial(StandardPbrShader baseShader) : base(baseShader) { }

    public void SetAlbedo(Color color) => SetValue("albedoColor", color);
    public void SetRoughness(float roughness) => SetValue("roughness", roughness);
    public void SetMetallic(float metallic) => SetValue("metallic", metallic);
    public void SetAlbedoMap(Texture2D texture) => SetTexture("albedoMap", texture);
}

```

### 4. Production Usage Example

Here is how your rendering loop will look. It gracefully handles the exact same shader with entirely different visual outputs.

```csharp
// Initialization (Load once)
var pbrShader = new StandardPbrShader();

// Create Material A
var redPlasticMat = new PbrMaterial(pbrShader);
redPlasticMat.SetAlbedo(RaylibColorUtils.Red);
redPlasticMat.SetRoughness(0.2f);
redPlasticMat.AssignToRaylibMaterial(ref myModelA.Materials[0]);

// Create Material B
var roughGoldMat = new PbrMaterial(pbrShader);
roughGoldMat.SetAlbedo(RaylibColorUtils.Gold);
roughGoldMat.SetRoughness(0.8f);
roughGoldMat.AssignToRaylibMaterial(ref myModelB.Materials[0]);

// Render Loop
RaylibDraw.Begin();
RaylibCameraUtils.BeginDrawing(ref camera);

// Draw Model A
redPlasticMat.Apply(); // <--- Uploads Red + 0.2f to GPU
RaylibDraw3D.Model(myModelA, positionA, 1f, RaylibColorUtils.White);

// Draw Model B
roughGoldMat.Apply(); // <--- Overwrites uniform with Gold + 0.8f
RaylibDraw3D.Model(myModelB, positionB, 1f, RaylibColorUtils.White);

RaylibCameraUtils.EndDrawing(ref camera);
RaylibDraw.End();

```

---

Now that your shader properties are successfully decoupled from the GPU program itself, how are you planning to manage batching or sorting in your rendering pipeline to minimize expensive state changes when many materials share the same shader?

Whould this pattern be practically useful for performance, or should I usee a single shader per material even if the shaders have the same code but different parameters?

This decoupled pattern is highly critical for real-time graphics performance. Creating a separate shader program for every material instance—even when the source code is identical—is a major anti-pattern that will rapidly degrade your application's frame rate and load times.

Sharing a single shader resource across multiple material parameter sets is standard practice in production engines for three major reasons:

### 1. Shader Switches are Incredibly Expensive

Switching the active shader program on the GPU (which happens under the hood via `glUseProgram` in OpenGL/Raylib) is one of the heaviest state changes in graphics programming. When you swap shader programs, the GPU driver often has to flush its execution pipelines, discard instruction caches, and re-validate state pipeline bindings.

Conversely, updating uniform parameters via `SetShaderValue` only modifies data registers. It is orders of magnitude faster than a shader swap. By keeping the shader program bound and only swapping the uniform values between draw calls, you eliminate massive driver overhead.

### 2. Redundant GPU Memory and Compilation Bottlenecks

Every time you load or compile a shader, the graphics driver must compile the GLSL code, link the vertex and fragment stages, and allocate a distinct memory block in VRAM for the binary.

* If you have 500 distinct objects (e.g., different colored rocks, cars, or UI elements) using a unique shader instance each, your game's startup or loading times will crawl due to redundant compilation.
* It needlessly bloats the GPU driver's memory footprint with identical instruction sets.

### 3. It Enables State-Based Draw Sorting

With the decoupled pattern, you can implement **Render Queue Sorting**. Before rendering a frame, you can group all your meshes by their `BaseShader` ID.

1. Bind the shader **once**.
2. Loop through every material parameter set using that shader.
3. Call `.Apply()` to upload the unique parameters.
4. Draw the mesh.

If every material owned its own identical shader program, you could never group draw calls this way, forcing the GPU to thrash its state cache on every single object.

### When does this pattern change?

The only time you should split into separate shader programs is when the **actual code or rendering logic changes** (e.g., a PBR shader vs. a UI canvas shader vs. a water vertex-displacement shader). Even then, if you just want to toggle a feature (like adding a normal map), graphics programmers usually use preprocessor directives (`#define`) to compile a few variations of the shader, rather than a unique shader per material.

How many unique material instances and total objects do you anticipate rendering simultaneously in your scenes?
