using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Input;
using Silk.NET.Maths;
using System.Numerics;
using BlackHoleCSharp.Physics;
using BlackHoleCSharp.Rendering;

namespace BlackHoleCSharp.Core;

/// <summary>
/// Main application class for the black hole simulation
/// </summary>
public class BlackHoleApplication : IDisposable
{
    private IWindow? _window;
    private GL? _gl;
    private IInputContext? _inputContext;
    
    // Core systems
    private InputManager? _inputManager;
    private RenderEngine? _renderEngine;
    private Camera? _camera;
    private SpacetimeGrid? _spacetimeGrid;
    
    // Simulation objects
    private BlackHole? _blackHole;
    private AccretionDisk? _accretionDisk;
    private readonly List<CelestialObject> _celestialObjects = new();
    
    // 2D simulation (alternative mode)
    private BlackHole2D? _blackHole2D;
    private bool _is2DMode = false;
    
    // Simulation state
    private bool _gravityEnabled = false;
    private bool _showGrid = true;
    private double _lastTime = 0.0;
    private int _frameCount = 0;
    private double _lastFPSTime = 0.0;

    // Window settings
    private const int WindowWidth = 800;
    private const int WindowHeight = 600;
    private const string WindowTitle = "Black Hole Simulation - C# + Silk.NET";

    public void Run()
    {
        var options = WindowOptions.Default;
        options.Size = new Vector2D<int>(WindowWidth, WindowHeight);
        options.Title = WindowTitle;
        options.VSync = true;

        _window = Window.Create(options);
        
        _window.Load += OnLoad;
        _window.Update += OnUpdate;
        _window.Render += OnRender;
        _window.Resize += OnResize;
        _window.Closing += OnClosing;

        _window.Run();
    }

    private void OnLoad()
    {
        _gl = _window!.CreateOpenGL();
        _inputContext = _window.CreateInput();
        
        // Initialize core systems
        _inputManager = new InputManager();
        _inputManager.Initialize(_inputContext);
        
        _renderEngine = new RenderEngine(_gl);
        _camera = new Camera();
        _spacetimeGrid = new SpacetimeGrid(_gl, _renderEngine._bufferManager);
        
        // Load shaders
        var shaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Shaders");
        _renderEngine.LoadShaders(shaderPath);
        
        // Initialize simulation objects
        InitializeSimulation();
        
        // Setup input callbacks
        SetupInputCallbacks();
        
        Console.WriteLine("Black Hole Simulation - C# + Silk.NET");
        Console.WriteLine("Controls: Mouse=Orbit, Scroll=Zoom, G=Gravity, R=Grid, ESC=Exit");
    }

    private void InitializeSimulation()
    {
        // Create Sagittarius A* black hole
        _blackHole = SagittariusA.Create();
        
        // Create accretion disk
        _accretionDisk = AccretionDisk.CreateForBlackHole(_blackHole);
        
        // Create celestial objects matching the original C++ version
        // Star 1: Yellow star at (4e11, 0, 0) with solar mass
        var star1 = new CelestialObject(
            new Vector3(4e11f, 0.0f, 0.0f),
            1.98892e30, // Solar mass
            4e10f,      // Radius (40 billion meters for visibility)
            new Vector4(1.0f, 1.0f, 0.0f, 1.0f) // Yellow
        );

        // Star 2: Red star at (0, 0, 4e11) with solar mass
        var star2 = new CelestialObject(
            new Vector3(0.0f, 0.0f, 4e11f),
            1.98892e30, // Solar mass
            4e10f,      // Radius (40 billion meters for visibility)
            new Vector4(1.0f, 0.0f, 0.0f, 1.0f) // Red
        );

        _celestialObjects.Add(star1);
        _celestialObjects.Add(star2);

        // Add the black hole as a renderable object (matches original C++ setup)
        var blackHoleObject = new CelestialObject(
            _blackHole.Position,
            _blackHole.Mass,
            (float)_blackHole.SchwarzschildRadius,
            new Vector4(0.0f, 0.0f, 0.0f, 1.0f) // Black
        );
        blackHoleObject.AffectsOthersWithGravity = false; // Gravity handled by BlackHole class
        blackHoleObject.IsAffectedByGravity = false;
        _celestialObjects.Add(blackHoleObject);
        
        // Initialize 2D simulation (disabled for performance)
        _blackHole2D = null;
        
        // Set initial camera position
        _camera!.SetAspectRatio(WindowWidth, WindowHeight);
    }

    private void SetupInputCallbacks()
    {
        _inputManager!.KeyPressed += OnKeyPressed;
        _inputManager.MouseButtonPressed += OnMouseButtonPressed;
        _inputManager.MouseButtonReleased += OnMouseButtonReleased;
        _inputManager.MouseMoved += OnMouseMoved;
        _inputManager.MouseScrolled += OnMouseScrolled;
    }

