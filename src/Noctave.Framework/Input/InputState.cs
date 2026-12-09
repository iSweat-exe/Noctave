using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Noctave.Framework.Input;

/// <summary>Per-frame snapshot of mouse/keyboard input, with the mouse already converted to virtual UI coordinates.</summary>
public sealed class InputState
{
    private KeyboardState _keys, _prevKeys;
    private MouseState _mouse, _prevMouse;
    private readonly StringBuilder _typed = new();
    private readonly StringBuilder _typedFrame = new();

    public Vector2 Mouse { get; private set; }
    public Vector2 MouseDelta { get; private set; }
    public bool LeftDown => _mouse.LeftButton == ButtonState.Pressed;
    public bool LeftPressed => LeftDown && _prevMouse.LeftButton == ButtonState.Released;
    public bool LeftReleased => !LeftDown && _prevMouse.LeftButton == ButtonState.Pressed;
    public bool RightPressed => _mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;
    public int Wheel => _mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue;
    public bool MouseActive { get; private set; }

    public bool Ctrl => _keys.IsKeyDown(Keys.LeftControl) || _keys.IsKeyDown(Keys.RightControl);
    public bool Shift => _keys.IsKeyDown(Keys.LeftShift) || _keys.IsKeyDown(Keys.RightShift);
    public bool Alt => _keys.IsKeyDown(Keys.LeftAlt) || _keys.IsKeyDown(Keys.RightAlt);

    public bool IsDown(Keys k) => _keys.IsKeyDown(k);
    public bool Pressed(Keys k) => _keys.IsKeyDown(k) && _prevKeys.IsKeyUp(k);
    public bool Released(Keys k) => _keys.IsKeyUp(k) && _prevKeys.IsKeyDown(k);

    /// <summary>Keys that went down this frame (allocation-free enumeration through the caller's span).</summary>
    public int GetPressedKeys(Span<Keys> into)
    {
        int n = 0;
        foreach (var k in _keys.GetPressedKeys())
            if (_prevKeys.IsKeyUp(k) && n < into.Length) into[n++] = k;
        return n;
    }

    /// <summary>Text typed this frame (from the window's text input event).</summary>
    public string TypedText => _typedFrame.ToString();
    public bool HasTypedText => _typedFrame.Length > 0;

    public void OnTextInput(char c)
    {
        if (!char.IsControl(c)) _typed.Append(c);
    }

    public void Update(float scale, float offsetX, float offsetY)
    {
        _prevKeys = _keys;
        _prevMouse = _mouse;
        _keys = Keyboard.GetState();
        _mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        var prev = Mouse;
        Mouse = new Vector2((_mouse.X - offsetX) / scale, (_mouse.Y - offsetY) / scale);
        MouseDelta = Mouse - prev;
        MouseActive = true;
        _typedFrame.Clear();
        _typedFrame.Append(_typed);
        _typed.Clear();
    }
}
