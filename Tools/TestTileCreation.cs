using System;
using System.Text;
using System.Reflection;
using UnityEditor.Tilemaps;

public static class TestTileCreation
{
    public static string InspectParamType()
    {
        var sb = new StringBuilder();
        foreach (var method in typeof(GridPaletteUtility).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
        {
            if (method.Name == "CreateNewPalette")
            {
                sb.AppendLine($"Method: {method.Name}");
                foreach (var p in method.GetParameters())
                {
                    sb.AppendLine($"  Param: {p.Name}, type={p.ParameterType.FullName}, isEnum={p.ParameterType.IsEnum}");
                    if (p.ParameterType.IsEnum)
                    {
                        sb.AppendLine($"    Enum values: {string.Join(", ", Enum.GetNames(p.ParameterType))}");
                    }
                }
                break;
            }
        }
        return sb.ToString();
    }
}
