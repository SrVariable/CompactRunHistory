using Godot;

namespace CompactRunHistory.UI;

public class NDragScrollStrip : Control
{
    public const float DragThreshold = 8f;

    private const float FadeSize = 40f;

    private enum Gesture { None, Pending, Horizontal, Vertical }

    private Control _content = null!;
    private NFadingEdgeMask _mask = null!;
    private Gesture _gesture;
    private Vector2 _pressPosition;

    private float MinX => Mathf.Min(0f, Size.X - _content.Size.X);

    public static NDragScrollStrip Create(Control content, float height)
    {
        var mask = NFadingEdgeMask.Create(Orientation.Horizontal, FadeSize);
        mask.AddChild(content);

        var strip = new NDragScrollStrip
        {
            _content = content,
            _mask = mask,
            // NOTE(srvariable): The mask only clips drawing. This also keeps hidden icons from taking mouse input.
            ClipContents = true,
            CustomMinimumSize = new Vector2(0, height),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Pass,
        };
        strip.AddChild(mask);
        // NOTE(srvariable): A signal instead of a _GuiInput override, because Godot never calls our overrides
        // without Godot.NET.Sdk.
        strip.Connect(Control.SignalName.GuiInput, Callable.From<InputEvent>(strip.OnGuiInput));
        mask.Connect(Control.SignalName.Resized, Callable.From(() => strip.PanBy(0f)));
        content.Connect(Control.SignalName.Resized, Callable.From(() => strip.PanBy(0f)));

        return strip;
    }

    private void OnGuiInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            if (button.Pressed)
            {
                _gesture = Gesture.Pending;
                _pressPosition = button.GlobalPosition;
            }
            else
            {
                _gesture = Gesture.None;
            }
        }
        else if (inputEvent is InputEventMouseMotion motion)
        {
            if (_gesture == Gesture.Pending)
            {
                Vector2 delta = motion.GlobalPosition - _pressPosition;
                if (delta.Length() > DragThreshold)
                {
                    _gesture = Mathf.Abs(delta.X) > Mathf.Abs(delta.Y) ? Gesture.Horizontal : Gesture.Vertical;
                }
            }
            if (_gesture == Gesture.Horizontal)
            {
                PanBy(motion.Relative.X);
                AcceptEvent();
            }
        }
    }

    private void PanBy(float deltaX)
    {
        float x = Mathf.Clamp(_content.Position.X + deltaX, MinX, 0f);
        _content.Position = new Vector2(x, _content.Position.Y);
        _mask.UpdateEdges(-x, x - MinX);
    }
}
