using System;
namespace GoldenShop.Core.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AuditLogAttribute : Attribute
    {
        public string ActionName { get; }
        public int SeverityLevel { get; }
        public AuditLogAttribute(string actionName, int severityLevel = 1)
        {
            ActionName = actionName;
            SeverityLevel = severityLevel;
        }
    }
}
