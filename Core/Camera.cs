using System.Numerics;
using BlackHoleCSharp.Physics;

namespace BlackHoleCSharp.Core;

/// <summary>
/// 3D Camera system for black hole visualization
/// </summary>
public class Camera
{
    // Camera orbit parameters
    public Vector3 Target { get; set; } = Vector3.Zero; // Always look at the black hole center
    public float Radius { get; set; } = 6.34194e10f;
    public float MinRadius { get; set; } = 1e10f;
    public float MaxRadius { get; set; } = 1e12f;

    // Spherical coordinates
    public float Azimuth { get; set; } = 0.0f;
    public float Elevation { get; set; } = (float)PhysicsConstants.HALF_PI;

    // Control parameters
    public float OrbitSpeed { get; set; } = 0.01f;
    public float PanSpeed { get; set; } = 0.01f;
    public double ZoomSpeed { get; set; } = 25e9;

    // Input state
    public bool Dragging { get; set; } = false;
    public bool Panning { get; set; } = false;
    public bool Moving { get; set; } = false; // For compute shader optimization
    public double LastX { get; set; } = 0.0;
    public double LastY { get; set; } = 0.0;

    // View parameters
    public float FieldOfView { get; set; } = PhysicsConstants.ToRadians(60.0f);
    public float AspectRatio { get; set; } = 800.0f / 600.0f;
    public float NearPlane { get; set; } = 1e9f;
    public float FarPlane { get; set; } = 1e14f;

    /// <summary>
    /// Calculate camera position in world space
    /// </summary>
    public Vector3 Position
    {
        get
        {
            var clampedElevation = MathExtensions.Clamp(Elevation, 0.01f, (float)PhysicsConstants.PI - 0.01f);
            // Orbit around (0,0,0) always
            return new Vector3(
                Radius * MathF.Sin(clampedElevation) * MathF.Cos(Azimuth),
                Radius * MathF.Cos(clampedElevation),
                Radius * MathF.Sin(clampedElevation) * MathF.Sin(Azimuth)
            );
        }
    }

    /// <summary>
    /// Get camera forward direction
    /// </summary>
    public Vector3 Forward => Vector3.Normalize(Target - Position);

    /// <summary>
    /// Get camera right direction
    /// </summary>
    public Vector3 Right
    {
        get
        {
            var up = Vector3.UnitY;
            return Vector3.Normalize(Vector3.Cross(Forward, up));
        }
    }

    /// <summary>
    /// Get camera up direction
    /// </summary>
    public Vector3 Up => Vector3.Cross(Right, Forward);

    /// <summary>
    /// Get view matrix
    /// </summary>
    public Matrix4x4 ViewMatrix => MathExtensions.LookAt(Position, Target, Vector3.UnitY);

    /// <summary>
    /// Get projection matrix
    /// </summary>
    public Matrix4x4 ProjectionMatrix => MathExtensions.Perspective(FieldOfView, AspectRatio, NearPlane, FarPlane);

    /// <summary>
    /// Get combined view-projection matrix
    /// </summary>
    public Matrix4x4 ViewProjectionMatrix => ProjectionMatrix * ViewMatrix;

    /// <summary>
    /// Update camera state
    /// </summary>
    public void Update()
    {
        // Always keep target at black hole center
        Target = Vector3.Zero;
        Moving = Dragging || Panning;
    }

    /// <summary>
    /// Process mouse movement
    /// </summary>
    public void ProcessMouseMove(double x, double y)
    {
        var dx = (float)(x - LastX);
        var dy = (float)(y - LastY);

        if (Dragging && Panning)
        {
            // Pan: Shift + Left or Middle Mouse
            // Disable panning to keep camera centered on black hole
        }
        else if (Dragging && !Panning)
        {
            // Orbit: Left mouse only
            Azimuth += dx * OrbitSpeed;
            Elevation -= dy * OrbitSpeed;
            Elevation = MathExtensions.Clamp(Elevation, 0.01f, (float)PhysicsConstants.PI - 0.01f);
        }

        LastX = x;
        LastY = y;
        Update();
    }

    /// <summary>
    /// Process mouse button input
    /// </summary>
    public void ProcessMouseButton(int button, bool pressed, bool shiftPressed)
    {
        if (button == 0) // Left mouse button
        {
            if (pressed)
            {
                Dragging = true;
                Panning = false; // Disable panning so camera always orbits center
            }
            else
            {
                Dragging = false;
                Panning = false;
            }
        }
    }

    /// <summary>
    /// Process scroll wheel input
    /// </summary>
    public void ProcessScroll(double yOffset)
    {
        Radius -= (float)(yOffset * ZoomSpeed);
        Radius = MathExtensions.Clamp(Radius, MinRadius, MaxRadius);
        Update();
    }

    /// <summary>
    /// Set aspect ratio
    /// </summary>
    public void SetAspectRatio(float width, float height)
    {
        AspectRatio = width / height;
    }

    /// <summary>
    /// Get camera data for uniform buffer
    /// </summary>
    public CameraUniformData GetUniformData()
    {
        return new CameraUniformData
        {
            Position = Position,
            Right = Right,
            Up = Up,
            Forward = Forward,
            TanHalfFov = MathF.Tan(FieldOfView * 0.5f),
            Aspect = AspectRatio,
            Moving = Moving
        };
    }
}

/// <summary>
/// Camera data structure for uniform buffer
/// </summary>
public struct CameraUniformData
{
    public Vector3 Position;
    public float _pad0;
    public Vector3 Right;
    public float _pad1;
    public Vector3 Up;
    public float _pad2;
    public Vector3 Forward;
    public float _pad3;
    public float TanHalfFov;
    public float Aspect;
    public bool Moving;
    public int _pad4;
}
