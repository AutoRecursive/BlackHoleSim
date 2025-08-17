using Silk.NET.OpenGL;
using System.Runtime.InteropServices;

namespace BlackHoleCSharp.Rendering;

/// <summary>
/// Manages OpenGL buffers (VBO, VAO, UBO, etc.)
/// </summary>
public class BufferManager : IDisposable
{
    private readonly GL _gl;
    private readonly List<uint> _buffers = new();
    private readonly List<uint> _vertexArrays = new();

    public BufferManager(GL gl)
    {
        _gl = gl;
    }

    /// <summary>
    /// Create a vertex array object
    /// </summary>
    public uint CreateVertexArray()
    {
        var vao = _gl.GenVertexArray();
        _vertexArrays.Add(vao);
        return vao;
    }

    /// <summary>
    /// Create a buffer
    /// </summary>
    public uint CreateBuffer()
    {
        var buffer = _gl.GenBuffer();
        _buffers.Add(buffer);
        return buffer;
    }

    /// <summary>
    /// Create and upload vertex buffer data
    /// </summary>
    public unsafe uint CreateVertexBuffer<T>(ReadOnlySpan<T> data, BufferUsageARB usage = BufferUsageARB.StaticDraw) where T : unmanaged
    {
        var buffer = CreateBuffer();
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, buffer);

        fixed (void* ptr = data)
        {
            _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(data.Length * sizeof(T)), ptr, usage);
        }

        return buffer;
    }

    /// <summary>
    /// Create and upload index buffer data
    /// </summary>
    public unsafe uint CreateIndexBuffer(ReadOnlySpan<uint> indices, BufferUsageARB usage = BufferUsageARB.StaticDraw)
    {
        var buffer = CreateBuffer();
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, buffer);

        fixed (void* ptr = indices)
        {
            _gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(indices.Length * sizeof(uint)), ptr, usage);
        }

        return buffer;
    }

    /// <summary>
    /// Create a uniform buffer object
    /// </summary>
    public unsafe uint CreateUniformBuffer(uint size, uint bindingPoint, BufferUsageARB usage = BufferUsageARB.DynamicDraw)
    {
        var buffer = CreateBuffer();
        _gl.BindBuffer(BufferTargetARB.UniformBuffer, buffer);
        _gl.BufferData(BufferTargetARB.UniformBuffer, size, null, usage);
        _gl.BindBufferBase(BufferTargetARB.UniformBuffer, bindingPoint, buffer);
        return buffer;
    }

    /// <summary>
    /// Update uniform buffer data
    /// </summary>
    public unsafe void UpdateUniformBuffer<T>(uint buffer, T data) where T : unmanaged
    {
        _gl.BindBuffer(BufferTargetARB.UniformBuffer, buffer);
        _gl.BufferSubData(BufferTargetARB.UniformBuffer, 0, (nuint)sizeof(T), &data);
    }

    /// <summary>
    /// Update uniform buffer data with offset
    /// </summary>
    public unsafe void UpdateUniformBuffer<T>(uint buffer, T data, int offset) where T : unmanaged
    {
        _gl.BindBuffer(BufferTargetARB.UniformBuffer, buffer);
        _gl.BufferSubData(BufferTargetARB.UniformBuffer, offset, (nuint)sizeof(T), &data);
    }

    /// <summary>
    /// Update vertex buffer data
    /// </summary>
    public unsafe void UpdateVertexBuffer<T>(uint buffer, ReadOnlySpan<T> data) where T : unmanaged
    {
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, buffer);
        fixed (void* ptr = data)
        {
            _gl.BufferSubData(BufferTargetARB.ArrayBuffer, 0, (nuint)(data.Length * sizeof(T)), ptr);
        }
    }

    /// <summary>
    /// Setup vertex attribute pointer
    /// </summary>
    public unsafe void SetVertexAttribute(uint index, int size, VertexAttribPointerType type, bool normalized, uint stride, int offset)
    {
        _gl.EnableVertexAttribArray(index);
        _gl.VertexAttribPointer(index, size, type, normalized, stride, (void*)offset);
    }

    /// <summary>
    /// Create a simple quad VAO for fullscreen rendering
    /// </summary>
    public (uint vao, uint vbo) CreateQuadVAO()
    {
        // Quad vertices with positions and texture coordinates
        float[] quadVertices = {
            // positions   // texCoords
            -1.0f,  1.0f,  0.0f, 1.0f,  // top left
            -1.0f, -1.0f,  0.0f, 0.0f,  // bottom left
             1.0f, -1.0f,  1.0f, 0.0f,  // bottom right

            -1.0f,  1.0f,  0.0f, 1.0f,  // top left
             1.0f, -1.0f,  1.0f, 0.0f,  // bottom right
             1.0f,  1.0f,  1.0f, 1.0f   // top right
        };

        var vao = CreateVertexArray();
        var vbo = CreateVertexBuffer<float>(quadVertices);

        _gl.BindVertexArray(vao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);

        // Position attribute
        SetVertexAttribute(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
        // Texture coordinate attribute
        SetVertexAttribute(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 2 * sizeof(float));

        _gl.BindVertexArray(0);

        return (vao, vbo);
    }

    /// <summary>
    /// Create a texture
    /// </summary>
    public unsafe uint CreateTexture(int width, int height, InternalFormat internalFormat = InternalFormat.Rgba8)
    {
        var texture = _gl.GenTexture();
        _gl.BindTexture(TextureTarget.Texture2D, texture);

        _gl.TexImage2D(TextureTarget.Texture2D, 0, internalFormat, (uint)width, (uint)height, 0,
                       PixelFormat.Rgba, PixelType.UnsignedByte, null);

        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)GLEnum.Linear);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);

        return texture;
    }

    /// <summary>
    /// Bind vertex array
    /// </summary>
    public void BindVertexArray(uint vao)
    {
        _gl.BindVertexArray(vao);
    }

    /// <summary>
    /// Bind buffer
    /// </summary>
    public void BindBuffer(BufferTargetARB target, uint buffer)
    {
        _gl.BindBuffer(target, buffer);
    }

    /// <summary>
    /// Draw arrays
    /// </summary>
    public void DrawArrays(PrimitiveType mode, int first, uint count)
    {
        _gl.DrawArrays(mode, first, count);
    }

    /// <summary>
    /// Draw elements
    /// </summary>
    public unsafe void DrawElements(PrimitiveType mode, uint count, DrawElementsType type, int offset = 0)
    {
        _gl.DrawElements(mode, count, type, (void*)offset);
    }

    public void Dispose()
    {
        foreach (var buffer in _buffers)
        {
            _gl.DeleteBuffer(buffer);
        }

        foreach (var vao in _vertexArrays)
        {
            _gl.DeleteVertexArray(vao);
        }

        _buffers.Clear();
        _vertexArrays.Clear();
    }
}
