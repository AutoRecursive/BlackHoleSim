using System.Numerics;
using BlackHoleCSharp.Core;

namespace BlackHoleCSharp.Physics;

/// <summary>
/// Represents a light ray in curved spacetime
/// </summary>
public struct Ray
{
    // Cartesian coordinates
    public double X, Y, Z;
    
    // Spherical coordinates
    public double R, Theta, Phi;
    
    // Derivatives (velocities)
    public double DR, DTheta, DPhi;
    
    // Conserved quantities
    public double E, L; // Energy and angular momentum
    
    // Trail for visualization (2D version)
    public List<Vector2> Trail;

    /// <summary>
    /// Initialize ray from position and direction
    /// </summary>
    public Ray(Vector3 position, Vector3 direction)
    {
        // Cartesian coordinates
        X = position.X;
        Y = position.Y;
        Z = position.Z;

        // Convert to spherical coordinates
        R = Math.Sqrt(X * X + Y * Y + Z * Z);
        Theta = Math.Acos(Z / R);
        Phi = Math.Atan2(Y, X);

        // Calculate derivatives in spherical coordinates
        var dx = direction.X;
        var dy = direction.Y;
        var dz = direction.Z;

        DR = Math.Sin(Theta) * Math.Cos(Phi) * dx + Math.Sin(Theta) * Math.Sin(Phi) * dy + Math.Cos(Theta) * dz;
        DTheta = (Math.Cos(Theta) * Math.Cos(Phi) * dx + Math.Cos(Theta) * Math.Sin(Phi) * dy - Math.Sin(Theta) * dz) / R;
        DPhi = (-Math.Sin(Phi) * dx + Math.Cos(Phi) * dy) / (R * Math.Sin(Theta));

        // Calculate conserved quantities
        L = R * R * Math.Sin(Theta) * DPhi;
        var f = 1.0 - PhysicsConstants.SagA_Rs / R;
        var dtDL = Math.Sqrt((DR * DR) / f + R * R * (DTheta * DTheta + Math.Sin(Theta) * Math.Sin(Theta) * DPhi * DPhi));
        E = f * dtDL;

        // Initialize trail for 2D version
        Trail = new List<Vector2> { new Vector2((float)X, (float)Y) };
    }

    /// <summary>
    /// Initialize ray for 2D simulation
    /// </summary>
    public Ray(Vector2 position, Vector2 direction)
    {
        // 2D coordinates
        X = position.X;
        Y = position.Y;
        Z = 0.0;

        // Convert to polar coordinates (2D)
        R = Math.Sqrt(X * X + Y * Y);
        Phi = Math.Atan2(Y, X);
        Theta = PhysicsConstants.HALF_PI; // Equatorial plane

        // Calculate derivatives
        DR = direction.X * Math.Cos(Phi) + direction.Y * Math.Sin(Phi);
        DPhi = (-direction.X * Math.Sin(Phi) + direction.Y * Math.Cos(Phi)) / R;
        DTheta = 0.0; // 2D simulation

        // Calculate conserved quantities
        L = R * R * DPhi;
        var f = 1.0 - PhysicsConstants.SagA_Rs / R;
        var dtDL = Math.Sqrt((DR * DR) / (f * f) + (R * R * DPhi * DPhi) / f);
        E = f * dtDL;

        // Initialize trail
        Trail = new List<Vector2> { new Vector2((float)X, (float)Y) };
    }

    /// <summary>
    /// Get current position as Vector3
    /// </summary>
    public readonly Vector3 Position => new Vector3((float)X, (float)Y, (float)Z);

    /// <summary>
    /// Get current position as Vector2 (for 2D simulation)
    /// </summary>
    public readonly Vector2 Position2D => new Vector2((float)X, (float)Y);

    /// <summary>
    /// Check if ray has crossed the event horizon
    /// </summary>
    public readonly bool HasCrossedEventHorizon(double schwarzschildRadius)
    {
        return R <= schwarzschildRadius;
    }

    /// <summary>
    /// Update Cartesian coordinates from spherical
    /// </summary>
    public void UpdateCartesianCoordinates()
    {
        X = R * Math.Sin(Theta) * Math.Cos(Phi);
        Y = R * Math.Sin(Theta) * Math.Sin(Phi);
        Z = R * Math.Cos(Theta);
    }

    /// <summary>
    /// Update Cartesian coordinates for 2D simulation
    /// </summary>
    public void UpdateCartesianCoordinates2D()
    {
        X = R * Math.Cos(Phi);
        Y = R * Math.Sin(Phi);
        Z = 0.0;
    }

    /// <summary>
    /// Add current position to trail
    /// </summary>
    public void AddToTrail()
    {
        Trail.Add(new Vector2((float)X, (float)Y));
    }

    /// <summary>
    /// Check if ray has escaped to infinity
    /// </summary>
    public readonly bool HasEscaped()
    {
        return R > PhysicsConstants.EscapeRadius;
    }
}
