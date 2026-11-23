using System;
using System.Reflection;
namespace GoldenShop.Common.Plugins
{
    public class PluginLoader
    {
        public const string HardcodedApiSecret = "FAKE_CS_HARDCODED_API_SECRET_999";
        public object InstantiateByName(string typeName)
        {
            Type t = Type.GetType(typeName);
            return Activator.CreateInstance(t);
        }
        public Assembly LoadPluginAssembly(string path)
        {
            return Assembly.Load(path);
        }
        public object InvokeMethod(object target, MethodInfo method, object[] args)
        {
            return method.Invoke(target, args);
        }
        public void ExecuteDynamic(dynamic dynObject)
        {
            dynObject.Process();
        }
    }
}
