using GLUI.ui.images;
using GLUI.ui.utils;
using Silk.NET.OpenGL;
using Texture = GLUI.rendering.opengl.Texture;

namespace GLUI.rendering;

internal sealed class TextureManager : IDisposable {
    private readonly GL gl;

    private readonly Dictionary<string, Texture> paths = new();
    private readonly Dictionary<TextureSource, Texture> sources = new();

    public TextureManager(GL gl) => this.gl = gl;

    public Texture get(TextureSource source) {
        if (source.path is { } path) {
            if (paths.TryGetValue(path, out Texture? cached))
                return cached;

            Texture texture = create(source.load(), source.width, source.height);
            paths.Add(path, texture);

            return texture;
        }

        if (sources.TryGetValue(source, out Texture? existing))
            return existing;

        Texture created = create(source.load(), source.width, source.height);
        sources.Add(source, created);

        return created;
    }

    private Texture create(byte[] data, uint width, uint height)
        => new Texture(gl, width, height, data);

    public void Dispose() {
        foreach (Texture texture in paths.Values)
            texture.Dispose();

        foreach (Texture texture in sources.Values)
            texture.Dispose();

        paths.Clear();
        sources.Clear();
    }
}
