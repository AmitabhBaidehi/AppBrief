using System.Diagnostics;
using System.Security;
using AppBrief.Contracts.Configuration;

namespace AppBrief.App.Services;

/// <summary>Sends desktop completion or failure notifications (FR-PRG-08).</summary>
public interface IUserNotificationService
{
    void NotifyRunCompleted(string title, string message, bool isError);
}

/// <summary>
/// Windows 10/11 desktop toast notification implementation using built-in WinRT ToastNotificationManager (FR-PRG-08).
/// Suppresses visual popups automatically when running under test harnesses or non-interactive sessions.
/// </summary>
public sealed class WindowsToastNotificationService : IUserNotificationService
{
    private readonly IProductIdentity _identity;
    private readonly bool _allowUiNotifications;

    public WindowsToastNotificationService(IProductIdentity identity, bool? allowUiNotifications = null)
    {
        _identity = identity ?? throw new ArgumentNullException(nameof(identity));
        _allowUiNotifications = allowUiNotifications ?? (!IsRunningInTestHarness() && Environment.UserInteractive && OperatingSystem.IsWindows());
    }

    public void NotifyRunCompleted(string title, string message, bool isError)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (!_allowUiNotifications)
        {
            return;
        }

        try
        {
            var safeTitle = SecurityElement.Escape(title) ?? title;
            var safeMsg = SecurityElement.Escape(message) ?? message;
            var appId = (_identity.Name ?? "DesktopApp").Replace("'", "''", StringComparison.Ordinal);
            var script = "$ErrorActionPreference='SilentlyContinue';" +
                         "[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType=WindowsRuntime]>$null;" +
                         "[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType=WindowsRuntime]>$null;" +
                         $"$xml=New-Object Windows.Data.Xml.Dom.XmlDocument;" +
                         $"$xml.LoadXml('<toast><visual><binding template=\"ToastGeneric\"><text>{safeTitle}</text><text>{safeMsg}</text></binding></visual></toast>');" +
                         $"$toast=[Windows.UI.Notifications.ToastNotification]::new($xml);" +
                         $"[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('{appId}').Show($toast);";

            var psi = new ProcessStartInfo("powershell", $"-NoProfile -NonInteractive -Command \"{script}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Desktop notification failure never aborts or fails an analysis run.
        }
    }

    private static bool IsRunningInTestHarness() =>
        AppDomain.CurrentDomain.GetAssemblies().Any(a =>
            a.GetName().Name?.StartsWith("nunit", StringComparison.OrdinalIgnoreCase) == true);
}
