using System.Reflection;

namespace JamQuest.Tests;

internal static class EntityTestHelpers
{
    public static void SetId<T>(T entity, int id)
    {
        var property = typeof(T).GetProperty("Id")
            ?? throw new InvalidOperationException($"{typeof(T).Name} has no Id property.");

        property.SetValue(entity, id);
    }

    public static void SetPrivateProperty<T>(T entity, string propertyName, object? value)
    {
        var property = typeof(T).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"{typeof(T).Name} has no {propertyName} property.");

        property.SetValue(entity, value);
    }
}
