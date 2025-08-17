using Silk.NET.OpenGL;
using System.Numerics;
using BlackHoleCSharp.Core;
using BlackHoleCSharp.Physics;

namespace BlackHoleCSharp.Rendering;

/// <summary>
/// Main rendering engine for the black hole simulation
/// </summary>
public class RenderEngine : IDisposable
{
    private readonly GL _gl;
    public readonly ShaderManager _shaderManager;
    public readonly BufferManager _bufferManager;

    // Render targets and textures
    private uint _computeTexture;
    private uint _quadVAO;
    private uint _quadVBO;

    // Shader programs
    private uint _quadShaderProgram;
    private uint _gridShaderProgram;
    private uint _computeShaderProgram;

    // Uniform buffers
    private uint _cameraUBO;
    private uint _diskUBO;
    private uint _objectsUBO;

    // Render settings
    public int WindowWidth { get; set; } = 800;
    public int WindowHeight { get; set; } = 600;
    public int ComputeWidth { get; set; } = 400;  // Increased for better quality
    public int ComputeHeight { get; set; } = 300; // Increased for better quality

    // Performance optimization settings
    private readonly int _lowQualityWidth = 200;
    private readonly int _lowQualityHeight = 150;
    private readonly int _highQualityWidth = 400;
    private readonly int _highQualityHeight = 300;

    // Cache for texture reallocation optimization
    private int _lastComputeWidth = 0;
    private int _lastComputeHeight = 0;

    public RenderEngine(GL gl)
    {
        _gl = gl;
        _shaderManager = new ShaderManager(gl);
        _bufferManager = new BufferManager(gl);

        Initialize();
    }

    private void Initialize()
    {
        // Enable depth testing
        _gl.Enable(EnableCap.DepthTest);
        _gl.DepthFunc(DepthFunction.Less);

        // Create quad for fullscreen rendering
        (_quadVAO, _quadVBO) = _bufferManager.CreateQuadVAO();

        // Create compute texture
        _computeTexture = _bufferManager.CreateTexture(ComputeWidth, ComputeHeight);

        // Create uniform buffers
        _cameraUBO = _bufferManager.CreateUniformBuffer(128, 1); // binding = 1
        _diskUBO = _bufferManager.CreateUniformBuffer(16, 2);    // binding = 2
        _objectsUBO = _bufferManager.CreateUniformBuffer(1024, 3); // binding = 3

        // Initialize shaders (will be loaded later)
        InitializeShaders();
    }

    private void InitializeShaders()
    {
        // Create default quad shader for fullscreen rendering
        var vertexShaderSource = @"
#version 330 core
layout (location = 0) in vec2 aPos;
layout (location = 1) in vec2 aTexCoord;
out vec2 TexCoord;
void main() {
    gl_Position = vec4(aPos, 0.0, 1.0);
    TexCoord = aTexCoord;
}";

        var fragmentShaderSource = @"
#version 330 core
in vec2 TexCoord;
out vec4 FragColor;
uniform sampler2D screenTexture;
void main() {
    FragColor = texture(screenTexture, TexCoord);
}";

        var vertexShader = _shaderManager.CompileShader(vertexShaderSource, ShaderType.VertexShader, "quad_vertex");
        var fragmentShader = _shaderManager.CompileShader(fragmentShaderSource, ShaderType.FragmentShader, "quad_fragment");
        _quadShaderProgram = _shaderManager.CreateShaderProgram(vertexShader, fragmentShader, "quad");
    }

