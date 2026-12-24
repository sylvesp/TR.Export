namespace TR.Export.ArcGis;

/// <summary>
/// A synchronization would have touched data outside its own drawing (origin), so it was stopped before anything was
/// written. Points to a bug or an unexpected service answer; the message is meant for the user.
/// </summary>
public sealed class OriginSafetyException : Exception
{
    public OriginSafetyException()
    {
    }

    public OriginSafetyException(string message)
        : base(message)
    {
    }

    public OriginSafetyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
