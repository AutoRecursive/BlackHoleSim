using System.Numerics;

namespace BlackHoleCSharp.Physics;

/// <summary>
/// Represents a black hole with its physical properties
/// </summary>
public class BlackHole
{
    /// <summary>
    /// Position of the black hole
    /// </summary>
    public Vector3 Position { get; set; }

    /// <summary>
    /// Mass of the black hole (kg)
    /// </summary>
    public double Mass { get; set; }

    /// <summary>
    /// Visual radius for rendering (m)
    /// </summary>
    public double Radius { get; set; }

    /// <summary>
    /// Schwarzschild radius (event horizon) (m)
    /// </summary>
    public double SchwarzschildRadius { get; private set; }

    /// <summary>
    /// Color for rendering
    /// </summary>
    public Vector4 Color { get; set; } = new Vector4(0.0f, 0.0f, 0.0f, 1.0f); // Black

    /// <summary>
    /// Create a black hole
    /// </summary>
    public BlackHole(Vector3 position, double mass)
    {
        Position = position;
        Mass = mass;
        SchwarzschildRadius = PhysicsConstants.SchwarzschildRadius(mass);
        Radius = SchwarzschildRadius; // Visual radius equals event horizon
    }

    /// <summary>
    /// Check if a point is inside the event horizon
    /// </summary>
    public bool IsInsideEventHorizon(Vector3 point)
    {
        var distance = Vector3.Distance(point, Position);
        return distance < SchwarzschildRadius;
    }

    /// <summary>
    /// Check if a point is inside the event horizon (double precision)
    /// </summary>
    public bool IsInsideEventHorizon(double x, double y, double z)
    {
        var dx = x - Position.X;
        var dy = y - Position.Y;
        var dz = z - Position.Z;
        var distanceSquared = dx * dx + dy * dy + dz * dz;
        return distanceSquared < SchwarzschildRadius * SchwarzschildRadius;
    }

    /// <summary>
    /// Calculate gravitational acceleration at a point
    /// </summary>
    public Vector3 CalculateGravitationalAcceleration(Vector3 point, double testMass)
    {
        var displacement = Position - point;
        var distance = displacement.Length();
        
        if (distance < 1e-6) return Vector3.Zero; // Avoid division by zero
        
        var force = PhysicsConstants.G * Mass * testMass / (distance * distance);
        var direction = Vector3.Normalize(displacement);
        
        return direction * (float)(force / testMass);
    }

    /// <summary>
    /// Calculate tidal force at a point
    /// </summary>
    public Vector3 CalculateTidalForce(Vector3 point, Vector3 testDirection, double testMass)
    {
        var displacement = Position - point;
        var distance = displacement.Length();
        
        if (distance < 1e-6) return Vector3.Zero;
        
        var r = displacement / distance;
        var tidalAcceleration = 2.0 * PhysicsConstants.G * Mass / Math.Pow(distance, 3);
        
        // Tidal force along the test direction
        var radialComponent = Vector3.Dot(testDirection, r);
        var tidalForce = (float)(tidalAcceleration * testMass) * (3.0f * radialComponent * r - testDirection);
        
        return tidalForce;
    }

    /// <summary>
    /// Get the photon sphere radius (1.5 * Schwarzschild radius)
    /// </summary>
    public double PhotonSphereRadius => 1.5 * SchwarzschildRadius;

    /// <summary>
    /// Get the innermost stable circular orbit (ISCO) radius (3 * Schwarzschild radius)
    /// </summary>
    public double ISCORadius => 3.0 * SchwarzschildRadius;

    /// <summary>
    /// Calculate escape velocity at a given distance
    /// </summary>
    public double CalculateEscapeVelocity(double distance)
    {
        if (distance <= SchwarzschildRadius) return PhysicsConstants.C; // Speed of light at event horizon
        return Math.Sqrt(2.0 * PhysicsConstants.G * Mass / distance);
    }

    /// <summary>
    /// Calculate orbital velocity for a circular orbit at given distance
    /// </summary>
    public double CalculateOrbitalVelocity(double distance)
    {
        if (distance <= SchwarzschildRadius) return 0.0; // No stable orbits inside event horizon
        return Math.Sqrt(PhysicsConstants.G * Mass / distance);
    }

    /// <summary>
    /// Calculate time dilation factor at a given distance
    /// </summary>
    public double CalculateTimeDilation(double distance)
    {
        if (distance <= SchwarzschildRadius) return 0.0; // Time stops at event horizon
        return Math.Sqrt(1.0 - SchwarzschildRadius / distance);
    }

    /// <summary>
    /// Calculate redshift factor at a given distance
    /// </summary>
    public double CalculateRedshift(double distance)
    {
        if (distance <= SchwarzschildRadius) return double.PositiveInfinity;
        return 1.0 / Math.Sqrt(1.0 - SchwarzschildRadius / distance) - 1.0;
    }

    /// <summary>
    /// Get object data for uniform buffer
    /// </summary>
    public ObjectData GetObjectData()
    {
        return new ObjectData
        {
            PosRadius = new Vector4(Position, (float)Radius),
            Color = Color,
            Mass = (float)Mass
        };
    }
}

/// <summary>
/// Sagittarius A* black hole (supermassive black hole at the center of our galaxy)
/// </summary>
public static class SagittariusA
{
    public static BlackHole Create()
    {
        return new BlackHole(Vector3.Zero, PhysicsConstants.SagA_Mass);
    }
}
