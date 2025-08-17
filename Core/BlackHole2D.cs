using System.Numerics;
using Silk.NET.OpenGL;
using BlackHoleCSharp.Physics;
using BlackHoleCSharp.Rendering;

namespace BlackHoleCSharp.Core;

/// <summary>
/// 2D Black hole simulation for gravitational lensing visualization
/// </summary>
public class BlackHole2D : IDisposable
{
    private readonly GL _gl;
    private readonly BufferManager _bufferManager;
    
    // Simulation parameters
    public int Width { get; set; } = 800;
    public int Height { get; set; } = 600;
    public float ViewWidth { get; set; } = 5e10f; // Width in meters (reduced for better black hole visibility)
    public float ViewHeight { get; set; } = 3.75e10f; // Height in meters (reduced for better black hole visibility)
    
    // Navigation state
    public float OffsetX { get; set; } = 0.0f;
    public float OffsetY { get; set; } = 0.0f;
    public float Zoom { get; set; } = 1.0f;
    
    // Simulation objects
    private BlackHole _blackHole;
    private readonly List<Ray> _rays = new();
    
    // Rendering
    private uint _rayVAO;
    private uint _rayVBO;
    private uint _blackHoleVAO;
    private uint _blackHoleVBO;
    private uint _shaderProgram;
    private ShaderManager? _shaderManager; // Keep reference to prevent disposal
    
    // Simulation state
    private bool _isRunning = false;
    private double _stepSize = 1.0;

    public BlackHole2D(GL gl, BufferManager bufferManager)
    {
        _gl = gl;
        _bufferManager = bufferManager;
        
        // Create Sagittarius A* black hole at origin
        _blackHole = SagittariusA.Create();
        
        Initialize();
    }

    private void Initialize()
    {
        // Create VAOs and VBOs for rendering
        _rayVAO = _bufferManager.CreateVertexArray();
        _rayVBO = _bufferManager.CreateBuffer();
        
        _blackHoleVAO = _bufferManager.CreateVertexArray();
        _blackHoleVBO = _bufferManager.CreateBuffer();
        
        // Create simple 2D shader
        CreateShader();
        
        // Generate black hole circle vertices
        GenerateBlackHoleGeometry();
    }

    private void CreateShader()
    {
        // Use simpler shaders that are more likely to work
        var vertexShaderSource = @"
#version 330 core
layout (location = 0) in vec2 aPos;
layout (location = 1) in vec3 aColor;
out vec3 vertexColor;
uniform mat4 projection;
void main() {
    gl_Position = projection * vec4(aPos.x, aPos.y, 0.0, 1.0);
    vertexColor = aColor;
}";

        var fragmentShaderSource = @"
#version 330 core
in vec3 vertexColor;
out vec4 FragColor;
void main() {
    FragColor = vec4(vertexColor.r, vertexColor.g, vertexColor.b, 1.0);
}";

        try
        {
            Console.WriteLine("Creating 2D shaders...");
            _shaderManager = new ShaderManager(_gl); // Keep reference

            Console.WriteLine("Compiling vertex shader...");
            var vertexShader = _shaderManager.CompileShader(vertexShaderSource, ShaderType.VertexShader, "2d_vertex");

            Console.WriteLine("Compiling fragment shader...");
            var fragmentShader = _shaderManager.CompileShader(fragmentShaderSource, ShaderType.FragmentShader, "2d_fragment");

            Console.WriteLine("Linking shader program...");
            _shaderProgram = _shaderManager.CreateShaderProgram(vertexShader, fragmentShader, "2d_program");

            Console.WriteLine($"2D shaders compiled successfully. Program ID: {_shaderProgram}");

            // Verify the program is valid
            _gl.GetProgram(_shaderProgram, ProgramPropertyARB.LinkStatus, out var linkStatus);
            Console.WriteLine($"Shader program link status: {linkStatus}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating 2D shaders: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");

            // Don't throw, just disable 2D mode
            _shaderProgram = 0;
        }
    }

