using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers
{
    /// <summary>
    /// Safe IDisposable wrapper for Raylib_cs.Font.
    /// Ensures the font atlas texture in VRAM is explicitly released.
    /// </summary>
    public record RaylibFont : IDisposable
    {
        #region Static Text Utility Methods

        /// <summary>
        /// Set vertical line spacing when drawing with line-breaks.
        /// </summary>
        public static void SetLineSpacing(int spacing)
        {
            RaylibFontUtils.SetLineSpacing(spacing);
        }

        /// <summary>
        /// Measure string width for default font.
        /// </summary>
        public static int MeasureText(string text, int fontSize)
        {
            return RaylibFontUtils.MeasureText(text, fontSize);
        }

        /// <summary>
        /// Unload font chars info data (RAM).
        /// </summary>
        public static void UnloadFontData(GlyphInfo[] chars)
        {
            RaylibFontUtils.UnloadFontData(chars);
        }

        #endregion
        
        /// <summary>
        /// Allows the wrapper to be passed directly to Raylib API methods expecting a Font.
        /// </summary>
        public static implicit operator Font(RaylibFont wrapper) => wrapper.FontStruct;
        
        
        #region Properties (Safe Data Access)

        public Font FontStruct { get; private set; }

        public bool IsDisposed { get; private set; }

        /// <summary>
        /// Base size (default chars height).
        /// </summary>
        public int BaseSize => FontStruct.BaseSize;

        /// <summary>
        /// Number of characters.
        /// </summary>
        public int GlyphCount => FontStruct.GlyphCount;

        /// <summary>
        /// Padding around the glyph characters.
        /// </summary>
        public int GlyphPadding => FontStruct.GlyphPadding;

        /// <summary>
        /// Texture atlas containing the glyphs.
        /// </summary>
        public Texture2D Texture => FontStruct.Texture;

        /// <summary>
        /// Rectangles in texture for the glyphs exposed safely as a managed Span.
        /// </summary>
        public Span<Rectangle> Recs
        {
            get
            {
                unsafe
                {
                    if (FontStruct.Recs == null || FontStruct.GlyphCount <= 0) 
                        return Span<Rectangle>.Empty;
                    
                    return new Span<Rectangle>(FontStruct.Recs, FontStruct.GlyphCount);
                }
            }
        }

        /// <summary>
        /// Glyphs info data exposed safely as a managed Span.
        /// </summary>
        public Span<GlyphInfo> Glyphs
        {
            get
            {
                unsafe
                {
                    if (FontStruct.Glyphs == null || FontStruct.GlyphCount <= 0) 
                        return Span<GlyphInfo>.Empty;
                    
                    return new Span<GlyphInfo>(FontStruct.Glyphs, FontStruct.GlyphCount);
                }
            }
        }

        #endregion
        
        /// <summary>
        /// Safe IDisposable wrapper for Raylib_cs.Font.
        /// Ensures the font atlas texture in VRAM is explicitly released.
        /// </summary>
        public RaylibFont(Font font)
        {
            FontStruct = font;
        }


        #region Management & Operations

        /// <summary>
        /// Export font as code file, returns true on success.
        /// </summary>
        public bool ExportAsCode(string fileName)
        {
            return FontStruct.ExportAsCode(fileName);
        }

        #endregion

        #region Text Info & Measurement

        /// <summary>
        /// Measure string size for this Font.
        /// </summary>
        public Vector2 MeasureText(string text, float fontSize, float spacing)
        {
            return FontStruct.MeasureText(text, fontSize, spacing);
        }

        /// <summary>
        /// Measure string size for this Font from codepoints.
        /// </summary>
        public Vector2 MeasureCharacters(int[] codepoints, float fontSize, float spacing)
        {
            return FontStruct.MeasureCharacters(codepoints, fontSize, spacing);
        }

        /// <summary>
        /// Get glyph index position in font for a codepoint (Unicode character), fallback to '?' if not found.
        /// </summary>
        public int GetGlyphIndex(int codepoint)
        {
            return FontStruct.GetGlyphIndex(codepoint);
        }

        /// <summary>
        /// Get glyph font info data for a codepoint (Unicode character), fallback to '?' if not found.
        /// </summary>
        public GlyphInfo GetGlyphInfo(int codepoint)
        {
            return FontStruct.GetGlyphInfo(codepoint);
        }

        /// <summary>
        /// Get glyph rectangle in font atlas for a codepoint (Unicode character), fallback to '?' if not found.
        /// </summary>
        public Rectangle GetGlyphAtlasRectangle(int codepoint)
        {
            return FontStruct.GetGlyphAtlasRectangle(codepoint);
        }

        #endregion

        #region Drawing Methods

        /// <summary>
        /// Draw text using this font and additional parameters.
        /// </summary>
        public RaylibFont Draw(string text, Vector2 position, float fontSize, float spacing, Color tint)
        {
            FontStruct.Draw(text, position, fontSize, spacing, tint);
            return this;
        }

        /// <summary>
        /// Draw text using this Font and pro parameters (rotation).
        /// </summary>
        public RaylibFont Draw(string text, Vector2 position, Vector2 origin, float rotation, float fontSize, float spacing, Color tint)
        {
            FontStruct.Draw(text, position, origin, rotation, fontSize, spacing, tint);
            return this;
        }

        /// <summary>
        /// Draw one character (codepoint).
        /// </summary>
        public RaylibFont DrawCharacter(int codepoint, Vector2 position, float fontSize, Color tint)
        {
            FontStruct.DrawCharacter(codepoint, position, fontSize, tint);
            return this;
        }

        /// <summary>
        /// Draw multiple characters (codepoints).
        /// </summary>
        public RaylibFont DrawCharacters(int[] codepoints, Vector2 position, float fontSize, float spacing, Color tint)
        {
            FontStruct.DrawCharacters(codepoints, position, fontSize, spacing, tint);
            return this;
        }

        #endregion

        public void Dispose()
        {
            if (IsDisposed) return;
            
            // Unload uses the core extension method from RaylibFont
            FontStruct.Unload();
            IsDisposed = true;
            
            GC.SuppressFinalize(this);
        }
    }
}