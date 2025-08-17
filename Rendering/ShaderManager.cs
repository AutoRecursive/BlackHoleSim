using Silk.NET.OpenGL;
using System.Text;

namespace BlackHoleCSharp.Rendering;

/// <summary>
/// Manages OpenGL shaders compilation and linking
/// </summary>
public class ShaderManager : IDisposable
{
    private readonly GL _gl;
    private readonly Dictionary<string, uint> _shaderPrograms = new();
    private readonly Dictionary<string, uint> _shaders = new();

    public ShaderManager(GL gl)
    {
        _gl = gl;
    }

    /// <summary>
    /// Load and compile a shader from file
    /// </summary>
    public uint LoadShader(string filePath, ShaderType shaderType)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Shader file not found: {filePath}");
        }

        var source = File.ReadAllText(filePath);
        return CompileShader(source, shaderType, filePath);
    }

    /// <summary>
    /// Compile a shader from source code
    /// </summary>
    public uint CompileShader(string source, ShaderType shaderType, string name = "")
    {
        var shader = _gl.CreateShader(shaderType);
        _gl.ShaderSource(shader, source);
        _gl.CompileShader(shader);

        // Check compilation status
        _gl.GetShader(shader, ShaderParameterName.CompileStatus, out var status);
        if (status == 0)
        {
            var infoLog = _gl.GetShaderInfoLog(shader);
            _gl.DeleteShader(shader);
            throw new Exception($"Shader compilation failed ({name}):\n{infoLog}");
        }

        _shaders[name] = shader;
        return shader;
    }

    /// <summary>
    /// Create a shader program from vertex and fragment shaders
    /// </summary>
    public uint CreateShaderProgram(string vertexPath, string fragmentPath, string name = "")
    {
        var vertexShader = LoadShader(vertexPath, ShaderType.VertexShader);
        var fragmentShader = LoadShader(fragmentPath, ShaderType.FragmentShader);

        return CreateShaderProgram(vertexShader, fragmentShader, name);
    }

    /// <summary>
    /// Create a shader program from compiled shaders
    /// </summary>
    public uint CreateShaderProgram(uint vertexShader, uint fragmentShader, string name = "")
    {
        var program = _gl.CreateProgram();
        _gl.AttachShader(program, vertexShader);
        _gl.AttachShader(program, fragmentShader);
        _gl.LinkProgram(program);

        // Check linking status
        _gl.GetProgram(program, ProgramPropertyARB.LinkStatus, out var status);
        if (status == 0)
        {
            var infoLog = _gl.GetProgramInfoLog(program);
            _gl.DeleteProgram(program);
            throw new Exception($"Shader program linking failed ({name}):\n{infoLog}");
        }

        // Clean up individual shaders
        _gl.DetachShader(program, vertexShader);
        _gl.DetachShader(program, fragmentShader);

        if (!string.IsNullOrEmpty(name))
        {
            _shaderPrograms[name] = program;
        }

        return program;
    }

    /// <summary>
    /// Create a compute shader program
    /// </summary>
    public uint CreateComputeProgram(string computePath, string name = "")
    {
        var computeShader = LoadShader(computePath, ShaderType.ComputeShader);
        return CreateComputeProgram(computeShader, name);
    }

    /// <summary>
    /// Create a compute shader program from compiled shader
    /// </summary>
    public uint CreateComputeProgram(uint computeShader, string name = "")
    {
        var program = _gl.CreateProgram();
        _gl.AttachShader(program, computeShader);
        _gl.LinkProgram(program);

        // Check linking status
        _gl.GetProgram(program, ProgramPropertyARB.LinkStatus, out var status);
        if (status == 0)
        {
            var infoLog = _gl.GetProgramInfoLog(program);
            _gl.DeleteProgram(program);
            throw new Exception($"Compute shader program linking failed ({name}):\n{infoLog}");
        }

        // Clean up individual shader
        _gl.DetachShader(program, computeShader);

        if (!string.IsNullOrEmpty(name))
        {
            _shaderPrograms[name] = program;
        }

        return program;
    }

    /// <summary>
    /// Get a shader program by name
    /// </summary>
    public uint GetProgram(string name)
    {
        return _shaderPrograms.TryGetValue(name, out var program) ? program : 0;
    }

    /// <summary>
    /// Use a shader program
    /// </summary>
    public void UseProgram(uint program)
    {
        _gl.UseProgram(program);
    }

    /// <summary>
    /// Use a shader program by name
    /// </summary>
    public void UseProgram(string name)
    {
        if (_shaderPrograms.TryGetValue(name, out var program))
        {
            _gl.UseProgram(program);
        }
    }

    /// <summary>
    /// Get uniform location
    /// </summary>
    public int GetUniformLocation(uint program, string name)
    {
        return _gl.GetUniformLocation(program, name);
    }

    /// <summary>
    /// Set uniform value
    /// </summary>
    public void SetUniform(uint program, string name, float value)
    {
        var location = GetUniformLocation(program, name);
        if (location >= 0)
        {
            _gl.Uniform1(location, value);
        }
    }

    /// <summary>
    /// Set uniform value
    /// </summary>
    public void SetUniform(uint program, string name, int value)
    {
        var location = GetUniformLocation(program, name);
        if (location >= 0)
        {
            _gl.Uniform1(location, value);
        }
    }

    /// <summary>
    /// Set uniform matrix
    /// </summary>
    public unsafe void SetUniformMatrix4(uint program, string name, float[] matrix)
    {
        var location = GetUniformLocation(program, name);
        if (location >= 0)
        {
            fixed (float* ptr = matrix)
            {
                _gl.UniformMatrix4(location, 1, false, ptr);
            }
        }
    }

    public void Dispose()
    {
        foreach (var program in _shaderPrograms.Values)
        {
            _gl.DeleteProgram(program);
        }

        foreach (var shader in _shaders.Values)
        {
            _gl.DeleteShader(shader);
        }

        _shaderPrograms.Clear();
        _shaders.Clear();
    }
}
