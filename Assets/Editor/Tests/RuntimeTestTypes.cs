using System;
using NUnit.Framework;

internal static class RuntimeTestTypes
{
    public static object CreatePanelPaths()
    {
        var method = Require("PanelRegistry").GetMethod("CreatePanelPaths", Type.EmptyTypes);
        Assert.That(method, Is.Not.Null);
        return method.Invoke(null, null);
    }

    public static Type Require(string name)
    {
        Type type = Type.GetType(name + ", GoGoGhost.Client")
            ?? Type.GetType(name + ", GoGoGhost.Shared")
            ?? Type.GetType(name + ", GoGoGhost.Framework");
        Assert.That(type, Is.Not.Null, $"未找到项目运行时类型 {name}");
        return type;
    }
}
