using System.Numerics;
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
                    Color color = renderable.Color;
                    if (world.HasComponent<Combustible>(entity))
                    {
                        Combustible combustible = world.GetComponent<Combustible>(entity);
                        if (combustible.IsBurning)
                        {
                            color = Color.Orange;
                        }

                        if (combustible.Fuel <= 0)
                        {
                            color = Color.DarkGray;
                        }

                        if (world.HasComponent<Moisture>(entity))
                        {
                            Moisture moisture = world.GetComponent<Moisture>(entity);
                            if (moisture.Level >= 0.7f)
                            {
                                color = Color.Blue;
                            }
                        }
                    }
                    Raylib.DrawCubeV(transform.Position, transform.Scale, color); 
                }
            }
        }
    }

    public void RenderTemperatures(World world, Camera3D camera)
    {
        foreach (Entity entity in world.GetEntitiesWith<Temperature>())
        {
            if (world.HasComponent<Transform>(entity))
            {
                Temperature temperature = world.GetComponent<Temperature>(entity);
                Transform transform = world.GetComponent<Transform>(entity);
                Vector3 textPosition = new Vector3(transform.Position.X, transform.Position.Y + transform.Scale.Y / 2 + 2f, transform.Position.Z);
                Vector2 screenPosition = Raylib.GetWorldToScreen(textPosition, camera);
                string text = $"{temperature.Celsius:F1} °C";
                if (world.HasComponent<Moisture>(entity))
                {
                    Moisture moisture = world.GetComponent<Moisture>(entity);
                    text += $"\nMoisture: {moisture.Level * 100.0f:F1}%";
                }

                if (world.HasComponent<Npc>(entity))
                {
                    Npc npc = world.GetComponent<Npc>(entity);
                    text += $"\nState: {npc.State}";
                }
                int fontsize = 25;
                int textWidth = Raylib.MeasureText(text, fontsize);
                Raylib.DrawText(text, (int)screenPosition.X - textWidth / 2, (int)screenPosition.Y, fontsize, Color.White);
            }
           
        }
    }
}