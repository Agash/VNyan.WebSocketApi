namespace VNyan.Client;

/// <summary>Where the plugin listens, the token to pair with, and how long to wait.</summary>
public sealed class VNyanClientOptions
{
    /// <summary>Gets or sets the address of the plugin. The port is in the plugin's window in VNyan.</summary>
    public Uri Endpoint { get; set; } = new("ws://127.0.0.1:19072/");

    /// <summary>Gets or sets the pairing token, which the plugin's window in VNyan copies to the clipboard.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the names of the events to be sent, which <see cref="VNyanEventNames"/> has. All of them when null.
    /// </summary>
    public IReadOnlyCollection<string>? Events { get; set; }

    /// <summary>Gets or sets how long a call waits for its answer. VNyan answers between two frames, and not while it loads.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Gets or sets the clock the timeouts run on.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;
}