    private void OnUpdate(double deltaTime)
    {
        _inputManager?.Update();
        
        // Update FPS counter
        _frameCount++;
        if (deltaTime - _lastFPSTime >= 1.0)
        {
            var fps = _frameCount / (deltaTime - _lastFPSTime);
            _window!.Title = $"{WindowTitle} - FPS: {fps:F1}";
            _frameCount = 0;
            _lastFPSTime = deltaTime;
        }
        
        if (_is2DMode)
        {
            _blackHole2D?.Update(deltaTime);
        }
        else
        {
            // Update 3D simulation
            Update3DSimulation(deltaTime);
        }
        
        _lastTime = deltaTime;
    }

    private void Update3DSimulation(double deltaTime)
    {
        _camera?.Update();
        
        // Update gravity simulation
        if (_gravityEnabled)
        {
            UpdateGravity(deltaTime);
        }
        
        // Update accretion disk
        _accretionDisk?.Update((float)deltaTime);
        
        // Regenerate spacetime grid
        if (_showGrid)
        {
            _spacetimeGrid?.GenerateGrid(_celestialObjects, _blackHole);
        }
    }

    private void UpdateGravity(double deltaTime)
    {
        // Apply gravitational forces between objects
        for (int i = 0; i < _celestialObjects.Count; i++)
        {
            var obj1 = _celestialObjects[i];
            
            // Apply force from black hole
            if (_blackHole != null)
            {
                obj1.ApplyGravitationalForce(_blackHole, deltaTime);
            }
            
            // Apply forces from other objects
            for (int j = 0; j < _celestialObjects.Count; j++)
            {
                if (i != j)
                {
                    obj1.ApplyGravitationalForce(_celestialObjects[j], deltaTime);
                }
            }
            
            // Update position
            obj1.UpdatePosition(deltaTime);
            
            // Check for collisions with black hole
            if (_blackHole != null && obj1.CollidesWithBlackHole(_blackHole))
            {
                // Object absorbed by black hole - could remove or handle collision here
            }
        }
    }

    private void OnRender(double deltaTime)
    {
        _renderEngine?.Clear(0.0f, 0.0f, 0.0f, 1.0f);
        
        try
        {
            if (_is2DMode)
            {
                _blackHole2D?.Render();
            }
            else
            {
                Render3D();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Render error: {ex.Message}");
            // Switch back to 3D mode if 2D mode fails
            if (_is2DMode)
            {
                Console.WriteLine("Switching back to 3D mode due to 2D render error");
                _is2DMode = false;
            }
        }
    }

    private void Render3D()
    {
        if (_renderEngine == null || _camera == null) return;
        
        // Update uniform buffers
        _renderEngine.UpdateCameraUBO(_camera);
        
        if (_accretionDisk != null)
        {
            var diskData = _accretionDisk.GetUniformData();
            _renderEngine.UpdateDiskUBO(diskData.InnerRadius, diskData.OuterRadius, diskData.NumRays, diskData.Thickness);
        }
        
        var objectData = _celestialObjects.Select(obj => obj.GetObjectData()).ToArray();
        _renderEngine.UpdateObjectsUBO(objectData);
        
        // Dispatch compute shader for ray tracing
        _renderEngine.DispatchCompute(_camera);
        
        // Render fullscreen quad with ray-traced result
        _renderEngine.RenderFullscreenQuad();
        
        // Render spacetime grid overlay
        if (_showGrid && _spacetimeGrid != null)
        {
            var gridShader = _renderEngine._shaderManager.GetProgram("grid");
            if (gridShader != 0)
            {
                _spacetimeGrid.Render(gridShader, _camera.ViewProjectionMatrix);
            }
        }
    }

    private void OnResize(Vector2D<int> newSize)
    {
        _renderEngine?.SetViewport(newSize.X, newSize.Y);
        _camera?.SetAspectRatio(newSize.X, newSize.Y);
    }

    private void OnClosing()
    {
        Dispose();
    }

    // Input event handlers
    private void OnKeyPressed(Key key)
    {
        switch (key)
        {
            case Key.Escape:
                _window?.Close();
                break;
            case Key.G:
                _gravityEnabled = !_gravityEnabled;
                break;
            case Key.R:
                _showGrid = !_showGrid;
                break;
            case Key.Number2:
                // 2D mode disabled for performance
                break;
        }
    }

    private void OnMouseButtonPressed(MouseButton button, Vector2 position)
    {
        if (!_is2DMode && button == MouseButton.Left)
        {
            _camera?.ProcessMouseButton(0, true, _inputManager?.IsShiftPressed ?? false);
        }
    }

    private void OnMouseButtonReleased(MouseButton button, Vector2 position)
    {
        if (!_is2DMode && button == MouseButton.Left)
        {
            _camera?.ProcessMouseButton(0, false, _inputManager?.IsShiftPressed ?? false);
        }
    }

    private void OnMouseMoved(Vector2 position, Vector2 delta)
    {
        if (!_is2DMode)
        {
            _camera?.ProcessMouseMove(position.X, position.Y);
        }
    }

    private void OnMouseScrolled(float delta)
    {
        if (!_is2DMode)
        {
            _camera?.ProcessScroll(delta);
        }
    }

    public void Dispose()
    {
        _blackHole2D?.Dispose();
        _spacetimeGrid?.Dispose();
        _renderEngine?.Dispose();
        _inputManager?.Dispose();
        _gl?.Dispose();
        _inputContext?.Dispose();
        _window?.Dispose();
    }
}
