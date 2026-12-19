using System.Windows;
using Trainer.Core.Models;
using Trainer.Games.Profiles;

namespace Trainer.Desktop.Views;

public partial class GameUpdateWindow : Window
{
    internal GameUpdateWindow(string profileName, ProcessCandidate candidate, GameUpdateReport report)
    {
        InitializeComponent();
        DataContext = new
        {
            ProfileName = profileName,
            Process = $"{candidate.ExecutablePath} · PID {candidate.Id}",
            Version = report.Identity.FileVersion,
            Fingerprint = report.Identity.Sha256,
            BuildStatus = report.BuildMatches ? "Build matches the profile" : "Build is outside the profile allowlists",
            VersionStatus = report.VersionMatches ? "Version listed" : "Version unlisted",
            FingerprintStatus = report.FingerprintMatches switch
            {
                true => "SHA-256 listed",
                false => "SHA-256 unlisted",
                _ => "SHA-256 allowlist absent"
            },
            GuardStatus = report.GuardError is { } error ? $"Layout check failed. {error}" : "Layout guard passed",
            Cheats = report.Cheats.Select(cheat => new
            {
                cheat.Name,
                cheat.Id,
                Result = cheat.Preview is { } preview
                    ? $"Readable · {preview.Value} at 0x{preview.Address:X}"
                    : cheat.Error
            }).ToArray()
        };
    }

    internal void RequestClose()
    {
        if (IsVisible)
            Close();
    }

    private void CreateDraft_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
