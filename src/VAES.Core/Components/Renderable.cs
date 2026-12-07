using Raylib_cs;

namespace VAES.Core.Components;

public class Renderable
{
    public Color Color { get; set; } = Color.White;
    public bool IsVisible { get; set; } = true;
}