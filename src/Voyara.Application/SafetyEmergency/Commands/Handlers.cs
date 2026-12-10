using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.SafetyEmergency.Commands;

/// <summary>Handles <see cref="CreateSafetyGuideCommand"/>.</summary>
public sealed class CreateSafetyGuideCommandHandler : IRequestHandler<CreateSafetyGuideCommand, Result<Guid>>
{
    private readonly ISafetyGuideRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public CreateSafetyGuideCommandHandler(ISafetyGuideRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateSafetyGuideCommand request, CancellationToken cancellationToken)
    {
        var guide = SafetyGuide.Create(request.Title, request.Steps);
        _repository.Add(guide);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return guide.Id;
    }
}

/// <summary>Handles <see cref="UpdateSafetyGuideCommand"/>.</summary>
public sealed class UpdateSafetyGuideCommandHandler : IRequestHandler<UpdateSafetyGuideCommand, Result>
{
    private readonly ISafetyGuideRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public UpdateSafetyGuideCommandHandler(ISafetyGuideRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(UpdateSafetyGuideCommand request, CancellationToken cancellationToken)
    {
        var guide = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (guide is null)
        {
            return Result.Failure(SafetyEmergencyErrors.GuideNotFound(request.Id));
        }

        guide.Update(request.Title, request.Steps);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="DeleteSafetyGuideCommand"/> (soft delete).</summary>
public sealed class DeleteSafetyGuideCommandHandler : IRequestHandler<DeleteSafetyGuideCommand, Result>
{
    private readonly ISafetyGuideRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public DeleteSafetyGuideCommandHandler(ISafetyGuideRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(DeleteSafetyGuideCommand request, CancellationToken cancellationToken)
    {
        var guide = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (guide is null)
        {
            return Result.Failure(SafetyEmergencyErrors.GuideNotFound(request.Id));
        }

        guide.IsDeleted = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="CreateEmbassyContactCommand"/>.</summary>
public sealed class CreateEmbassyContactCommandHandler : IRequestHandler<CreateEmbassyContactCommand, Result<Guid>>
{
    private readonly IEmbassyContactRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public CreateEmbassyContactCommandHandler(IEmbassyContactRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateEmbassyContactCommand request, CancellationToken cancellationToken)
    {
        var embassy = EmbassyContact.Create(
            request.Name, request.HostCountryCode, request.RepresentedNationalityCode, request.PhoneNumber, request.Address);
        _repository.Add(embassy);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return embassy.Id;
    }
}

/// <summary>Handles <see cref="UpdateEmbassyContactCommand"/>.</summary>
public sealed class UpdateEmbassyContactCommandHandler : IRequestHandler<UpdateEmbassyContactCommand, Result>
{
    private readonly IEmbassyContactRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public UpdateEmbassyContactCommandHandler(IEmbassyContactRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(UpdateEmbassyContactCommand request, CancellationToken cancellationToken)
    {
        var embassy = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (embassy is null)
        {
            return Result.Failure(SafetyEmergencyErrors.EmbassyNotFound(request.Id));
        }

        embassy.Update(request.Name, request.PhoneNumber, request.Address);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="DeleteEmbassyContactCommand"/> (soft delete).</summary>
public sealed class DeleteEmbassyContactCommandHandler : IRequestHandler<DeleteEmbassyContactCommand, Result>
{
    private readonly IEmbassyContactRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public DeleteEmbassyContactCommandHandler(IEmbassyContactRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(DeleteEmbassyContactCommand request, CancellationToken cancellationToken)
    {
        var embassy = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (embassy is null)
        {
            return Result.Failure(SafetyEmergencyErrors.EmbassyNotFound(request.Id));
        }

        embassy.IsDeleted = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="CreateEmergencyContactCommand"/>.</summary>
public sealed class CreateEmergencyContactCommandHandler : IRequestHandler<CreateEmergencyContactCommand, Result<Guid>>
{
    private readonly IEmergencyContactRepository _repository;
    private readonly ISafetyScopeLookup _scopeLookup;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public CreateEmergencyContactCommandHandler(
        IEmergencyContactRepository repository, ISafetyScopeLookup scopeLookup, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _scopeLookup = scopeLookup;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        var scope = SafetyScopeParser.Parse(request.ScopeType, request.ScopeId);
        if (scope.IsFailure)
        {
            return Result.Failure<Guid>(scope.Error);
        }

        if (!await _scopeLookup.ExistsAsync(scope.Value, cancellationToken))
        {
            return Result.Failure<Guid>(SafetyEmergencyErrors.ScopeTargetNotFound);
        }

        var contact = EmergencyContact.Create(request.Type, scope.Value, request.Name, request.PhoneNumber, request.Notes);
        _repository.Add(contact);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return contact.Id;
    }
}

/// <summary>Handles <see cref="UpdateEmergencyContactCommand"/>.</summary>
public sealed class UpdateEmergencyContactCommandHandler : IRequestHandler<UpdateEmergencyContactCommand, Result>
{
    private readonly IEmergencyContactRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public UpdateEmergencyContactCommandHandler(IEmergencyContactRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(UpdateEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (contact is null)
        {
            return Result.Failure(SafetyEmergencyErrors.ContactNotFound(request.Id));
        }

        contact.Update(request.Type, request.Name, request.PhoneNumber, request.Notes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="DeleteEmergencyContactCommand"/> (soft delete).</summary>
public sealed class DeleteEmergencyContactCommandHandler : IRequestHandler<DeleteEmergencyContactCommand, Result>
{
    private readonly IEmergencyContactRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public DeleteEmergencyContactCommandHandler(IEmergencyContactRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(DeleteEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (contact is null)
        {
            return Result.Failure(SafetyEmergencyErrors.ContactNotFound(request.Id));
        }

        contact.IsDeleted = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(SafetyEmergencyErrors.CacheTag, cancellationToken);
        return Result.Success();
    }
}