    private void GenerateBlackHoleGeometry()
    {
        var vertices = new List<float>();
        var numSegments = 100;
        var radius = (float)_blackHole.SchwarzschildRadius;

        Console.WriteLine($"Black hole Schwarzschild radius: {radius:E2} meters");
        Console.WriteLine($"View width: {ViewWidth:E2} meters");

        // Center vertex
        vertices.AddRange(new float[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }); // Black color for black hole

        // Circle vertices
        for (int i = 0; i <= numSegments; i++)
        {
            var angle = 2.0f * MathF.PI * i / numSegments;
            var x = radius * MathF.Cos(angle);
            var y = radius * MathF.Sin(angle);
            vertices.AddRange(new float[] { x, y, 0.0f, 0.0f, 0.0f }); // Black color for black hole
        }
        
        _gl.BindVertexArray(_blackHoleVAO);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _blackHoleVBO);

        // Upload vertex data
        var vertexArray = vertices.ToArray();
        unsafe
        {
            fixed (float* ptr = vertexArray)
            {
                _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertexArray.Length * sizeof(float)), ptr, BufferUsageARB.StaticDraw);
            }
        }

        // Position attribute
        _bufferManager.SetVertexAttribute(0, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
        // Color attribute
        _bufferManager.SetVertexAttribute(1, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 2 * sizeof(float));

        _gl.BindVertexArray(0);

        Console.WriteLine($"Generated {vertices.Count / 5} vertices for black hole geometry");
    }

    /// <summary>
    /// Add a ray to the simulation
    /// </summary>
    public void AddRay(Vector2 position, Vector2 direction)
    {
        var ray = new Ray(position, direction);
        _rays.Add(ray);
    }

    /// <summary>
    /// Clear all rays
    /// </summary>
    public void ClearRays()
    {
        _rays.Clear();
    }

    /// <summary>
    /// Update simulation
    /// </summary>
    public void Update(double deltaTime)
    {
        if (!_isRunning) return;
        
        // Update each ray
        for (int i = _rays.Count - 1; i >= 0; i--)
        {
            var ray = _rays[i];
            
            // Check if ray has hit the black hole
            if (ray.HasCrossedEventHorizon(_blackHole.SchwarzschildRadius))
            {
                continue; // Ray is absorbed
            }
            
            // Check if ray has escaped
            if (ray.HasEscaped())
            {
                continue; // Ray has escaped to infinity
            }
            
            // Integrate geodesic
            GeodesicIntegrator.RK4Step2D(ref ray, _stepSize, _blackHole.SchwarzschildRadius);
            ray.AddToTrail();
            
            _rays[i] = ray;
        }
    }

    /// <summary>
    /// Render the 2D simulation
    /// </summary>
    public void Render()
    {
        try
        {
            if (_shaderProgram == 0)
            {
                Console.WriteLine("2D shader program not initialized, skipping render");
                return;
            }

            Console.WriteLine("Starting 2D render...");
            _gl.UseProgram(_shaderProgram);

            // Check for OpenGL errors
            var error = _gl.GetError();
            if (error != GLEnum.NoError)
            {
                Console.WriteLine($"OpenGL error after UseProgram: {error}");
                return;
            }

            // Set up orthographic projection
            var left = -ViewWidth + OffsetX;
            var right = ViewWidth + OffsetX;
            var bottom = -ViewHeight + OffsetY;
            var top = ViewHeight + OffsetY;

            var projection = Matrix4x4.CreateOrthographic(right - left, top - bottom, -1.0f, 1.0f);
            var projectionArray = projection.ToFloatArray();

            var projLocation = _gl.GetUniformLocation(_shaderProgram, "projection");
            if (projLocation >= 0)
            {
                unsafe
                {
                    fixed (float* ptr = projectionArray)
                    {
                        _gl.UniformMatrix4(projLocation, 1, false, ptr);
                    }
                }
            }

            // Render black hole
            RenderBlackHole();

            // Render rays
            RenderRays();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in 2D render: {ex.Message}");
        }
    }

    private void RenderBlackHole()
    {
        try
        {
            if (_blackHoleVAO == 0)
            {
                Console.WriteLine("Black hole VAO not initialized");
                return;
            }

            _gl.BindVertexArray(_blackHoleVAO);

            // Check for OpenGL errors
            var error = _gl.GetError();
            if (error != GLEnum.NoError)
            {
                Console.WriteLine($"OpenGL error after binding VAO: {error}");
                return;
            }

            _gl.DrawArrays(PrimitiveType.TriangleFan, 0, 102); // Center + 101 circle vertices

            // Check for OpenGL errors
            error = _gl.GetError();
            if (error != GLEnum.NoError)
            {
                Console.WriteLine($"OpenGL error after DrawArrays: {error}");
            }

            _gl.BindVertexArray(0);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in RenderBlackHole: {ex.Message}");
        }
    }

    private void RenderRays()
    {
        // Render ray positions as points
        var rayPositions = new List<float>();
        foreach (var ray in _rays)
        {
            rayPositions.AddRange(new float[] { 
                (float)ray.X, (float)ray.Y, 1.0f, 0.0f, 0.0f // Red points
            });
        }
        
        if (rayPositions.Count > 0)
        {
            _gl.BindVertexArray(_rayVAO);
            _bufferManager.UpdateVertexBuffer<float>(_rayVBO, rayPositions.ToArray().AsSpan());
            
            _bufferManager.SetVertexAttribute(0, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
            _bufferManager.SetVertexAttribute(1, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 2 * sizeof(float));
            
            _gl.PointSize(2.0f);
            _gl.DrawArrays(PrimitiveType.Points, 0, (uint)(rayPositions.Count / 5));
            _gl.BindVertexArray(0);
        }
        
        // Render ray trails
        RenderRayTrails();
    }

    private void RenderRayTrails()
    {
        _gl.Enable(EnableCap.Blend);
        _gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
        
        foreach (var ray in _rays)
        {
            if (ray.Trail.Count < 2) continue;
            
            var trailVertices = new List<float>();
            for (int i = 0; i < ray.Trail.Count; i++)
            {
                var alpha = (float)i / (ray.Trail.Count - 1); // Fade from old to new
                alpha = Math.Max(alpha, 0.05f);
                
                trailVertices.AddRange(new float[] {
                    ray.Trail[i].X, ray.Trail[i].Y, 1.0f, 1.0f, 1.0f // White trails
                });
            }
            
            _gl.BindVertexArray(_rayVAO);
            _bufferManager.UpdateVertexBuffer<float>(_rayVBO, trailVertices.ToArray().AsSpan());
            
            _bufferManager.SetVertexAttribute(0, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
            _bufferManager.SetVertexAttribute(1, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 2 * sizeof(float));
            
            _gl.DrawArrays(PrimitiveType.LineStrip, 0, (uint)(trailVertices.Count / 5));
            _gl.BindVertexArray(0);
        }
        
        _gl.Disable(EnableCap.Blend);
    }

    /// <summary>
    /// Start/stop simulation
    /// </summary>
    public void ToggleSimulation()
    {
        _isRunning = !_isRunning;
    }

    /// <summary>
    /// Set simulation running state
    /// </summary>
    public void SetRunning(bool running)
    {
        _isRunning = running;
    }

    public void Dispose()
    {
        if (_rayVAO != 0) _gl.DeleteVertexArray(_rayVAO);
        if (_rayVBO != 0) _gl.DeleteBuffer(_rayVBO);
        if (_blackHoleVAO != 0) _gl.DeleteVertexArray(_blackHoleVAO);
        if (_blackHoleVBO != 0) _gl.DeleteBuffer(_blackHoleVBO);
        if (_shaderProgram != 0) _gl.DeleteProgram(_shaderProgram);
        _shaderManager?.Dispose();
    }
}
