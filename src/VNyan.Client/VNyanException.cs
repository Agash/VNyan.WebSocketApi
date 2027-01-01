namespace VNyan.Client;

/// <summary>VNyan refused a call, did not answer it, or could not be reached.</summary>
public sealed class VNyanException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="VNyanException"/> class.</summary>
    public VNyanException() { }

    /// <summary>Initializes a new instance of the <see cref="VNyanException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public VNyanException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="VNyanException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The cause.</param>
    public VNyanException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>Gets the method that was called, or null when none was.</summary>
    public string? Method { get; init; }

    /// <summary>Gets why the plugin refused the call, or <see cref="VNyanErrorCode.None"/> when it did not answer.</summary>
    public VNyanErrorCode Code { get; init; }
}
