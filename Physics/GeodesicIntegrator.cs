using System.Numerics;

namespace BlackHoleCSharp.Physics;

/// <summary>
/// Integrates geodesic equations in Schwarzschild spacetime
/// </summary>
public static class GeodesicIntegrator
{
    /// <summary>
    /// Perform one RK4 integration step for 3D geodesic
    /// </summary>
    public static void RK4Step3D(ref Ray ray, double dLambda, double schwarzschildRadius)
    {
        // Get derivatives
        GeodesicRHS3D(ray, schwarzschildRadius, out var d1, out var d2);

        // Simple Euler step (can be improved to full RK4)
        ray.R += dLambda * d1.X;
        ray.Theta += dLambda * d1.Y;
        ray.Phi += dLambda * d1.Z;
        ray.DR += dLambda * d2.X;
        ray.DTheta += dLambda * d2.Y;
        ray.DPhi += dLambda * d2.Z;

        // Update Cartesian coordinates
        ray.UpdateCartesianCoordinates();
    }

    /// <summary>
    /// Perform one RK4 integration step for 2D geodesic
    /// </summary>
    public static void RK4Step2D(ref Ray ray, double dLambda, double schwarzschildRadius)
    {
        // Store initial state
        var y0 = new double[] { ray.R, ray.Phi, ray.DR, ray.DPhi };
        var k1 = new double[4];
        var k2 = new double[4];
        var k3 = new double[4];
        var k4 = new double[4];
        var temp = new double[4];

        // k1
        GeodesicRHS2D(ray, schwarzschildRadius, k1);

        // k2
        AddState(y0, k1, dLambda / 2.0, temp);
        var r2 = ray;
        r2.R = temp[0]; r2.Phi = temp[1]; r2.DR = temp[2]; r2.DPhi = temp[3];
        GeodesicRHS2D(r2, schwarzschildRadius, k2);

        // k3
        AddState(y0, k2, dLambda / 2.0, temp);
        var r3 = ray;
        r3.R = temp[0]; r3.Phi = temp[1]; r3.DR = temp[2]; r3.DPhi = temp[3];
        GeodesicRHS2D(r3, schwarzschildRadius, k3);

        // k4
        AddState(y0, k3, dLambda, temp);
        var r4 = ray;
        r4.R = temp[0]; r4.Phi = temp[1]; r4.DR = temp[2]; r4.DPhi = temp[3];
        GeodesicRHS2D(r4, schwarzschildRadius, k4);

        // Final update
        ray.R += (dLambda / 6.0) * (k1[0] + 2 * k2[0] + 2 * k3[0] + k4[0]);
        ray.Phi += (dLambda / 6.0) * (k1[1] + 2 * k2[1] + 2 * k3[1] + k4[1]);
        ray.DR += (dLambda / 6.0) * (k1[2] + 2 * k2[2] + 2 * k3[2] + k4[2]);
        ray.DPhi += (dLambda / 6.0) * (k1[3] + 2 * k2[3] + 2 * k3[3] + k4[3]);

        // Update Cartesian coordinates
        ray.UpdateCartesianCoordinates2D();
    }

    /// <summary>
    /// Calculate right-hand side of geodesic equations for 3D
    /// </summary>
    private static void GeodesicRHS3D(Ray ray, double rs, out Vector3 d1, out Vector3 d2)
    {
        var r = ray.R;
        var theta = ray.Theta;
        var dr = ray.DR;
        var dtheta = ray.DTheta;
        var dphi = ray.DPhi;
        var f = 1.0 - rs / r;
        var dtDL = ray.E / f;

        d1 = new Vector3((float)dr, (float)dtheta, (float)dphi);

        var d2x = -(rs / (2.0 * r * r)) * f * dtDL * dtDL
                + (rs / (2.0 * r * r * f)) * dr * dr
                + r * (dtheta * dtheta + Math.Sin(theta) * Math.Sin(theta) * dphi * dphi);

        var d2y = -2.0 * dr * dtheta / r + Math.Sin(theta) * Math.Cos(theta) * dphi * dphi;

        var d2z = -2.0 * dr * dphi / r - 2.0 * Math.Cos(theta) / Math.Sin(theta) * dtheta * dphi;

        d2 = new Vector3((float)d2x, (float)d2y, (float)d2z);
    }

    /// <summary>
    /// Calculate right-hand side of geodesic equations for 2D
    /// </summary>
    private static void GeodesicRHS2D(Ray ray, double rs, double[] rhs)
    {
        var r = ray.R;
        var dr = ray.DR;
        var dphi = ray.DPhi;
        var E = ray.E;

        var f = 1.0 - rs / r;

        // dr/dλ = dr
        rhs[0] = dr;
        // dφ/dλ = dphi
        rhs[1] = dphi;

        // d²r/dλ² from Schwarzschild null geodesic
        var dtDL = E / f;
        rhs[2] = -(rs / (2 * r * r)) * f * (dtDL * dtDL)
               + (rs / (2 * r * r * f)) * (dr * dr)
               + (r - rs) * (dphi * dphi);

        // d²φ/dλ² = -2*(dr * dphi) / r
        rhs[3] = -2.0 * dr * dphi / r;
    }

    /// <summary>
    /// Add two states with a factor
    /// </summary>
    private static void AddState(double[] a, double[] b, double factor, double[] output)
    {
        for (int i = 0; i < 4; i++)
        {
            output[i] = a[i] + b[i] * factor;
        }
    }

    /// <summary>
    /// Check if ray crosses the equatorial plane (for accretion disk)
    /// </summary>
    public static bool CrossesEquatorialPlane(Vector3 oldPos, Vector3 newPos, float innerRadius, float outerRadius)
    {
        var crossed = oldPos.Y * newPos.Y < 0.0f;
        var r = MathF.Sqrt(newPos.X * newPos.X + newPos.Z * newPos.Z);
        return crossed && (r >= innerRadius && r <= outerRadius);
    }

    /// <summary>
    /// Check if ray intersects with an object
    /// </summary>
    public static bool IntersectsObject(Vector3 rayPosition, Vector3 objectCenter, float objectRadius)
    {
        return Vector3.Distance(rayPosition, objectCenter) <= objectRadius;
    }
}
