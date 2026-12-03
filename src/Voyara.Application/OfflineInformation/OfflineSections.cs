namespace Voyara.Application.OfflineInformation;

/// <summary>The optional parts of offline content a caller can ask for.</summary>
[Flags]
public enum OfflineSections
{
    /// <summary>No section.</summary>
    None = 0,

    /// <summary>Local rules that apply to a destination.</summary>
    Rules = 1,

    /// <summary>City transport linked to a destination, with routes and stations.</summary>
    Transportation = 2,

    /// <summary>Safety guides.</summary>
    SafetyGuides = 4,

    /// <summary>Embassy contacts.</summary>
    EmbassyContacts = 8,

    /// <summary>Published awareness articles.</summary>
    AwarenessArticles = 16,

    /// <summary>Every section.</summary>
    All = Rules | Transportation | SafetyGuides | EmbassyContacts | AwarenessArticles
}
