using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 3D lighting shader that calculates real‑time shadows by comparing the current fragment's
/// depth against a pre‑rendered directional or spotlight depth map.
/// </summary>
public sealed class RaylibShadowmapShader : RaylibShader
{
    public const string VertexShader = @"
#version 330

// Instancing attribute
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
    // 1. Efficiently extract packed instance color
    vec4 instColor = vec4(instanceTransform[0].w, instanceTransform[1].w, instanceTransform[2].w, instanceTransform[3].w);
    
    // 2. Reconstruct clean affine matrix using optimized vector construction
    mat4 realTransform = mat4(
        vec4(instanceTransform[0].xyz, 0.0),
        vec4(instanceTransform[1].xyz, 0.0),
        vec4(instanceTransform[2].xyz, 0.0),
        vec4(instanceTransform[3].xyz, 1.0)
    );

    mat4 mvpi = mvp * realTransform;
    mat3 normalMatrix = transpose(inverse(mat3(realTransform)));
    
    fragPosition = vec3(realTransform * vec4(vertexPosition, 1.0));
    fragTexCoord = vertexTexCoord;
    
    // 3. Combine base vertex color with the unique instance color
    fragColor = vertexColor * instColor;
    fragNormal = normalize(normalMatrix * vertexNormal);
    
    gl_Position = mvpi * vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

// This shader is based on the basic lighting shader
// This only supports one light, which is directional, and it (of course) supports shadows

// Input vertex attributes (from vertex shader)
in vec3 fragPosition;
in vec2 fragTexCoord;
//in vec4 fragColor;
in vec3 fragNormal;

// Input uniform values
uniform sampler2D texture0;
uniform vec4 colDiffuse;

// Output fragment color
out vec4 finalColor;

// Input lighting values
uniform vec3 lightDir;
uniform vec4 lightColor;
uniform vec4 ambient;
uniform vec3 viewPos;

// Input shadowmapping values
uniform mat4 lightVP; // Light source view-projection matrix
uniform sampler2D shadowMap;

uniform int shadowMapResolution;

void main()
{
    // Texel color fetching from texture sampler
    vec4 texelColor = texture(texture0, fragTexCoord);
    vec3 lightDot = vec3(0.0);
    vec3 normal = normalize(fragNormal);
    vec3 viewD = normalize(viewPos - fragPosition);
    vec3 specular = vec3(0.0);

    vec3 l = -lightDir;

    float NdotL = max(dot(normal, l), 0.0);
    lightDot += lightColor.rgb*NdotL;

    float specCo = 0.0;
    if (NdotL > 0.0) specCo = pow(max(0.0, dot(viewD, reflect(-(l), normal))), 16.0); // 16 refers to shine
    specular += specCo;

    finalColor = (texelColor*((colDiffuse + vec4(specular, 1.0))*vec4(lightDot, 1.0)));

    // Shadow calculations
    vec4 fragPosLightSpace = lightVP*vec4(fragPosition, 1);
    fragPosLightSpace.xyz /= fragPosLightSpace.w; // Perform the perspective division
    fragPosLightSpace.xyz = (fragPosLightSpace.xyz + 1.0)/2.0; // Transform from [-1, 1] range to [0, 1] range
    vec2 sampleCoords = fragPosLightSpace.xy;
    float curDepth = fragPosLightSpace.z;

    // Slope-scale depth bias: depth biasing reduces ""shadow acne"" artifacts, where dark stripes appear all over the scene
    // The solution is adding a small bias to the depth
    // In this case, the bias is proportional to the slope of the surface, relative to the light
    float bias = max(0.0002*(1.0 - dot(normal, l)), 0.00002) + 0.00001;
    int shadowCounter = 0;
    const int numSamples = 9;

    // PCF (percentage-closer filtering) algorithm:
    // Instead of testing if just one point is closer to the current point,
    // we test the surrounding points as well
    // This blurs shadow edges, hiding aliasing artifacts
    vec2 texelSize = vec2(1.0/float(shadowMapResolution));
    for (int x = -1; x <= 1; x++)
    {
        for (int y = -1; y <= 1; y++)
        {
            float sampleDepth = texture(shadowMap, sampleCoords + texelSize*vec2(x, y)).r;
            if (curDepth - bias > sampleDepth) shadowCounter++;
        }
    }
    finalColor = mix(finalColor, vec4(0, 0, 0, 1), float(shadowCounter)/float(numSamples));

    // Add ambient lighting whether in shadow or not
    finalColor += texelColor*(ambient/10.0)*colDiffuse;

    // Gamma correction
    finalColor = pow(finalColor, vec4(1.0/2.2));
}
";

    
    public RaylibShadowmapShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("lightDir");
        GetUniformLocation("lightColor");
        GetUniformLocation("ambient");
        GetUniformLocation("viewPos");
        GetUniformLocation("lightVP");
        GetUniformLocation("shadowMap");
        GetUniformLocation("shadowMapResolution");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Shadowmap shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibShadowmapShader shader) : base(shader) { }

        /// <summary>
        /// Sets the direction of the light casting shadows.
        /// </summary>
        public ParameterSet SetLightDir(Vector3 lightDir)
        {
            SetValue("lightDir", lightDir);
            return this;
        }

        /// <summary>
        /// Sets the colour of the light (RGBA).
        /// </summary>
        public ParameterSet SetLightColor(Vector4 lightColor)
        {
            SetValue("lightColor", lightColor);
            return this;
        }

        /// <summary>
        /// Sets the global ambient colour (RGBA).
        /// </summary>
        public ParameterSet SetAmbient(Vector4 ambient)
        {
            SetValue("ambient", ambient);
            return this;
        }

        /// <summary>
        /// Sets the camera/view position for specular calculations.
        /// </summary>
        public ParameterSet SetViewPos(Vector3 viewPos)
        {
            SetValue("viewPos", viewPos);
            return this;
        }

        /// <summary>
        /// Sets the light view‑projection matrix used for shadow mapping.
        /// </summary>
        public ParameterSet SetLightVp(Matrix4x4 lightVp)
        {
            int location = BaseShader.GetUniformLocation("lightVP");
            Raylib.SetShaderValueMatrix(BaseShader.Shader, location, lightVp);
            return this;
        }

        /// <summary>
        /// Binds the shadow map depth texture.
        /// </summary>
        public ParameterSet SetShadowMap(Texture2D shadowMap)
        {
            SetTexture("shadowMap", shadowMap);
            return this;
        }

        /// <summary>
        /// Sets the resolution (width/height) of the shadow map for sampling.
        /// </summary>
        public ParameterSet SetShadowMapResolution(int resolution)
        {
            SetValue("shadowMapResolution", resolution);
            return this;
        }
    }
}