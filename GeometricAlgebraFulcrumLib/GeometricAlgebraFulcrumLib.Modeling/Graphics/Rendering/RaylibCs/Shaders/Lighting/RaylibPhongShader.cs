using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 3D lighting shader that applies the Phong reflection model with ambient, diffuse and specular
/// components.
/// </summary>
public sealed class RaylibPhongShader : RaylibShader
{
    public const string VertexShader = @"
#version 330

// Instancing attribute (replaces uniform matModel)
in mat4 instanceTransform;

// Raylib standard attributes
in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexColor;

// Raylib standard uniform
uniform mat4 mvp;

out vec3 fragPosition;
out vec2 fragTexCoord;
out vec4 fragColor;
out vec3 fragNormal;

void main() {
    // 1. Efficiently extract packed instance color from the .w components
    vec4 instColor = vec4(instanceTransform[0].w, instanceTransform[1].w, instanceTransform[2].w, instanceTransform[3].w);
    
    // 2. Reconstruct a clean affine transformation matrix using optimized vector construction
    mat4 realTransform = mat4(
        vec4(instanceTransform[0].xyz, 0.0),
        vec4(instanceTransform[1].xyz, 0.0),
        vec4(instanceTransform[2].xyz, 0.0),
        vec4(instanceTransform[3].xyz, 1.0)
    );

    mat4 mvpi = mvp * realTransform;
    
    fragPosition = vec3(realTransform * vec4(vertexPosition, 1.0));
    fragTexCoord = vertexTexCoord;
    
    // 3. Combine base vertex color with the unique instance color
    fragColor = vertexColor * instColor;
    
    mat3 normalMatrix = transpose(inverse(mat3(realTransform)));
    fragNormal = normalize(normalMatrix * vertexNormal);
    
    gl_Position = mvpi * vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330
in vec3 fragPosition;
in vec2 fragTexCoord;
in vec3 fragNormal;
in vec4 fragColor;
uniform sampler2D texture0;
uniform vec4 colDiffuse;
uniform vec3 Ka; 
uniform vec3 Kd; 
uniform vec3 Ks; 
uniform float Kn; 
uniform vec3 lightPos;
uniform vec3 viewPos;
out vec4 finalColor;
void main()
{
    vec4 texelColor = texture(texture0, fragTexCoord);
    vec3 baseColor = texelColor.rgb * colDiffuse.rgb * fragColor.rgb;
    vec3 ambient = Ka * baseColor;
    vec3 normal = normalize(fragNormal);
    vec3 lightDir = normalize(lightPos - fragPosition);
    float diff = max(dot(normal, lightDir), 0.0);
    vec3 diffuse = Kd * diff * baseColor;
    vec3 viewDir = normalize(viewPos - fragPosition);
    vec3 halfDir = normalize(lightDir + viewDir);
    float spec = pow(max(dot(normal, halfDir), 0.0), Kn);
    vec3 specular = Ks * spec; 
    finalColor = vec4(ambient + diffuse + specular, texelColor.a * colDiffuse.a * fragColor.a);
}
";

    
    public RaylibPhongShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("Ka");
        GetUniformLocation("Kd");
        GetUniformLocation("Ks");
        GetUniformLocation("Kn");
        GetUniformLocation("lightPos");
        GetUniformLocation("viewPos");
    }

    
    public RaylibPhongMaterial CreateMaterial(Vector3 lightPos, float ka, float kd, float ks, float kn)
    {
        return new RaylibPhongMaterial(this)
        {
            Ka = new Vector3(ka),
            Kd = new Vector3(kd),
            Ks = new Vector3(ks),
            Kn = kn,
            LightPos = lightPos
        };
    }

    public RaylibPhongMaterial CreateMaterial(Vector3 lightPos, Vector3 ka, Vector3 kd, Vector3 ks, float kn)
    {
        return new RaylibPhongMaterial(this)
        {
            Ka = ka,
            Kd = kd,
            Ks = ks,
            Kn = kn,
            LightPos = lightPos
        };
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Phong shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibPhongShader shader) : base(shader) { }

        /// <summary>
        /// Sets the ambient reflection coefficient (Ka) as an RGB vector.
        /// </summary>
        public ParameterSet SetKa(Vector3 ka)
        {
            SetValue("Ka", ka);
            return this;
        }

        /// <summary>
        /// Sets the diffuse reflection coefficient (Kd) as an RGB vector.
        /// </summary>
        public ParameterSet SetKd(Vector3 kd)
        {
            SetValue("Kd", kd);
            return this;
        }

        /// <summary>
        /// Sets the specular reflection coefficient (Ks) as an RGB vector.
        /// </summary>
        public ParameterSet SetKs(Vector3 ks)
        {
            SetValue("Ks", ks);
            return this;
        }

        /// <summary>
        /// Sets the specular exponent (Kn) – higher values give sharper highlights.
        /// </summary>
        public ParameterSet SetKn(float kn)
        {
            SetValue("Kn", kn);
            return this;
        }

        /// <summary>
        /// Convenience method to set all Phong coefficients at once.
        /// </summary>
        public ParameterSet SetKValues(Vector3 ka, Vector3 kd, Vector3 ks, float kn)
        {
            SetValue("Ka", ka);
            SetValue("Kd", kd);
            SetValue("Ks", ks);
            SetValue("Kn", kn);
            return this;
        }

        /// <summary>
        /// Sets the position of the main light source.
        /// </summary>
        public ParameterSet SetLightPos(Vector3 lightPos)
        {
            SetValue("lightPos", lightPos);
            return this;
        }

        /// <summary>
        /// Sets the camera/view position for specular reflections.
        /// </summary>
        public ParameterSet SetViewPos(Vector3 viewPos)
        {
            SetValue("viewPos", viewPos);
            return this;
        }
    }
}