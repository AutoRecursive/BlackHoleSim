using System.Numerics;
using Silk.NET.OpenGL;
using BlackHoleCSharp.Physics;
using BlackHoleCSharp.Core;

namespace BlackHoleCSharp.Rendering;

/// <summary>
/// Generates and renders a curved spacetime grid to visualize gravitational effects
/// </summary>
public class SpacetimeGrid : IDisposable
{
    private readonly GL _gl;
    private readonly BufferManager _bufferManager;
    
    private uint _gridVAO;
    private uint _gridVBO;
    private uint _gridEBO;
    private int _indexCount;
    
    // Grid parameters
    public int GridSize { get; set; } = 25;
    public float Spacing { get; set; } = 1e10f;
    public float WarpStrength { get; set; } = 3e10f;

    private readonly List<Vector3> _vertices = new();
    private readonly List<uint> _indices = new();

    public SpacetimeGrid(GL gl, BufferManager bufferManager)
    {
        _gl = gl;
        _bufferManager = bufferManager;
        
        _gridVAO = _bufferManager.CreateVertexArray();
        _gridVBO = _bufferManager.CreateBuffer();
        _gridEBO = _bufferManager.CreateBuffer();
    }

    /// <summary>
    /// Generate the curved spacetime grid based on gravitational sources
    /// </summary>
    public void GenerateGrid(IEnumerable<CelestialObject> objects, BlackHole? blackHole = null)
    {
        _vertices.Clear();
        _indices.Clear();

        // Generate grid vertices
        for (int z = 0; z <= GridSize; z++)
        {
            for (int x = 0; x <= GridSize; x++)
            {
                var worldX = (x - GridSize / 2) * Spacing;
                var worldZ = (z - GridSize / 2) * Spacing;
                var y = 0.0f;

                // Apply gravitational warping from black hole
                if (blackHole != null)
                {
                    y += CalculateBlackHoleWarp(worldX, worldZ, blackHole);
                }

                // Apply warping from other massive objects
                foreach (var obj in objects)
                {
                    if (obj.Mass > 0)
                    {
                        y += CalculateObjectWarp(worldX, worldZ, obj);
                    }
                }

                _vertices.Add(new Vector3(worldX, y, worldZ));
            }
        }

        // Generate grid indices for line rendering
        for (int z = 0; z < GridSize; z++)
        {
            for (int x = 0; x < GridSize; x++)
            {
                var i = (uint)(z * (GridSize + 1) + x);
                
                // Horizontal lines
                if (x < GridSize)
                {
                    _indices.Add(i);
                    _indices.Add(i + 1);
                }
                
                // Vertical lines
                if (z < GridSize)
                {
                    _indices.Add(i);
                    _indices.Add(i + (uint)(GridSize + 1));
                }
            }
        }

        _indexCount = _indices.Count;
        UploadToGPU();
    }

    /// <summary>
    /// Calculate gravitational warping from a black hole
    /// </summary>
    private float CalculateBlackHoleWarp(float worldX, float worldZ, BlackHole blackHole)
    {
        var dx = worldX - blackHole.Position.X;
        var dz = worldZ - blackHole.Position.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        var rs = (float)blackHole.SchwarzschildRadius;

        // Prevent division by zero and handle points inside the event horizon
        if (dist > rs)
        {
            // Schwarzschild geometry warping
            var deltaY = 2.0f * MathF.Sqrt(rs * (dist - rs));
            return deltaY - WarpStrength;
        }
        else
        {
            // Deep pit for points inside or at the event horizon
            return 2.0f * MathF.Sqrt(rs * rs) - WarpStrength;
        }
    }

    /// <summary>
    /// Calculate gravitational warping from a massive object
    /// </summary>
    private float CalculateObjectWarp(float worldX, float worldZ, CelestialObject obj)
    {
        var dx = worldX - obj.Position.X;
        var dz = worldZ - obj.Position.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        var rs = (float)PhysicsConstants.SchwarzschildRadius(obj.Mass);

        if (dist > rs && rs > 0)
        {
            // Weaker warping for non-black hole objects
            var deltaY = 0.5f * MathF.Sqrt(rs * (dist - rs));
            return deltaY - WarpStrength * 0.1f;
        }
        
        return 0.0f;
    }

    /// <summary>
    /// Upload grid data to GPU
    /// </summary>
    private void UploadToGPU()
    {
        _gl.BindVertexArray(_gridVAO);

        // Upload vertices
        _bufferManager.BindBuffer(BufferTargetARB.ArrayBuffer, _gridVBO);
        _bufferManager.UpdateVertexBuffer<Vector3>(_gridVBO, _vertices.ToArray().AsSpan());

        // Upload indices
        _bufferManager.BindBuffer(BufferTargetARB.ElementArrayBuffer, _gridEBO);
        _bufferManager.UpdateVertexBuffer<uint>(_gridEBO, _indices.ToArray().AsSpan());

        // Setup vertex attributes
        _bufferManager.SetVertexAttribute(0, 3, VertexAttribPointerType.Float, false, 
            (uint)(3 * sizeof(float)), 0);

        _gl.BindVertexArray(0);
    }

    /// <summary>
    /// Render the spacetime grid
    /// </summary>
    public void Render(uint shaderProgram, Matrix4x4 viewProjectionMatrix)
    {
        _gl.UseProgram(shaderProgram);
        
        // Set view-projection matrix uniform
        var location = _gl.GetUniformLocation(shaderProgram, "viewProj");
        if (location >= 0)
        {
            var matrix = viewProjectionMatrix.ToFloatArray();
            unsafe
            {
                fixed (float* ptr = matrix)
                {
                    _gl.UniformMatrix4(location, 1, false, ptr);
                }
            }
        }

        _gl.BindVertexArray(_gridVAO);

        // Enable blending for translucent grid lines
        _gl.Disable(EnableCap.DepthTest);
        _gl.Enable(EnableCap.Blend);
        _gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        // Render as lines
        _bufferManager.DrawElements(PrimitiveType.Lines, (uint)_indexCount, DrawElementsType.UnsignedInt);

        // Restore state
        _gl.Disable(EnableCap.Blend);
        _gl.Enable(EnableCap.DepthTest);
        _gl.BindVertexArray(0);
    }

    /// <summary>
    /// Update grid parameters
    /// </summary>
    public void UpdateParameters(int gridSize, float spacing, float warpStrength)
    {
        GridSize = gridSize;
        Spacing = spacing;
        WarpStrength = warpStrength;
    }

    public void Dispose()
    {
        if (_gridVAO != 0)
        {
            _gl.DeleteVertexArray(_gridVAO);
        }
        if (_gridVBO != 0)
        {
            _gl.DeleteBuffer(_gridVBO);
        }
        if (_gridEBO != 0)
        {
            _gl.DeleteBuffer(_gridEBO);
        }
    }
}
