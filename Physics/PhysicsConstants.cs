using System.Numerics;

namespace BlackHoleCSharp.Physics;

/// <summary>
/// Physical constants used in the black hole simulation
/// </summary>
public static class PhysicsConstants
{
    /// <summary>
    /// Speed of light in vacuum (m/s)
    /// </summary>
    public const double C = 299792458.0;

    /// <summary>
    /// Gravitational constant (m³/kg⋅s²)
    /// </summary>
    public const double G = 6.67430e-11;

    /// <summary>
    /// Sagittarius A* black hole mass (kg)
    /// </summary>
    public const double SagA_Mass = 8.54e36;

    /// <summary>
    /// Schwarzschild radius of Sagittarius A* (m)
    /// </summary>
    public static readonly double SagA_Rs = 2.0 * G * SagA_Mass / (C * C);

    /// <summary>
    /// Step size for geodesic integration (m)
    /// </summary>
    public const double D_Lambda = 1e7;

    /// <summary>
    /// Escape radius for ray tracing (m)
    /// </summary>
    public const double EscapeRadius = 1e30;

    /// <summary>
    /// Mathematical constants
    /// </summary>
    public const double PI = Math.PI;
    public const double TWO_PI = 2.0 * Math.PI;
    public const double HALF_PI = Math.PI / 2.0;

    /// <summary>
    /// Convert degrees to radians
    /// </summary>
    public static float ToRadians(float degrees) => degrees * (float)PI / 180.0f;

    /// <summary>
    /// Convert radians to degrees
    /// </summary>
    public static float ToDegrees(float radians) => radians * 180.0f / (float)PI;

    /// <summary>
    /// Calculate Schwarzschild radius for a given mass
    /// </summary>
    public static double SchwarzschildRadius(double mass) => 2.0 * G * mass / (C * C);
}
