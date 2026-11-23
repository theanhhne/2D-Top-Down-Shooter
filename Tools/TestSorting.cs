using System;
using System.Text;
using UnityEngine;

public static class TestSorting
{
    public static string Check()
    {
        var sb = new StringBuilder();
        foreach (var l in SortingLayer.layers)
        {
            sb.AppendLine($"Layer: {l.name}, id={l.id}, value={l.value}");
        }
        return sb.ToString();
    }
}
