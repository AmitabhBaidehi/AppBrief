using AppBrief.Contracts.Configuration;
using AppBrief.Core.Identity;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class ProductIdentityTests
{
    [Test]
    public void ProductIdentity_HasExpectedNameAndTagline()
    {
        IProductIdentity identity = ProductIdentity.Instance;

        Assert.That(identity.Name, Is.EqualTo("AppBrief"));
        Assert.That(identity.Tagline, Is.EqualTo("Discover. Understand. Document."));
    }
}
