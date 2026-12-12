using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Identity.Commands.RegisterUser;
using Voyara.Domain.Entities.Identity;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class RegisterUserTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakeRoleRepository _roles = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly RegisterUserCommandHandler _handler;

    public RegisterUserTests()
    {
        _roles.Roles.Add(Role.Create(Roles.Tourist));
        _handler = new RegisterUserCommandHandler(_users, _roles, new FakePasswordHasher(), _unitOfWork);
    }

    private static RegisterUserCommand Command(string email = IdentityTestData.Email)
        => new("Test User", email, IdentityTestData.Password);

    [Fact]
    public async Task Register_NewEmail_CreatesTouristWithHashedPassword()
    {
        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var user = Assert.Single(_users.Users);
        Assert.Equal(IdentityTestData.Email, user.Email);
        Assert.Equal("hash:" + IdentityTestData.Password, user.PasswordHash);
        Assert.NotEqual(IdentityTestData.Password, user.PasswordHash);
        Assert.True(user.HasRole(Roles.Tourist));
        Assert.True(user.IsActive);
        Assert.Equal(user.Id, result.Value.Id);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Theory]
    [InlineData("tourist@example.com")]
    [InlineData("  TOURIST@Example.COM ")]
    public async Task Register_ExistingEmail_ReturnsConflictWithoutSaving(string email)
    {
        _users.Users.Add(IdentityTestData.CreateUser());

        var result = await _handler.Handle(Command(email), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("Auth.EmailAlreadyRegistered", result.Error.Code);
        Assert.Single(_users.Users);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Register_ConcurrentRequestsWithSameEmail_OneSucceedsOtherGetsConflict()
    {
        // Both requests pass the existence check; the database unique index rejects the second insert.
        _users.ExistsAlwaysFalse = true;
        _unitOfWork.FailOnSave = call => call == 1 ? null : new UniqueConstraintViolationException("IX_users_email");

        var results = await Task.WhenAll(
            _handler.Handle(Command(), TestContext.Current.CancellationToken),
            _handler.Handle(Command(), TestContext.Current.CancellationToken));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        var failed = Assert.Single(results, r => r.IsFailure);
        Assert.Equal(ErrorType.Conflict, failed.Error.Type);
        Assert.Equal("Auth.EmailAlreadyRegistered", failed.Error.Code);
    }

    [Fact]
    public async Task Register_PersistenceFailure_IsNotMaskedAsDuplicateEmail()
    {
        _unitOfWork.FailOnSave = _ => new InvalidOperationException("database unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _handler.Handle(Command(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Register_TouristRoleMissing_ReturnsFailureResult()
    {
        _roles.Roles.Clear();

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Failure, result.Error.Type);
        Assert.Empty(_users.Users);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Register_EmailRejectedByDomain_ReturnsValidationError()
    {
        var result = await _handler.Handle(Command("not-an-email"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Empty(_users.Users);
    }

    [Theory]
    [InlineData("short1!A")]
    [InlineData("Passw0rd!")]
    public void Validator_AcceptsPasswordsMeetingIdentityDefaults(string password)
    {
        var result = new RegisterUserCommandValidator().Validate(new RegisterUserCommand("Test User", IdentityTestData.Email, password));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Ab1!")]
    [InlineData("alllowercase1!")]
    [InlineData("ALLUPPERCASE1!")]
    [InlineData("NoDigitsHere!")]
    [InlineData("NoSymbols123")]
    public void Validator_RejectsWeakPasswords(string password)
    {
        var result = new RegisterUserCommandValidator().Validate(new RegisterUserCommand("Test User", IdentityTestData.Email, password));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("", "a@b.com")]
    [InlineData("Test User", "")]
    [InlineData("Test User", "invalid")]
    public void Validator_RejectsMissingNameOrInvalidEmail(string fullName, string email)
    {
        var result = new RegisterUserCommandValidator().Validate(new RegisterUserCommand(fullName, email, IdentityTestData.Password));

        Assert.False(result.IsValid);
    }
}
