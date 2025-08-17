# Black Hole Simulation - C# + Silk.NET

A real-time 3D black hole simulation implementing general relativity physics using C# and Silk.NET for high-performance GPU rendering.

## Features

- **Physically Accurate**: Implements Schwarzschild geodesic equations for light ray tracing
- **GPU Accelerated**: Uses compute shaders for high-performance ray tracing
- **Real-time Visualization**: Interactive 3D camera with smooth controls
- **Spacetime Curvature**: Visual representation of curved spacetime grid
- **Accretion Disk**: Realistic accretion disk with temperature-based coloring
- **Adaptive Quality**: Dynamic resolution scaling for optimal performance

## Physics

This simulation accurately models:
- Schwarzschild metric for black hole spacetime
- Geodesic equations for light ray propagation
- Gravitational lensing effects
- Event horizon visualization
- Spacetime curvature effects

## Controls

- **Mouse Drag**: Orbit camera around black hole
- **Mouse Scroll**: Zoom in/out
- **G Key**: Toggle gravity simulation
- **R Key**: Toggle spacetime grid rendering
- **ESC**: Exit application

## Requirements

- .NET 8.0 or later
- OpenGL 4.3+ compatible graphics card
- Windows, Linux, or macOS

## Building

```bash
dotnet build
dotnet run
```

## Performance Optimizations

- Adaptive resolution based on camera movement
- Efficient texture reallocation
- Optimized compute shader dispatch
- Reduced ray tracing steps during interaction

## Technical Details

- **Language**: C# with .NET 8
- **Graphics**: Silk.NET OpenGL bindings
- **Compute**: OpenGL compute shaders
- **Physics**: Runge-Kutta 4th order integration
- **Rendering**: Modern OpenGL pipeline

## Project Structure

```
BlackHoleCSharp/
├── Core/           # Application framework and camera
├── Physics/        # Black hole physics and calculations
├── Rendering/      # OpenGL rendering engine
├── Shaders/        # GLSL compute and rendering shaders
└── Program.cs      # Entry point
```

## License

This project is a C# port of the original C++ black hole simulation, maintaining full physical accuracy while leveraging modern .NET performance optimizations.
