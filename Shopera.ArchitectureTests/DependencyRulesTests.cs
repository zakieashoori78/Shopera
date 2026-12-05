using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Shopera.Application;
using Shopera.Domain.Entities;
using Shopera.Infrastructure;
using Shopera.Infrastructure.Persistence;
using Xunit;

namespace Shopera.ArchitectureTests;

public sealed class DependencyRulesTests
{
    [Fact]
    public void Domain_DoesNotReferenceOuterShoperaLayers()
    {
        AssertDoesNotReference(typeof(Product).Assembly,
            "Shopera.Application", "Shopera.Infrastructure", "Shopera.Api");
    }

    [Fact]
    public void Application_DoesNotReferenceInfrastructureOrApi()
    {
        AssertDoesNotReference(typeof(Shopera.Application.DependencyInjection).Assembly,
            "Shopera.Infrastructure", "Shopera.Api");
    }

    [Fact]
    public void Infrastructure_DoesNotReferenceApi()
    {
        AssertDoesNotReference(typeof(Shopera.Infrastructure.DependencyInjection).Assembly,
            "Shopera.Api");
    }

    [Fact]
    public void Api_DoesNotReferenceInfrastructureInternalsThroughEfCore()
    {
        var apiAssembly = typeof(global::Program).Assembly;
        var references = apiAssembly.GetReferencedAssemblies().Select(x => x.Name).ToHashSet();
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", references);
        Assert.DoesNotContain("Microsoft.Data.SqlClient", references);
    }


    [Fact]
    public void Order_HasFilteredUniquePerUserCheckoutRequestKeyIndex()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=ShoperaModelOnly;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        using var context = new ApplicationDbContext(options);
        var order = context.Model.FindEntityType(typeof(Shopera.Domain.Entities.Order));
        Assert.NotNull(order);

        var index = order!.GetIndexes().SingleOrDefault(candidate =>
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "UserId", "CheckoutRequestKey" }));

        Assert.NotNull(index);
        Assert.True(index!.IsUnique);
        Assert.Equal("[CheckoutRequestKey] IS NOT NULL", index.GetFilter());
    }

    private static void AssertDoesNotReference(Assembly assembly, params string[] forbiddenNames)
    {
        var references = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var forbidden in forbiddenNames)
            Assert.DoesNotContain(forbidden, references);
    }
}
