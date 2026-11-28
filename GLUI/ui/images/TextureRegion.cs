using System.Numerics;

namespace GLUI.ui.images;

public sealed class TextureRegion {
    public TextureSource source { get; }
    public Vector4 uv { get; }

    public TextureRegion(TextureSource source)
        : this(source, new Vector4(0f, 0f, 1f, 1f)) { }

    public TextureRegion(TextureSource source, Vector4 uv) {
        this.source = source;
        this.uv = uv;
    }

    public static TextureRegion fromPixels(
        TextureSource source,
        int x, int y,
        int width, int height,
        int textureWidth, int textureHeight
    ) {
        return new TextureRegion(source, new Vector4(
            (float)x / textureWidth,
            (float)y / textureHeight,
            (float)(x + width) / textureWidth,
            (float)(y + height) / textureHeight
        ));
    }
}
