using System.Numerics;

namespace BlackHoleCSharp.Core;

/// <summary>
/// Mathematical extensions and utilities for vector operations
/// </summary>
public static class MathExtensions
{
    /// <summary>
    /// Clamp a value between min and max
    /// </summary>
    public static T Clamp<T>(T value, T min, T max) where T : IComparable<T>
    {
        if (value.CompareTo(min) < 0) return min;
        if (value.CompareTo(max) > 0) return max;
        return value;
    }

    /// <summary>
    /// Linear interpolation between two values
    /// </summary>
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>
    /// Linear interpolation between two vectors
    /// </summary>
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t;

    /// <summary>
    /// Calculate distance between two points
    /// </summary>
    public static float Distance(Vector3 a, Vector3 b) => Vector3.Distance(a, b);

    /// <summary>
    /// Calculate squared distance (faster than Distance when you only need comparison)
    /// </summary>
    public static float DistanceSquared(Vector3 a, Vector3 b)
    {
        var diff = a - b;
        return Vector3.Dot(diff, diff);
    }

    /// <summary>
    /// Safe normalize - returns zero vector if input is zero
    /// </summary>
    public static Vector3 SafeNormalize(Vector3 vector)
    {
        var length = vector.Length();
        return length > 1e-6f ? vector / length : Vector3.Zero;
    }

    /// <summary>
    /// Convert spherical coordinates to Cartesian
    /// </summary>
    public static Vector3 SphericalToCartesian(float radius, float theta, float phi)
    {
        return new Vector3(
            radius * MathF.Sin(theta) * MathF.Cos(phi),
            radius * MathF.Cos(theta),
            radius * MathF.Sin(theta) * MathF.Sin(phi)
        );
    }

    /// <summary>
    /// Convert Cartesian coordinates to spherical
    /// </summary>
    public static (float radius, float theta, float phi) CartesianToSpherical(Vector3 position)
    {
        var radius = position.Length();
        var theta = MathF.Acos(position.Y / radius);
        var phi = MathF.Atan2(position.Z, position.X);
        return (radius, theta, phi);
    }

    /// <summary>
    /// Create a look-at matrix
    /// </summary>
    public static Matrix4x4 LookAt(Vector3 eye, Vector3 target, Vector3 up)
    {
        return Matrix4x4.CreateLookAt(eye, target, up);
    }

    /// <summary>
    /// Create a perspective projection matrix
    /// </summary>
    public static Matrix4x4 Perspective(float fovY, float aspect, float nearPlane, float farPlane)
    {
        return Matrix4x4.CreatePerspectiveFieldOfView(fovY, aspect, nearPlane, farPlane);
    }

    /// <summary>
    /// Create an orthographic projection matrix
    /// </summary>
    public static Matrix4x4 Orthographic(float left, float right, float bottom, float top, float nearPlane, float farPlane)
    {
        return Matrix4x4.CreateOrthographic(right - left, top - bottom, nearPlane, farPlane);
    }

    /// <summary>
    /// Convert Matrix4x4 to float array for OpenGL
    /// </summary>
    public static float[] ToFloatArray(this Matrix4x4 matrix)
    {
        return new float[]
        {
            matrix.M11, matrix.M12, matrix.M13, matrix.M14,
            matrix.M21, matrix.M22, matrix.M23, matrix.M24,
            matrix.M31, matrix.M32, matrix.M33, matrix.M34,
            matrix.M41, matrix.M42, matrix.M43, matrix.M44
        };
    }

    /// <summary>
    /// Convert Vector3 to float array
    /// </summary>
    public static float[] ToFloatArray(this Vector3 vector)
    {
        return new float[] { vector.X, vector.Y, vector.Z };
    }

    /// <summary>
    /// Convert Vector4 to float array
    /// </summary>
    public static float[] ToFloatArray(this Vector4 vector)
    {
        return new float[] { vector.X, vector.Y, vector.Z, vector.W };
    }
}
