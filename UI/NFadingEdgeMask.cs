using Godot;

namespace CompactRunHistory.UI;

public class NFadingEdgeMask : TextureRect
{
    private Gradient _gradient = null!;
    private Orientation _orientation;
    private float _fadeSize;

    // NOTE(srvariable): Don't use it inside another NFadingEdgeMask or any node with ClipChildren set,
    // because Godot can't nest clip_children nodes and it would render blank.
    public static NFadingEdgeMask Create(Orientation orientation, float fadeSize)
    {
        var gradient = new Gradient
        {
            Offsets = [0f, 0.1f, 0.9f, 1f],
            Colors = [Colors.White, Colors.White, Colors.White, Colors.White],
            InterpolationMode = Gradient.InterpolationModeEnum.Cubic,
        };

        var mask = new NFadingEdgeMask()
        {
            _gradient = gradient,
            _orientation = orientation,
            _fadeSize = fadeSize,
            Texture = new GradientTexture2D
            {
                Gradient = gradient,
                FillTo = orientation == Orientation.Horizontal ? new Vector2(1, 0) : new Vector2(0, 1),
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            ClipChildren = ClipChildrenMode.Only,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        mask.SetAnchorsPreset(LayoutPreset.FullRect);

        return mask;
    }

    public void UpdateEdges(float hiddenStart, float hiddenEnd)
    {
        float length = _orientation == Orientation.Horizontal ? Size.X : Size.Y;
        if (length <= 0f)
        {
            return;
        }

        float fade = Mathf.Min(_fadeSize / length, 0.5f);
        _gradient.SetOffset(1, fade);
        _gradient.SetOffset(2, 1f - fade);

        _gradient.SetColor(0, EdgeColor(hiddenStart));
        _gradient.SetColor(3, EdgeColor(hiddenEnd));
    }

    private Color EdgeColor(float hiddenPixels) => Colors.White with { A = 1f - Mathf.Clamp(hiddenPixels / _fadeSize, 0f, 1f) };
}
