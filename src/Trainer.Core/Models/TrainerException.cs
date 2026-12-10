namespace Trainer.Core.Models;

public sealed class TrainerException(string message, Exception? innerException = null)
    : Exception(message, innerException);
