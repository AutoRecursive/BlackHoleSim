using System.Numerics;

namespace BlackHoleCSharp.Physics;

/// <summary>
/// Represents a celestial object (star, planet, etc.)
/// </summary>
public class CelestialObject
{
    /// <summary>
    /// Position of the object
    /// </summary>
    public Vector3 Position { get; set; }

    /// <summary>
    /// Velocity of the object
    /// </summary>
    public Vector3 Velocity { get; set; }

    /// <summary>
    /// Mass of the object (kg)
    /// </summary>
    public double Mass { get; set; }

    /// <summary>
    /// Radius of the object (m)
    /// </summary>
    public double Radius { get; set; }

    /// <summary>
    /// Color for rendering
    /// </summary>
    public Vector4 Color { get; set; }

    /// <summary>
    /// Whether the object is affected by gravity
    /// </summary>
    public bool IsAffectedByGravity { get; set; } = true;

    /// <summary>
    /// Whether the object affects other objects with gravity
    /// </summary>
    public bool AffectsOthersWithGravity { get; set; } = true;

    /// <summary>
    /// Create a celestial object
    /// </summary>
    public CelestialObject(Vector3 position, double mass, double radius, Vector4 color)
    {
        Position = position;
        Mass = mass;
        Radius = radius;
        Color = color;
        Velocity = Vector3.Zero;
    }

    /// <summary>
    /// Create a celestial object with initial velocity
    /// </summary>
    public CelestialObject(Vector3 position, Vector3 velocity, double mass, double radius, Vector4 color)
    {
        Position = position;
        Velocity = velocity;
        Mass = mass;
        Radius = radius;
        Color = color;
    }

    /// <summary>
    /// Update object position based on velocity
    /// </summary>
    public void UpdatePosition(double deltaTime)
    {
        Position += Velocity * (float)deltaTime;
    }

    /// <summary>
    /// Apply gravitational force from another object
    /// </summary>
    public void ApplyGravitationalForce(CelestialObject other, double deltaTime)
    {
        if (!IsAffectedByGravity || !other.AffectsOthersWithGravity || other == this)
            return;

        var displacement = other.Position - Position;
        var distance = displacement.Length();

        if (distance < 1e-6) return; // Avoid division by zero

        var force = PhysicsConstants.G * Mass * other.Mass / (distance * distance);
        var acceleration = force / Mass;
        var direction = Vector3.Normalize(displacement);

        Velocity += direction * (float)(acceleration * deltaTime);
    }

    /// <summary>
    /// Apply gravitational force from a black hole
    /// </summary>
    public void ApplyGravitationalForce(BlackHole blackHole, double deltaTime)
    {
        if (!IsAffectedByGravity) return;

        var acceleration = blackHole.CalculateGravitationalAcceleration(Position, Mass);
        Velocity += acceleration * (float)deltaTime;
    }

    /// <summary>
    /// Check collision with another object
    /// </summary>
    public bool CollidesWith(CelestialObject other)
    {
        var distance = Vector3.Distance(Position, other.Position);
        return distance <= (Radius + other.Radius);
    }

    /// <summary>
    /// Check collision with a black hole
    /// </summary>
    public bool CollidesWithBlackHole(BlackHole blackHole)
    {
        return blackHole.IsInsideEventHorizon(Position);
    }

    /// <summary>
    /// Calculate orbital velocity around a central mass at current distance
    /// </summary>
    public double CalculateOrbitalVelocity(Vector3 centralPosition, double centralMass)
    {
        var distance = Vector3.Distance(Position, centralPosition);
        return Math.Sqrt(PhysicsConstants.G * centralMass / distance);
    }

    /// <summary>
    /// Set circular orbital velocity around a central mass
    /// </summary>
    public void SetCircularOrbit(Vector3 centralPosition, double centralMass, Vector3 orbitNormal)
    {
        var displacement = Position - centralPosition;
        var distance = displacement.Length();
        var orbitalSpeed = CalculateOrbitalVelocity(centralPosition, centralMass);
        
        var radialDirection = Vector3.Normalize(displacement);
        var tangentialDirection = Vector3.Normalize(Vector3.Cross(orbitNormal, radialDirection));
        
        Velocity = tangentialDirection * (float)orbitalSpeed;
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

    /// <summary>
    /// Create a star object
    /// </summary>
    public static CelestialObject CreateStar(Vector3 position, double mass = 1.98892e30, double radius = 6.96e8)
    {
        return new CelestialObject(position, mass, radius, new Vector4(1.0f, 1.0f, 0.0f, 1.0f)); // Yellow
    }

    /// <summary>
    /// Create a planet object
    /// </summary>
    public static CelestialObject CreatePlanet(Vector3 position, double mass = 5.972e24, double radius = 6.371e6)
    {
        return new CelestialObject(position, mass, radius, new Vector4(0.0f, 0.5f, 1.0f, 1.0f)); // Blue
    }

    /// <summary>
    /// Create a test particle (massless for visualization)
    /// </summary>
    public static CelestialObject CreateTestParticle(Vector3 position, double radius = 1e6)
    {
        var particle = new CelestialObject(position, 0.0, radius, new Vector4(1.0f, 0.0f, 0.0f, 1.0f)); // Red
        particle.AffectsOthersWithGravity = false; // Test particles don't affect others
        return particle;
    }
}

/// <summary>
/// Object data structure for uniform buffer
/// </summary>
public struct ObjectData
{
    public Vector4 PosRadius; // xyz = position, w = radius
    public Vector4 Color;     // rgba = color
    public float Mass;        // mass in kg
    public Vector3 _padding;  // padding for alignment
}
