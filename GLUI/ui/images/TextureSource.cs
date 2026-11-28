namespace GLUI.ui.images;

public class TextureSource {
    internal byte[]? data { get; }
    internal string? path { get; }
    public uint width    { get; }
    public uint height   { get; }
    
    public TextureSource(string path, uint width, uint height) {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        this.path = Path.GetFullPath(path);
        this.width = width;
        this.height = height;
    }

    public TextureSource(byte[] data, uint width, uint height) {
        ArgumentNullException.ThrowIfNull(data);
        this.data = (byte[]) data.Clone();
        this.width = width;
        this.height = height;
    }

    internal byte[] load() 
        => data ?? File.ReadAllBytes(path!);
}
