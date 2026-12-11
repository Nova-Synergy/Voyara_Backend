using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Repositories.Culture_Rules;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CultureRules.Commands;

/// <summary>Cache tag shared by every cached culture and rules query.</summary>
internal static class CultureRuleCache
{
    public const string Tag = "culture-rules";
}

/// <summary>Loads a rule of the given kind; a rule of another kind is reported as not found.</summary>
internal static class RuleLoader
{
    public static async Task<(LocalRule? Rule, Error? Error)> LoadAsync(
        ILocalRuleRepository repository, RuleKind kind, Guid id, CancellationToken ct)
    {
        var rule = await repository.GetByIdAsync(id, ct);
        if (rule is null || !RuleKinds.Contains(kind, rule.Type))
        {
            return (null, CultureRuleErrors.NotFound(id));
        }

        return (rule, null);
    }
}

/// <summary>Handles <see cref="CreateLocalRuleCommand"/>.</summary>
public sealed class CreateLocalRuleCommandHandler : IRequestHandler<CreateLocalRuleCommand, Result<Guid>>
{
    private readonly ILocalRuleRepository _repository;
    private readonly IRuleScopeLookup _scopeLookup;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public CreateLocalRuleCommandHandler(
        ILocalRuleRepository repository, IRuleScopeLookup scopeLookup, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _scopeLookup = scopeLookup;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateLocalRuleCommand request, CancellationToken cancellationToken)
    {
        if (!RuleKinds.Contains(request.Kind, request.Type))
        {
            return Result.Failure<Guid>(CultureRuleErrors.TypeNotInKind);
        }

        var scope = RuleScopeParser.Parse(request.ScopeType, request.ScopeId);
        if (scope.IsFailure)
        {
            return Result.Failure<Guid>(scope.Error);
        }

        if (!await _scopeLookup.ExistsAsync(scope.Value, cancellationToken))
        {
            return Result.Failure<Guid>(CultureRuleErrors.ScopeTargetNotFound);
        }

        var translation = LocalRuleTranslation.Create(request.LanguageCode, request.Title, request.Content);
        if (translation.IsFailure)
        {
            return Result.Failure<Guid>(translation.Error);
        }

        var rule = LocalRule.Create(request.Type, scope.Value, request.IsOfficial, request.Source, translation.Value);
        if (rule.IsFailure)
        {
            return Result.Failure<Guid>(rule.Error);
        }

        _repository.Add(rule.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(CultureRuleCache.Tag, cancellationToken);

        return rule.Value.Id;
    }
}

/// <summary>Handles <see cref="UpdateLocalRuleCommand"/>.</summary>
public sealed class UpdateLocalRuleCommandHandler : IRequestHandler<UpdateLocalRuleCommand, Result>
{
    private readonly ILocalRuleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public UpdateLocalRuleCommandHandler(ILocalRuleRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(UpdateLocalRuleCommand request, CancellationToken cancellationToken)
    {
        var (rule, error) = await RuleLoader.LoadAsync(_repository, request.Kind, request.Id, cancellationToken);
        if (rule is null)
        {
            return Result.Failure(error!);
        }

        if (!RuleKinds.Contains(request.Kind, request.Type))
        {
            return Result.Failure(CultureRuleErrors.TypeNotInKind);
        }

        var updated = rule.Update(request.Type, request.IsOfficial, request.Source);
        if (updated.IsFailure)
        {
            return Result.Failure(updated.Error);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(CultureRuleCache.Tag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="SetLocalRuleTranslationCommand"/>.</summary>
public sealed class SetLocalRuleTranslationCommandHandler : IRequestHandler<SetLocalRuleTranslationCommand, Result>
{
    private readonly ILocalRuleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public SetLocalRuleTranslationCommandHandler(ILocalRuleRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(SetLocalRuleTranslationCommand request, CancellationToken cancellationToken)
    {
        var (rule, error) = await RuleLoader.LoadAsync(_repository, request.Kind, request.Id, cancellationToken);
        if (rule is null)
        {
            return Result.Failure(error!);
        }

        var translation = LocalRuleTranslation.Create(request.LanguageCode, request.Title, request.Content);
        if (translation.IsFailure)
        {
            return Result.Failure(translation.Error);
        }

        var exists = rule.Translations.Any(t =>
            string.Equals(t.LanguageCode, translation.Value.LanguageCode, StringComparison.OrdinalIgnoreCase));
        var result = exists ? rule.ReplaceTranslation(translation.Value) : rule.AddTranslation(translation.Value);
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(CultureRuleCache.Tag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="RemoveLocalRuleTranslationCommand"/>.</summary>
public sealed class RemoveLocalRuleTranslationCommandHandler : IRequestHandler<RemoveLocalRuleTranslationCommand, Result>
{
    private readonly ILocalRuleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public RemoveLocalRuleTranslationCommandHandler(ILocalRuleRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(RemoveLocalRuleTranslationCommand request, CancellationToken cancellationToken)
    {
        var (rule, error) = await RuleLoader.LoadAsync(_repository, request.Kind, request.Id, cancellationToken);
        if (rule is null)
        {
            return Result.Failure(error!);
        }

        var result = rule.RemoveTranslation(request.LanguageCode);
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(CultureRuleCache.Tag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="MarkLocalRuleReviewedCommand"/>.</summary>
public sealed class MarkLocalRuleReviewedCommandHandler : IRequestHandler<MarkLocalRuleReviewedCommand, Result>
{
    private readonly ILocalRuleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public MarkLocalRuleReviewedCommandHandler(ILocalRuleRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(MarkLocalRuleReviewedCommand request, CancellationToken cancellationToken)
    {
        var (rule, error) = await RuleLoader.LoadAsync(_repository, request.Kind, request.Id, cancellationToken);
        if (rule is null)
        {
            return Result.Failure(error!);
        }

        rule.MarkAsReviewed();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(CultureRuleCache.Tag, cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="DeleteLocalRuleCommand"/> (soft delete).</summary>
public sealed class DeleteLocalRuleCommandHandler : IRequestHandler<DeleteLocalRuleCommand, Result>
{
    private readonly ILocalRuleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    /// <summary>Creates the handler.</summary>
    public DeleteLocalRuleCommandHandler(ILocalRuleRepository repository, IUnitOfWork unitOfWork, ICacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(DeleteLocalRuleCommand request, CancellationToken cancellationToken)
    {
        var (rule, error) = await RuleLoader.LoadAsync(_repository, request.Kind, request.Id, cancellationToken);
        if (rule is null)
        {
            return Result.Failure(error!);
        }

        rule.IsDeleted = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByTagAsync(CultureRuleCache.Tag, cancellationToken);
        return Result.Success();
    }
}
