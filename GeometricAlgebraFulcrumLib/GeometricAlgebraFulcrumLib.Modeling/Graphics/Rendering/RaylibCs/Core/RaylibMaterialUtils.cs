using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core
{
    /// <summary>
    /// Safe C# wrapper for raylib material loading, management, and texture assignment.
    /// All methods map directly to the underlying Raylib API, using standard C# types
    /// (string, bool, ref struct) instead of unsafe pointers where possible.
    /// </summary>
    public static class RaylibMaterialUtils
    {
        // ========================================================================
        // Material Loading / Unloading
        // ========================================================================

        /// <summary>
        /// Load materials from a model file. Returns an array of loaded materials.
        /// The unmanaged memory allocated for the array is freed after copying.
        /// Each material must be unloaded individually using <see cref="Unload"/>.
        /// </summary>
        /// <param name="fileName">Path to the model file.</param>
        /// <returns>Array of Material structs.</returns>
        public static unsafe Material[] LoadFromFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return [];

            byte[] fileNameBytes = Encoding.UTF8.GetBytes(fileName + "\0");
            fixed (byte* ptr = fileNameBytes)
            {
                int count;
                Material* materials = Raylib.LoadMaterials((sbyte*)ptr, &count);
                if (materials == null || count == 0)
                    return [];

                Material[] result = new Material[count];
                for (int i = 0; i < count; i++)
                    result[i] = materials[i];

                // Free the unmanaged array memory (raylib uses malloc).
                // Raylib.MemFree is available in the binding.
                Raylib.MemFree(materials);
                return result;
            }
        }

        /// <summary>
        /// Load the default material (supports DIFFUSE, SPECULAR, NORMAL maps).
        /// </summary>
        public static Material LoadDefault()
        {
            return Raylib.LoadMaterialDefault();
        }

        /// <summary>
        /// Check if a material is valid (shader assigned, map textures loaded in GPU).
        /// </summary>
        public static bool IsValid(this Material material)
        {
            return Raylib.IsMaterialValid(material);
        }

        /// <summary>
        /// Unload a material from GPU memory (VRAM).
        /// </summary>
        public static void Unload(this Material material)
        {
            Raylib.UnloadMaterial(material);
        }

        // ========================================================================
        // Material Texture Assignment
        // ========================================================================

        /// <summary>
        /// Set a texture for a material map type (e.g., MAP_DIFFUSE, MAP_SPECULAR).
        /// </summary>
        /// <param name="material">Material reference to modify.</param>
        /// <param name="mapType">The material map index.</param>
        /// <param name="texture">The texture to assign.</param>
        public static unsafe ref Material SetTexture(this ref Material material, MaterialMapIndex mapType, Texture2D texture)
        {
            fixed (Material* ptr = &material)
            {
                Raylib.SetMaterialTexture(ptr, mapType, texture);
            }

            return ref material;
        }

        /// <summary>
        /// Set a texture for a material map type by value (creates a copy of the material).
        /// </summary>
        /// <param name="material">The material struct (copied).</param>
        /// <param name="mapType">The material map index.</param>
        /// <param name="texture">The texture to assign.</param>
        /// <returns>A new Material with the updated texture.</returns>
        public static unsafe Material GetCopyWithTexture(this Material material, MaterialMapIndex mapType, Texture2D texture)
        {
            Material copy = material;
            Raylib.SetMaterialTexture(&copy, mapType, texture);
            return copy;
        }
    }
}