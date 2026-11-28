namespace GLUI.ui.utils;

public class Color {
	public static Color black       => new(0f, 0f, 0f);
	public static Color white       => new();
	public static Color transparent => new(0f, 0f, 0f, 0f);
	public static Color red         => new(1f, 0f, 0f);
	public static Color green       => new(0f, 1f, 0f);
	public static Color blue        => new(0f, 0f, 1f);
	public static Color yellow      => new(1f, 1f, 0f);
	public static Color cyan        => new(0f, 1f, 1f);
	public static Color magenta     => new(1f, 0f, 1f);
	public static Color gray        => new(0.5f, 0.5f, 0.5f);

	public event Action? changed;
	
	public float r {
		get => rReference;
		set {
			if (rReference.Equals(value)) return;
			rReference = value;
			changed?.Invoke();
		}
	}
	public float g 
	{
		get => gReference;
		set {
			if (gReference.Equals(value)) return;
			gReference = value;
			changed?.Invoke();
		}
	}
	public float b 
	{
		get => bReference;
		set {
			if (bReference.Equals(value)) return;
			bReference = value;
			changed?.Invoke();
		}
	}
	public float a 
	{
		get => aReference;
		set {
			if (aReference.Equals(value)) return;
			aReference = value;
			changed?.Invoke();
		}
	}
	private float rReference;
	private float gReference;
	private float bReference;
	private float aReference;

	public Color(Color color) : this(color.r, color.g, color.b, color.a) { }
	public Color(float r = 1f, float g = 1f, float b = 1f, float a = 1f) {
		this.r = r;
		this.g = g;
		this.b = b;
		this.a = a;
	}
}
