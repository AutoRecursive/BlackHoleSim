using Silk.NET.Input;
using System.Numerics;

namespace BlackHoleCSharp.Core;

/// <summary>
/// Manages input from keyboard and mouse
/// </summary>
public class InputManager
{
    private IInputContext? _inputContext;
    private IMouse? _mouse;
    private IKeyboard? _keyboard;

    // Input state
    private readonly HashSet<Key> _pressedKeys = new();
    private readonly HashSet<MouseButton> _pressedMouseButtons = new();
    private Vector2 _mousePosition;
    private Vector2 _lastMousePosition;
    private Vector2 _mouseDelta;
    private float _scrollDelta;

    // Events
    public event Action<Key>? KeyPressed;
    public event Action<Key>? KeyReleased;
    public event Action<MouseButton, Vector2>? MouseButtonPressed;
    public event Action<MouseButton, Vector2>? MouseButtonReleased;
    public event Action<Vector2, Vector2>? MouseMoved; // current, delta
    public event Action<float>? MouseScrolled;

    /// <summary>
    /// Initialize input system
    /// </summary>
    public void Initialize(IInputContext inputContext)
    {
        _inputContext = inputContext;

        // Setup keyboard
        _keyboard = _inputContext.Keyboards.FirstOrDefault();
        if (_keyboard != null)
        {
            _keyboard.KeyDown += OnKeyDown;
            _keyboard.KeyUp += OnKeyUp;
        }

        // Setup mouse
        _mouse = _inputContext.Mice.FirstOrDefault();
        if (_mouse != null)
        {
            _mouse.MouseDown += OnMouseDown;
            _mouse.MouseUp += OnMouseUp;
            _mouse.MouseMove += OnMouseMove;
            _mouse.Scroll += OnMouseScroll;
        }
    }

    /// <summary>
    /// Update input state (call once per frame)
    /// </summary>
    public void Update()
    {
        _lastMousePosition = _mousePosition;
        _scrollDelta = 0.0f; // Reset scroll delta each frame
    }

    /// <summary>
    /// Check if a key is currently pressed
    /// </summary>
    public bool IsKeyPressed(Key key) => _pressedKeys.Contains(key);

    /// <summary>
    /// Check if a mouse button is currently pressed
    /// </summary>
    public bool IsMouseButtonPressed(MouseButton button) => _pressedMouseButtons.Contains(button);

    /// <summary>
    /// Get current mouse position
    /// </summary>
    public Vector2 MousePosition => _mousePosition;

    /// <summary>
    /// Get mouse movement delta since last frame
    /// </summary>
    public Vector2 MouseDelta => _mouseDelta;

    /// <summary>
    /// Get scroll wheel delta
    /// </summary>
    public float ScrollDelta => _scrollDelta;

    /// <summary>
    /// Check if Shift key is pressed
    /// </summary>
    public bool IsShiftPressed => IsKeyPressed(Key.ShiftLeft) || IsKeyPressed(Key.ShiftRight);

    /// <summary>
    /// Check if Ctrl key is pressed
    /// </summary>
    public bool IsCtrlPressed => IsKeyPressed(Key.ControlLeft) || IsKeyPressed(Key.ControlRight);

    /// <summary>
    /// Check if Alt key is pressed
    /// </summary>
    public bool IsAltPressed => IsKeyPressed(Key.AltLeft) || IsKeyPressed(Key.AltRight);

    private void OnKeyDown(IKeyboard keyboard, Key key, int scancode)
    {
        _pressedKeys.Add(key);
        KeyPressed?.Invoke(key);
    }

    private void OnKeyUp(IKeyboard keyboard, Key key, int scancode)
    {
        _pressedKeys.Remove(key);
        KeyReleased?.Invoke(key);
    }

    private void OnMouseDown(IMouse mouse, MouseButton button)
    {
        _pressedMouseButtons.Add(button);
        MouseButtonPressed?.Invoke(button, _mousePosition);
    }

    private void OnMouseUp(IMouse mouse, MouseButton button)
    {
        _pressedMouseButtons.Remove(button);
        MouseButtonReleased?.Invoke(button, _mousePosition);
    }

    private void OnMouseMove(IMouse mouse, Vector2 position)
    {
        _mousePosition = position;
        _mouseDelta = _mousePosition - _lastMousePosition;
        MouseMoved?.Invoke(_mousePosition, _mouseDelta);
    }

    private void OnMouseScroll(IMouse mouse, ScrollWheel scrollWheel)
    {
        _scrollDelta = scrollWheel.Y;
        MouseScrolled?.Invoke(_scrollDelta);
    }

    /// <summary>
    /// Set mouse cursor mode
    /// </summary>
    public void SetCursorMode(CursorMode mode)
    {
        if (_mouse != null)
        {
            _mouse.Cursor.CursorMode = mode;
        }
    }

    /// <summary>
    /// Cleanup input resources
    /// </summary>
    public void Dispose()
    {
        if (_keyboard != null)
        {
            _keyboard.KeyDown -= OnKeyDown;
            _keyboard.KeyUp -= OnKeyUp;
        }

        if (_mouse != null)
        {
            _mouse.MouseDown -= OnMouseDown;
            _mouse.MouseUp -= OnMouseUp;
            _mouse.MouseMove -= OnMouseMove;
            _mouse.Scroll -= OnMouseScroll;
        }
    }
}
