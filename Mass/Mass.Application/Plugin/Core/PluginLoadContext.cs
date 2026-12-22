using System.Reflection;
using System.Runtime.Loader;

namespace Mass.Application.Plugin.Core;

public class PluginLoadContext(string pluginPath) : AssemblyLoadContext(isCollectible: true)
{
    private readonly AssemblyDependencyResolver _resolver = new(pluginPath);

    public Assembly LoadFromAssemblyPath()
 => LoadFromAssemblyPath(pluginPath);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var text = _resolver.ResolveAssemblyToPath(assemblyName);
        if (text == null)
        {
            return null;
        }
        return LoadFromAssemblyPath(text);
    }
}
