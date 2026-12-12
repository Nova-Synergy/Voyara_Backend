using MediatR;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Identity;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.Identity;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Identity;
using Voyara.SharedKernel.Results;
using Voyara.Application.Abstractions;

namespace Voyara.Application.Identity.Commands.RegisterUser;

/// <summary>Creates the account, hashes the password and grants the Tourist role.</summary>
public sealed class RegisterUserCommandHandler
    : IRequestHandler<RegisterUserCommand, Result<RegisteredUserResponse>>
{
    private static readonly Error DuplicateEmail =
        Error.Conflict("Auth.EmailAlreadyRegistered", "An account with this e-mail address already exists.");

    private const string DefaultNationalityCode = "EG";
    private const string DefaultLanguage = "en";

    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result<RegisteredUserResponse>> Handle(
        RegisterUserCommand request,
        CancellationToken cancellationToken)
    {
        if (await _userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
        {
            return Result.Failure<RegisteredUserResponse>(DuplicateEmail);
        }

        var touristRole = await _roleRepository.GetByNameAsync(Roles.Tourist, cancellationToken);
        if (touristRole is null)
        {
            return Result.Failure<RegisteredUserResponse>(
                Error.Failure("Auth.RoleNotConfigured", $"The '{Roles.Tourist}' role is not configured."));
        }

        User user;
        try
        {
            user = User.Create(request.FullName, request.Email, _passwordHasher.Hash(request.Password));
        }
        catch (ArgumentException exception)
        {
            // The domain model is the final authority on what a valid name or e-mail address is.
            return Result.Failure<RegisteredUserResponse>(
                Error.Validation("Auth.InvalidRegistrationData", exception.Message));
        }

        user.AssignRole(touristRole);

        // Registration does not ask for nationality, so start from neutral defaults; the tourist changes them
        // later on the profile page. Without a profile every /profile endpoint answers 404 for the new account.
        user.CreateTouristProfile(DefaultNationalityCode, DefaultLanguage, BudgetLevel.Standard);

        _userRepository.Add(user);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // A concurrent registration inserted the same e-mail between the check above and this insert.
            // The only user-supplied unique value is the e-mail address (ids are generated), so this is a duplicate;
            // the database unique index stays the final guard.
            return Result.Failure<RegisteredUserResponse>(DuplicateEmail);
        }

        return new RegisteredUserResponse(user.Id, user.FullName, user.Email);
    }
}
