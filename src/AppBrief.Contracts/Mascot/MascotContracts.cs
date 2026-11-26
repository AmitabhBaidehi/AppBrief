namespace AppBrief.Contracts.Mascot;

/// <summary>
/// Defined operational states for the AppBrief mascot widget (FR-MAS-02, Section 17.5).
/// </summary>
public enum MascotState
{
    /// <summary>
    /// Default resting state with breathing and blink animation.
    /// </summary>
    Idle,

    /// <summary>
    /// Occasional head tilt, wave, or inspection triggered after user inactivity.
    /// </summary>
    RandomIdle,

    /// <summary>
    /// Active code or database extraction in progress (animated orange visor sweep).
    /// </summary>
    Scanning,

    /// <summary>
    /// AI-assisted synthesis or generation active (thinking animation).
    /// </summary>
    Generating,

    /// <summary>
    /// Operation successfully completed (joyful bounce and curved happy eyes).
    /// </summary>
    Success,

    /// <summary>
    /// Unresolved reference, low-confidence finding, or warning detected.
    /// </summary>
    Warning
}

/// <summary>Small gesture selected during an idle interval.</summary>
public enum MascotIdleGesture
{
    HeadTilt,
    Wave,
    BlueprintInspection
}

/// <summary>
/// Centralized service controlling mascot state and contextual messaging (FR-MAS-01, Section 17.7).
/// </summary>
public interface IMascotService
{
    /// <summary>
    /// Current visual and behavioral state of the mascot.
    /// </summary>
    MascotState CurrentState { get; }

    /// <summary>
    /// Current contextual message or tooltip.
    /// </summary>
    string? CurrentTooltip { get; }

    /// <summary>The gesture selected for the current random-idle interval.</summary>
    MascotIdleGesture CurrentIdleGesture { get; }

    /// <summary>
    /// Indicates whether the operating-system motion setting permits decorative animation.
    /// </summary>
    bool IsAnimationEnabled { get; }

    /// <summary>Whether the mascot widget is visible.</summary>
    bool IsVisible { get; set; }

    /// <summary>Whether the widget is in its compact presentation.</summary>
    bool IsMinimized { get; set; }

    /// <summary>Shows the brief wave and contextual greeting when no attention state is active.</summary>
    void PerformGreeting();

    /// <summary>
    /// Transitions the mascot into a new state with an optional contextual message.
    /// </summary>
    /// <param name="state">New mascot state.</param>
    /// <param name="tooltip">Contextual message describing real operation state.</param>
    void SetState(MascotState state, string? tooltip = null);

    /// <summary>
    /// Records user activity so an idle animation cannot interrupt interaction.
    /// </summary>
    void NotifyUserActivity();
}
