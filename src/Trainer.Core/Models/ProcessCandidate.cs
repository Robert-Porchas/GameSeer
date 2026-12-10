namespace Trainer.Core.Models;

public sealed record ProcessCandidate(int Id, long CreationFileTime, string ExecutablePath)
{
    public string ExecutableName => Path.GetFileName(ExecutablePath);
}
