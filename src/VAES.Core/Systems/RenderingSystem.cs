using Raylib_cs;
using VAES.Core.Components;
using VAES.Core.ECS;
using Transform = VAES.Core.Components.Transform;

namespace VAES.Core.Systems;

public class RenderingSystem
{
    public void Render(World world)
    {
        foreach (Entity entity in world.GetEntitiesWith<Renderable>())
        {
            if (world.HasComponent<Transform>(entity))
            {
                Transform transform = world.GetComponent<Transform>(entity);
                Renderable renderable = world.GetComponent<Renderable>(entity);
                if (renderable.IsVisible)
                {
                    Raylib.DrawCubeV(transform.Position, transform.Scale, renderable.Color); 
                }
            }
        }
    }
}