using GLUI.rendering;
using GLUI.ui.images;
using GLUI.ui.utils;

namespace GLUI.ui.components;

public class ImageComponent : GLUIComponent {
    public TextureRegion? texture {
        get => textureReference;
        set {
            if (ReferenceEquals(textureReference, value)) return;

            textureReference = value;
            setDirty();
        }
    }
    public Color color {
        get => colorReference;
        set {
            ArgumentNullException.ThrowIfNull(value);
            if (colorReference.Equals(value)) return;
            colorReference.changed -= setDirty;
            colorReference = value;
            colorReference.changed += setDirty;
            setDirty();
        }
    }
    private TextureRegion? textureReference;
    private Color colorReference = new(Color.white);

    protected override void push(GLUIRenderer renderer) {
        if (texture is null) return;

        renderer.drawRectangle(
            0f,
            0f,
            dimensions.size.X,
            dimensions.size.Y,
            color,
            renderer.resolveTexture(texture.source),
            texture.uv
        );
    }

    protected override void disposeResources() 
        => colorReference.changed -= setDirty;
}
