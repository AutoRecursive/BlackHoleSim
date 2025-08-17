using System.Numerics;
using BlackHoleCSharp.Rendering;

namespace BlackHoleCSharp.Physics;

/// <summary>
/// Represents an accretion disk around a black hole
/// </summary>
public class AccretionDisk
{
    /// <summary>
    /// Center of the accretion disk (usually the black hole position)
    /// </summary>
    public Vector3 Center { get; set; }

    /// <summary>
    /// Inner radius of the disk (usually just outside the event horizon)
    /// </summary>
    public float InnerRadius { get; set; }

    /// <summary>
    /// Outer radius of the disk
    /// </summary>
    public float OuterRadius { get; set; }

    /// <summary>
    /// Thickness of the disk
    /// </summary>
    public float Thickness { get; set; }

    /// <summary>
    /// Number of rays for rendering quality
    /// </summary>
    public float NumRays { get; set; }

    /// <summary>
    /// Temperature at the inner edge (Kelvin)
    /// </summary>
    public float InnerTemperature { get; set; }

    /// <summary>
    /// Temperature at the outer edge (Kelvin)
    /// </summary>
    public float OuterTemperature { get; set; }

    /// <summary>
    /// Disk rotation direction (1 for prograde, -1 for retrograde)
    /// </summary>
    public float RotationDirection { get; set; } = 1.0f;

    /// <summary>
    /// Angular velocity of the disk
    /// </summary>
    public float AngularVelocity { get; set; }

    /// <summary>
    /// Create an accretion disk
    /// </summary>
    public AccretionDisk(Vector3 center, float innerRadius, float outerRadius)
    {
        Center = center;
        InnerRadius = innerRadius;
        OuterRadius = outerRadius;
        Thickness = 1e9f; // Default thickness
        NumRays = 2.0f;
        
        // Default temperatures (typical for stellar-mass black holes)
        InnerTemperature = 1e7f; // 10 million Kelvin
        OuterTemperature = 1e4f; // 10 thousand Kelvin
        
        AngularVelocity = 0.1f; // Slow rotation for visualization
    }

    /// <summary>
    /// Create an accretion disk for a specific black hole
    /// </summary>
    public static AccretionDisk CreateForBlackHole(BlackHole blackHole)
    {
        var innerRadius = (float)(blackHole.SchwarzschildRadius * 2.2); // Just outside event horizon
        var outerRadius = (float)(blackHole.SchwarzschildRadius * 5.2); // Arbitrary outer boundary
        
        return new AccretionDisk(blackHole.Position, innerRadius, outerRadius);
    }

    /// <summary>
    /// Check if a point is within the disk
    /// </summary>
    public bool ContainsPoint(Vector3 point)
    {
        var displacement = point - Center;
        var radialDistance = MathF.Sqrt(displacement.X * displacement.X + displacement.Z * displacement.Z);
        var verticalDistance = MathF.Abs(displacement.Y);
        
        return radialDistance >= InnerRadius && 
               radialDistance <= OuterRadius && 
               verticalDistance <= Thickness / 2.0f;
    }

    /// <summary>
    /// Check if a ray crosses the equatorial plane within the disk bounds
    /// </summary>
    public bool CrossesEquatorialPlane(Vector3 oldPos, Vector3 newPos)
    {
        // Check if the ray crossed the Y=0 plane
        var crossed = oldPos.Y * newPos.Y < 0.0f;
        if (!crossed) return false;

        // Check if the crossing point is within the disk radii
        var radialDistance = MathF.Sqrt(newPos.X * newPos.X + newPos.Z * newPos.Z);
        return radialDistance >= InnerRadius && radialDistance <= OuterRadius;
    }

    /// <summary>
    /// Calculate temperature at a given radius using a power law
    /// </summary>
    public float CalculateTemperature(float radius)
    {
        if (radius < InnerRadius) return InnerTemperature;
        if (radius > OuterRadius) return OuterTemperature;

        // Power law: T ∝ r^(-3/4) for thin disk
        var radiusRatio = radius / InnerRadius;
        var temperatureRatio = MathF.Pow(radiusRatio, -0.75f);
        return InnerTemperature * temperatureRatio;
    }

    /// <summary>
    /// Calculate disk color based on temperature (blackbody radiation)
    /// </summary>
    public Vector3 CalculateDiskColor(float radius)
    {
        var temperature = CalculateTemperature(radius);
        return BlackbodyColor(temperature);
    }

    /// <summary>
    /// Calculate disk color with distance-based intensity
    /// </summary>
    public Vector4 CalculateDiskColor(Vector3 position)
    {
        var displacement = position - Center;
        var radius = MathF.Sqrt(displacement.X * displacement.X + displacement.Z * displacement.Z);
        
        var color = CalculateDiskColor(radius);
        var normalizedRadius = (radius - InnerRadius) / (OuterRadius - InnerRadius);
        var intensity = 1.0f - normalizedRadius; // Brighter towards the center
        
        return new Vector4(color * intensity, intensity);
    }

    /// <summary>
    /// Convert temperature to RGB color using blackbody radiation approximation
    /// </summary>
    private static Vector3 BlackbodyColor(float temperature)
    {
        // Simplified blackbody color calculation
        // This is an approximation for visualization purposes
        
        temperature = Math.Clamp(temperature, 1000f, 40000f);
        
        float red, green, blue;
        
        // Red component
        if (temperature >= 6600f)
        {
            red = 1.0f;
        }
        else
        {
            red = MathF.Pow(temperature / 6600f, 0.4f);
        }
        
        // Green component
        if (temperature >= 6600f)
        {
            green = MathF.Pow((temperature - 6600f) / (40000f - 6600f), -0.5f);
        }
        else if (temperature >= 1000f)
        {
            green = MathF.Pow((temperature - 1000f) / (6600f - 1000f), 0.2f);
        }
        else
        {
            green = 0.0f;
        }
        
        // Blue component
        if (temperature >= 19000f)
        {
            blue = 1.0f;
        }
        else if (temperature >= 1000f)
        {
            blue = MathF.Pow((temperature - 1000f) / (19000f - 1000f), 2.0f);
        }
        else
        {
            blue = 0.0f;
        }
        
        return new Vector3(red, green, blue);
    }

    /// <summary>
    /// Update disk rotation
    /// </summary>
    public void Update(float deltaTime)
    {
        // Update any time-dependent properties here
        // For now, this is just a placeholder for future animations
    }

    /// <summary>
    /// Get disk data for uniform buffer
    /// </summary>
    public DiskUniformData GetUniformData()
    {
        return new DiskUniformData
        {
            InnerRadius = InnerRadius,
            OuterRadius = OuterRadius,
            NumRays = NumRays,
            Thickness = Thickness
        };
    }

    /// <summary>
    /// Calculate orbital velocity at a given radius (Keplerian motion)
    /// </summary>
    public float CalculateOrbitalVelocity(float radius, double centralMass)
    {
        return MathF.Sqrt((float)(PhysicsConstants.G * centralMass / radius));
    }

    /// <summary>
    /// Calculate the relativistic correction factor for orbital motion
    /// </summary>
    public float CalculateRelativisticCorrection(float radius, double schwarzschildRadius)
    {
        var rs = (float)schwarzschildRadius;
        return MathF.Sqrt(1.0f - rs / radius);
    }
}
