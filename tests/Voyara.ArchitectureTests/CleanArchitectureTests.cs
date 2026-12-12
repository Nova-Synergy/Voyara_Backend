using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;
using Voyara.Api.Controllers;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Catalog;
using Voyara.Infrastructure.Persistence;
using Voyara.SharedKernel.Entities;
using Xunit;

namespace Voyara.ArchitectureTests;

public sealed class CleanArchitectureTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(BaseEntity).Assembly;
    private static readonly Assembly DomainAssembly = typeof(Destination).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IUnitOfWork).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(VoyaraDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(BaseApiController).Assembly;

    [Fact]
    public void Domain_ShouldNotDependOn_Application_Infrastructure_Or_Api()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                ApplicationAssembly.GetName().Name!,
                InfrastructureAssembly.GetName().Name!,
                ApiAssembly.GetName().Name!,
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "MediatR")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Application_ShouldNotDependOn_Infrastructure_Or_Api()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                InfrastructureAssembly.GetName().Name!,
                ApiAssembly.GetName().Name!,
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void SharedKernel_ShouldNotDependOn_UpperLayers()
    {
        var result = Types.InAssembly(SharedKernelAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                DomainAssembly.GetName().Name!,
                ApplicationAssembly.GetName().Name!,
                InfrastructureAssembly.GetName().Name!,
                ApiAssembly.GetName().Name!)
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Controllers_ShouldInheritFrom_BaseApiController()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespaceContaining("Controllers")
            .And()
            .AreNotAbstract()
            .Should()
            .Inherit(typeof(BaseApiController))
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Controllers_ShouldNotDependOn_PersistenceImplementation()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespaceContaining("Controllers")
            .ShouldNot()
            .HaveDependencyOn("Voyara.Infrastructure.Persistence")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void DeclaredControllerResponseTypes_ShouldNotExposeDomainEntities()
    {
        var leakedTypes = ApiAssembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(BaseApiController).IsAssignableFrom(type))
            .SelectMany(controller => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .SelectMany(action => action.GetCustomAttributes<ProducesResponseTypeAttribute>())
            .Select(attribute => attribute.Type)
            .Where(type => type is not null)
            .SelectMany(ExpandResponseType)
            .Where(type => type.Namespace?.StartsWith("Voyara.Domain.Entities", StringComparison.Ordinal) == true)
            .Distinct()
            .Select(type => type.FullName)
            .ToArray();

        Assert.Empty(leakedTypes);
    }

    private static IEnumerable<Type> ExpandResponseType(Type? type)
    {
        if (type is null)
            yield break;

        if (type.IsArray)
        {
            foreach (var nested in ExpandResponseType(type.GetElementType()))
                yield return nested;
            yield break;
        }

        yield return type;
        if (!type.IsGenericType)
            yield break;

        foreach (var argument in type.GetGenericArguments())
        foreach (var nested in ExpandResponseType(argument))
            yield return nested;
    }
}
