using System.Numerics;
using System.Reflection;
using ImGuiNET;
using Raylib_cs;
using rlImGui_cs;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Persistence;
using Transform = VAES.Core.Components.Transform;

namespace VAES.Core.Editor;

public class EngineEditor
{
    private Entity? _selectedEntity;
    public bool IsPaused { get; private set; }
    public bool IsEnabled { get; private set; }

    public void Toggle()
    {
        IsEnabled = !IsEnabled;
        IsPaused = IsEnabled;
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
    }

    public void Render(World world, Action saveWorld, Action loadWorld)
    {
        if (!IsEnabled)
        {
            return;
        }

        rlImGui.Begin();
        ImGui.Begin("Vaes Editor");
        ImGui.Text("VAES Engine");
        ImGui.Text(IsPaused ? "Simulation paused" : "Simulation running");
        bool saveRequested = ImGui.Button("Save World");
        ImGui.SameLine();
        bool loadRequested = ImGui.Button("Load World");
        ImGui.Separator();
        if (ImGui.Button(IsPaused ? "Resume" : "Pause"))
        {
            TogglePause();
        }
        ImGui.End();
        RenderHierarchy(world);
        RenderInspector(world);
        rlImGui.End();
        if (saveRequested)
        {
            saveWorld();
        }

        if (loadRequested)
        {
            loadWorld();
        }
    }   

    public void ClearSelection()
    {
        _selectedEntity = null;
    }
    
    private void AddComponentWithDependencies(World world, Entity entity, Type type)
    {
        if (world.GetAllComponents(entity).ContainsKey(type))
        {
            return;
        }

        foreach (Type dependency in ComponentDependencies.GetDependencies(type))
        {
            AddComponentWithDependencies(world, entity, dependency);
        }

        object? component = Activator.CreateInstance(type);

        if (component != null)
        {
            world.AddComponent(entity, type, component);
        }
    }

    private void RenderAddComponent(World world)
    {
        if (_selectedEntity == null)
        {
           return; 
        }

        if (ImGui.Button("Add Component"))
        {
            ImGui.OpenPopup("AddComponentPopup");
        }

        if (ImGui.BeginPopup("AddComponentPopup"))
        {
            foreach (Type componentType in ComponentRegistry.GetComponentTypes())
            {
                if (world.GetAllComponents(_selectedEntity).ContainsKey(componentType))
                {
                    continue;
                }

                if (componentType == typeof(Player))
                {
                    continue;
                }

                if (ImGui.Selectable(componentType.Name))
                {
                    AddComponentWithDependencies(world, _selectedEntity, componentType);
                }
            }
            ImGui.EndPopup();
        }
    }

    private bool CanRemoveComponent(World world, Entity entity, Type type)
    {
        if (type == typeof(Player))
        {
            return false;
        }

        if (world.HasComponent<Player>(entity))
        {
            if (type == typeof(Transform) || type == typeof(Velocity))
            {
                return false;
            }
        }

        foreach (Type componentType in world.GetAllComponents(entity).Keys)
        {
            Type[] dependencies = ComponentDependencies.GetDependencies(componentType);
            if (dependencies.Contains(type))
            {
                return false;
            }
        }
        return true;
    }

    private void RenderHierarchy(World world)
    {
        ImGui.Begin("Hierarchy");
        if (IsPaused && ImGui.Button("Create Entity"))
        {
            Entity newEntity = world.CreateEntity();
            _selectedEntity = newEntity;
        }

        ImGui.Separator();
        foreach (var entity in world.GetAllEntities())
        {
            bool isSelected = _selectedEntity == entity;
            if (ImGui.Selectable($"Entity {entity.Id}", isSelected))
            {
                _selectedEntity = entity;
            }
        }

        ImGui.End();
    }

    private void RenderInspector(World world)
    {
        ImGui.Begin("Inspector");
        if (_selectedEntity == null)
        {
            ImGui.Text("No entity selected.");
            ImGui.End();
            return;
        }

        ImGui.Text($"Entity {_selectedEntity.Id}");
        ImGui.Separator();
        if (IsPaused && !world.HasComponent<Player>(_selectedEntity))
        {
            if (ImGui.Button("Delete Entity"))
            {
                world.DestroyEntity(_selectedEntity);
                _selectedEntity = null;
                ImGui.End();
                return;
            }
        }
        foreach (var component in world.GetAllComponents(_selectedEntity))
        {
            if (ImGui.CollapsingHeader(component.Key.Name))
            {
                ImGui.PushID(component.Key.Name);
                ImGui.BeginDisabled(!IsPaused);
                foreach (var property in component.Key.GetProperties())
                {
                    RenderProperty(property, component.Value);
                }
                ImGui.EndDisabled();
                if (IsPaused && CanRemoveComponent(world, _selectedEntity, component.Key))
                {
                    if (ImGui.Button("Remove Component"))
                    {
                        world.RemoveComponent(_selectedEntity, component.Key);
                    }
                }
                else
                {
                    var dependents = ComponentDependencies
                        .GetDependents(world, _selectedEntity, component.Key)
                        .Select(type => type.Name)
                        .ToArray();

                    if (dependents.Length > 0)
                    {
                        ImGui.TextDisabled($"Required by: {string.Join(", ", dependents)}");
                    }
                }
                ImGui.PopID();
            }
        }
        ImGui.Separator();
        if (IsPaused)
        {
            RenderAddComponent(world);
        }
        ImGui.End();
    }
    
    private void RenderProperty(PropertyInfo property, object component)
    {
        object? value = property.GetValue(component);

        if (value is float floatValue && property.CanWrite)
        {
            if (ImGui.InputFloat(property.Name, ref floatValue))
            {
                property.SetValue(component, floatValue);
            }
        }
        else if (value is bool boolValue && property.CanWrite)
        {
            if (ImGui.Checkbox(property.Name, ref boolValue))
            {
                property.SetValue(component, boolValue);
            }
        }
        else if (value is Vector3 vectorValue && property.CanWrite)
        {
            if (ImGui.InputFloat3(property.Name, ref vectorValue))
            {
                property.SetValue(component, vectorValue);
            }
        }
        else if (value is int intValue && property.CanWrite)
        {
            if (ImGui.InputInt(property.Name, ref intValue))
            {
                property.SetValue(component, intValue);
            }
        }
        else if (value is Enum enumValue && property.CanWrite)
        {
            string[] names = Enum.GetNames(property.PropertyType);
            int selectedIndex = Array.IndexOf(names, enumValue.ToString());

            if (ImGui.Combo(property.Name, ref selectedIndex, names, names.Length))
            {
                property.SetValue(component,
                    Enum.Parse(property.PropertyType, names[selectedIndex]));
            }
        }
        else if (value is Color colorValue && property.CanWrite)
        {
            Vector4 color = Raylib.ColorNormalize(colorValue);

            if (ImGui.ColorEdit4(property.Name, ref color))
            {
                property.SetValue(component, Raylib.ColorFromNormalized(color));
            }
        }
        else if (value is PhysicsMaterial physicsMaterial)
        {
            if (ImGui.TreeNode(property.Name))
            {
                foreach (var materialProperty in typeof(PhysicsMaterial).GetProperties())
                {
                    RenderProperty(materialProperty, physicsMaterial);
                }
                ImGui.TreePop();
            }
        }
        else
        {
            ImGui.Text($"{property.Name}: {value ?? "null"}");
        }
    }
}