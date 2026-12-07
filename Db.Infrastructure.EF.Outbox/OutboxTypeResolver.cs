using System.Collections.Concurrent;
using System.Reflection;

namespace Db.Infrastructure.EF.Outbox;

/// <summary>
/// Resolves event entity types stored in the outbox <c>message_entry.event_type</c> column.
/// </summary>
/// <remarks>
/// <see cref="Type.GetType(string)"/> only searches the calling assembly and the core library, so it returns
/// <see langword="null"/> when the type lives in an assembly that is not loaded yet. It also fails when an
/// assembly-qualified name keeps a version that no longer matches the deployed assembly (for example after a
/// deployment). The resolver falls back to searching the loaded assemblies by the type full name and to loading
/// the assembly by its simple name, ignoring version, culture and public key token.
/// </remarks>
internal static class OutboxTypeResolver
{
    private static readonly ConcurrentDictionary<string, Type> Cache = new(StringComparer.Ordinal);

    /// <summary>
    /// Resolves a type by a full name or an assembly-qualified name.
    /// </summary>
    /// <returns>The resolved type or <see langword="null"/> when it cannot be found.</returns>
    public static Type? Resolve(string? typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
            return null;

        if (Cache.TryGetValue(typeName, out var cachedType))
            return cachedType;

        var resolvedType = ResolveCore(typeName);

        // Negative results are not cached so that a type from a not-yet-loaded assembly can be resolved later.
        if (resolvedType is not null)
            Cache.TryAdd(typeName, resolvedType);

        return resolvedType;
    }

    private static Type? ResolveCore(string typeName)
    {
        // Fast path: handles assembly-qualified names of the already loaded assemblies.
        var type = TryGetType(typeName);
        if (type is not null)
            return type;

        var (fullName, assemblyName) = SplitTypeName(typeName);

        // The version/culture/public key token of the stored name may be outdated, so match by the type full name.
        type = FindInLoadedAssemblies(fullName, assemblyName)
            ?? FindInLoadedAssemblies(fullName, assemblyName: null);
        if (type is not null)
            return type;

        // The assembly may not be loaded yet: load it by the simple name and search again.
        if (assemblyName is null)
            return null;

        var assembly = TryLoadAssembly(assemblyName);
        return assembly?.GetType(fullName, throwOnError: false, ignoreCase: false);
    }

    private static Type? TryGetType(string typeName)
    {
        try
        {
            return Type.GetType(typeName, throwOnError: false);
        }
        catch (Exception ex) when (ex is FileNotFoundException
            or FileLoadException
            or BadImageFormatException
            or TypeLoadException
            or ArgumentException)
        {
            return null;
        }
    }

    private static Type? FindInLoadedAssemblies(string fullName, string? assemblyName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
                continue;

            if (assemblyName is not null
                && !string.Equals(assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
                continue;

            var type = assembly.GetType(fullName, throwOnError: false, ignoreCase: false);
            if (type is not null)
                return type;
        }

        return null;
    }

    private static Assembly? TryLoadAssembly(string assemblyName)
    {
        try
        {
            return Assembly.Load(new AssemblyName(assemblyName));
        }
        catch (Exception ex) when (ex is FileNotFoundException
            or FileLoadException
            or BadImageFormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Splits an assembly-qualified type name into the type full name and the assembly simple name.
    /// Commas inside generic type arguments (square brackets) are ignored.
    /// </summary>
    private static (string FullName, string? AssemblyName) SplitTypeName(string typeName)
    {
        var depth = 0;

        for (var i = 0; i < typeName.Length; i++)
        {
            switch (typeName[i])
            {
                case '[':
                    depth++;
                    break;
                case ']':
                    depth--;
                    break;
                case ',' when depth == 0:
                    var fullName = typeName[..i].Trim();
                    var assemblyPart = typeName[(i + 1)..];
                    var assemblyName = assemblyPart.Split(',')[0].Trim();
                    return (fullName, assemblyName.Length == 0 ? null : assemblyName);
            }
        }

        return (typeName.Trim(), null);
    }
}
