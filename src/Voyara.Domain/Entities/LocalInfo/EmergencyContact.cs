using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Entities;

namespace Voyara.Domain.Entities.LocalInfo;

/// <summary>
/// An emergency number (police, ambulance, fire, tourist police or hospital) that applies to a country, a city
/// or a destination. The place is a <see cref="RuleScope"/>, the same (scope, scope id) pair that local rules use.
/// </summary>
/// <remarks>
/// The scope never changes after creation. A number for another place is a new contact. The effective contacts
/// of a destination are the contacts of the destination, of its city and of its country.
/// </remarks>
public sealed class EmergencyContact : AuditableEntity
{
    /// <summary>Maximum length of <see cref="Name"/>.</summary>
    public const int MaxNameLength = 200;

    /// <summary>Maximum length of <see cref="PhoneNumber"/>.</summary>
    public const int MaxPhoneNumberLength = 30;

    /// <summary>Maximum length of <see cref="Notes"/>.</summary>
    public const int MaxNotesLength = 1000;

    /// <summary>The kind of emergency service.</summary>
    public EmergencyType Type { get; private set; }

    /// <summary>Where the contact applies.</summary>
    public RuleScope Scope { get; private set; } = null!;

    /// <summary>Display name of the service, for example "Cairo Tourist Police".</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Phone number to call.</summary>
    public string PhoneNumber { get; private set; } = string.Empty;

    /// <summary>Optional notes, for example opening hours or the languages spoken.</summary>
    public string? Notes { get; private set; }

    private EmergencyContact()
    {
    }

    private EmergencyContact(EmergencyType type, RuleScope scope, string name, string phoneNumber, string? notes)
    {
        Type = type;
        Scope = scope;
        Name = name;
        PhoneNumber = phoneNumber;
        Notes = notes;
    }

    /// <summary>Creates an emergency contact.</summary>
    public static EmergencyContact Create(
        EmergencyType type,
        RuleScope scope,
        string name,
        string phoneNumber,
        string? notes = null)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), "Unknown emergency type.");
        }

        ArgumentNullException.ThrowIfNull(scope);
        var (validName, validPhone, validNotes) = Validate(name, phoneNumber, notes);
        return new EmergencyContact(type, scope, validName, validPhone, validNotes);
    }

    /// <summary>Changes the type, name, phone number and notes. The scope never changes.</summary>
    public void Update(EmergencyType type, string name, string phoneNumber, string? notes)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), "Unknown emergency type.");
        }

        var (validName, validPhone, validNotes) = Validate(name, phoneNumber, notes);
        Type = type;
        Name = validName;
        PhoneNumber = validPhone;
        Notes = validNotes;
    }

    private static (string Name, string Phone, string? Notes) Validate(string name, string phoneNumber, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        var trimmedName = name.Trim();
        var trimmedPhone = phoneNumber.Trim();
        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException($"Name cannot exceed {MaxNameLength} characters.", nameof(name));
        }

        if (trimmedPhone.Length > MaxPhoneNumberLength)
        {
            throw new ArgumentException($"Phone number cannot exceed {MaxPhoneNumberLength} characters.", nameof(phoneNumber));
        }

        if (trimmedNotes is { Length: > MaxNotesLength })
        {
            throw new ArgumentException($"Notes cannot exceed {MaxNotesLength} characters.", nameof(notes));
        }

        return (trimmedName, trimmedPhone, trimmedNotes);
    }
}
