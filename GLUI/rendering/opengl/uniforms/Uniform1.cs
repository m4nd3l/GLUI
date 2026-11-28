using Silk.NET.OpenGL;

namespace GLUI.rendering.opengl.uniforms;

public unsafe class Uniform1 : Uniform {
	private int value;
	public Uniform1(GL gl, string name, uint shaderProgram, int value) : base(gl, name, shaderProgram, null)
		=> this.value = value;

	public override void upload() => gl.Uniform1(location, value);
}
