using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Entities.Identity;
using Voyara.Infrastructure.Persistence;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

/// <summary>
/// Builds the real EF model (no database connection is opened) to check the identity mappings against
/// the shape of the domain entities and the data a generated migration will contain.
/// </summary>
public sealed class PersistenceModelTests
{
    private static IModel BuildDesignTimeModel()
    {
        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer("Server=.;Database=model-only;Trusted_Connection=true", sql => sql.UseNetTopologySuite())
            .Options;

        using var context = new VoyaraDbContext(options);
        return context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void RoleSeed_ContainsTheThreeApplicationRolesWithFixedIds()
    {
        var role = BuildDesignTimeModel().FindEntityType(typeof(Role))!;

        var seed = role.GetSeedData()
            .ToDictionary(row => (int)row[nameof(Role.Id)]!, row => (string)row[nameof(Role.Name)]!);

        Assert.Equal(3, seed.Count);
        Assert.Equal(Roles.Tourist, seed[1]);
        Assert.Equal(Roles.TourGuide, seed[2]);
        Assert.Equal(Roles.Admin, seed[3]);
    }

    [Fact]
    public void RoleName_IsRequiredBoundedAndUnique()
    {
        var role = BuildDesignTimeModel().FindEntityType(typeof(Role))!;

        Assert.False(role.FindProperty(nameof(Role.Name))!.IsNullable);
        Assert.Equal(50, role.FindProperty(nameof(Role.Name))!.GetMaxLength());
        Assert.Contains(role.GetIndexes(), i => i.IsUnique && i.Properties.Single().Name == nameof(Role.Name));
    }

    [Fact]
    public void UserEmail_AndRefreshTokenHash_HaveUniqueIndexes()
    {
        var model = BuildDesignTimeModel();

        Assert.Contains(
            model.FindEntityType(typeof(User))!.GetIndexes(),
            i => i.IsUnique && i.Properties.Single().Name == nameof(User.Email));
        Assert.Contains(
            model.FindEntityType(typeof(RefreshToken))!.GetIndexes(),
            i => i.IsUnique && i.Properties.Single().Name == nameof(RefreshToken.TokenHash));
    }

    [Fact]
    public void RefreshToken_HasRowVersionConcurrencyToken()
    {
        var rowVersion = BuildDesignTimeModel().FindEntityType(typeof(RefreshToken))!.FindProperty("RowVersion");

        Assert.NotNull(rowVersion);
        Assert.Equal(typeof(byte[]), rowVersion!.ClrType);
        Assert.True(rowVersion.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, rowVersion.ValueGenerated);
    }

    [Fact]
    public void UserRoles_AreMappedAsManyToManyThroughUserRolesTable()
    {
        var user = BuildDesignTimeModel().FindEntityType(typeof(User))!;

        var roles = user.FindSkipNavigation(nameof(User.Roles));

        Assert.NotNull(roles);
        Assert.Equal(typeof(Role), roles!.TargetEntityType.ClrType);
    }
}