    /// <summary>
    /// Load shaders from files
    /// </summary>
    public void LoadShaders(string shaderDirectory)
    {
        try
        {
            // Load grid shaders
            var gridVertPath = Path.Combine(shaderDirectory, "grid.vert");
            var gridFragPath = Path.Combine(shaderDirectory, "grid.frag");
            if (File.Exists(gridVertPath) && File.Exists(gridFragPath))
            {
                _gridShaderProgram = _shaderManager.CreateShaderProgram(gridVertPath, gridFragPath, "grid");
            }

            // Load compute shader
            var computePath = Path.Combine(shaderDirectory, "geodesic.comp");
            if (File.Exists(computePath))
            {
                _computeShaderProgram = _shaderManager.CreateComputeProgram(computePath, "geodesic");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to load some shaders: {ex.Message}");
        }
    }

    /// <summary>
    /// Update camera uniform buffer
    /// </summary>
    public void UpdateCameraUBO(Camera camera)
    {
        var cameraData = camera.GetUniformData();
        _bufferManager.UpdateUniformBuffer(_cameraUBO, cameraData);
    }

    /// <summary>
    /// Update disk uniform buffer
    /// </summary>
    public void UpdateDiskUBO(float innerRadius, float outerRadius, float numRays, float thickness)
    {
        var diskData = new DiskUniformData
        {
            InnerRadius = innerRadius,
            OuterRadius = outerRadius,
            NumRays = numRays,
            Thickness = thickness
        };
        _bufferManager.UpdateUniformBuffer(_diskUBO, diskData);
    }

    /// <summary>
    /// Update objects uniform buffer
    /// </summary>
    public unsafe void UpdateObjectsUBO(IEnumerable<ObjectData> objects)
    {
        var objectList = objects.Take(16).ToArray(); // Limit to 16 objects
        var objectsData = new ObjectsUniformData
        {
            NumObjects = objectList.Length
        };

        for (int i = 0; i < objectList.Length; i++)
        {
            objectsData.SetPosRadius(i, objectList[i].PosRadius);
            objectsData.SetColor(i, objectList[i].Color);
            objectsData.Mass[i] = objectList[i].Mass;
        }

        _bufferManager.UpdateUniformBuffer(_objectsUBO, objectsData);
    }

    /// <summary>
    /// Dispatch compute shader for ray tracing
    /// </summary>
    public unsafe void DispatchCompute(Camera camera)
    {
        if (_computeShaderProgram == 0) return;

        // Adaptive quality based on camera movement
        int cw, ch;
        if (camera.Moving)
        {
            // Lower quality during movement for better performance
            cw = _lowQualityWidth;
            ch = _lowQualityHeight;
        }
        else
        {
            // Higher quality when stationary
            cw = _highQualityWidth;
            ch = _highQualityHeight;
        }

        // Only reallocate texture if size changed
        if (cw != _lastComputeWidth || ch != _lastComputeHeight)
        {
            _gl.BindTexture(TextureTarget.Texture2D, _computeTexture);
            _gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba8, (uint)cw, (uint)ch, 0,
                           PixelFormat.Rgba, PixelType.UnsignedByte, null);
            _lastComputeWidth = cw;
            _lastComputeHeight = ch;
        }

        // Bind compute program and UBOs
        _shaderManager.UseProgram(_computeShaderProgram);
        UpdateCameraUBO(camera);

        // Bind texture as image unit 0
        _gl.BindImageTexture(0, _computeTexture, 0, false, 0, BufferAccessARB.WriteOnly, InternalFormat.Rgba8);

        // Dispatch compute grid with optimal work group size
        uint groupsX = (uint)Math.Ceiling(cw / 16.0f);
        uint groupsY = (uint)Math.Ceiling(ch / 16.0f);
        _gl.DispatchCompute(groupsX, groupsY, 1);

        // Memory barrier
        _gl.MemoryBarrier(MemoryBarrierMask.ShaderImageAccessBarrierBit);
    }

    /// <summary>
    /// Render fullscreen quad with compute texture
    /// </summary>
    public void RenderFullscreenQuad()
    {
        _shaderManager.UseProgram(_quadShaderProgram);
        _bufferManager.BindVertexArray(_quadVAO);

        _gl.ActiveTexture(TextureUnit.Texture0);
        _gl.BindTexture(TextureTarget.Texture2D, _computeTexture);
        _shaderManager.SetUniform(_quadShaderProgram, "screenTexture", 0);

        _gl.Disable(EnableCap.DepthTest);
        _bufferManager.DrawArrays(PrimitiveType.Triangles, 0, 6);
        _gl.Enable(EnableCap.DepthTest);
    }

    /// <summary>
    /// Clear the screen
    /// </summary>
    public void Clear(float r = 0.0f, float g = 0.0f, float b = 0.0f, float a = 1.0f)
    {
        _gl.ClearColor(r, g, b, a);
        _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
    }

    /// <summary>
    /// Set viewport
    /// </summary>
    public void SetViewport(int width, int height)
    {
        _gl.Viewport(0, 0, (uint)width, (uint)height);
        WindowWidth = width;
        WindowHeight = height;
    }

    public void Dispose()
    {
        _shaderManager?.Dispose();
        _bufferManager?.Dispose();

        if (_computeTexture != 0)
        {
            _gl.DeleteTexture(_computeTexture);
        }
    }
}

/// <summary>
/// Disk uniform data structure
/// </summary>
public struct DiskUniformData
{
    public float InnerRadius;
    public float OuterRadius;
    public float NumRays;
    public float Thickness;
}

/// <summary>
/// Objects uniform data structure
/// </summary>
public unsafe struct ObjectsUniformData
{
    public int NumObjects;
    public float _pad0, _pad1, _pad2; // Padding for 16-byte alignment

    public fixed float PosRadiusData[64]; // 16 * 4 floats for Vector4[16]
    public fixed float ColorData[64];     // 16 * 4 floats for Vector4[16]
    public fixed float Mass[16];          // 16 floats

    public void SetPosRadius(int index, Vector4 value)
    {
        if (index >= 0 && index < 16)
        {
            PosRadiusData[index * 4] = value.X;
            PosRadiusData[index * 4 + 1] = value.Y;
            PosRadiusData[index * 4 + 2] = value.Z;
            PosRadiusData[index * 4 + 3] = value.W;
        }
    }

    public void SetColor(int index, Vector4 value)
    {
        if (index >= 0 && index < 16)
        {
            ColorData[index * 4] = value.X;
            ColorData[index * 4 + 1] = value.Y;
            ColorData[index * 4 + 2] = value.Z;
            ColorData[index * 4 + 3] = value.W;
        }
    }
}
