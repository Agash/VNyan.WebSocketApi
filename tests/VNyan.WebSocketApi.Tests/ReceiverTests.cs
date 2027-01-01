using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using VNyan.Client;

namespace VNyan.WebSocketApi.Tests;

/// <summary>What goes to the receivers VNyan has without the plugin.</summary>
[TestClass]
public sealed class ReceiverTests(TestContext testContext)
{
    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Action_WithAPayload_IsPostedAsVNyanDocumentsItAsync()
    {
        TaskCompletionSource<(string Method, string Body)> posted = new();
        await using WebApplication vnyan = await StartAsync(async context =>
        {
            using StreamReader reader = new(context.Request.Body);
            string body = await reader.ReadToEndAsync(context.RequestAborted);
            context.Response.StatusCode = StatusCodes.Status202Accepted;
            posted.SetResult((context.Request.Method, body));
        });
        using HttpClient http = new();
        VNyanActionSender sender = new(http, new(vnyan.Urls.Single()));

        HttpStatusCode status = await sender.SendAsync(
            "spin",
            new Dictionary<string, string> { ["speed"] = "10" },
            Ct
        );

        (string method, string sent) = await posted.Task.WaitAsync(Ct);
        Assert.AreEqual(HttpStatusCode.Accepted, status);
        Assert.AreEqual("POST", method);
        using var json = JsonDocument.Parse(sent);
        Assert.AreEqual("spin", json.RootElement.GetProperty("action").GetString());
        Assert.AreEqual(
            "10",
            json.RootElement.GetProperty("payload").GetProperty("speed").GetString()
        );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Action_NothingListens_SaysSoAsync()
    {
        using HttpClient http = new();
        VNyanActionSender sender = new(http, new("http://127.0.0.1:1/"));

        VNyanException error = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            sender.SendAsync("spin", ct: Ct)
        );

        Assert.Contains("127.0.0.1:1", error.Message);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Message_AfterTheConnectionWasLost_ConnectsAgainAsync()
    {
        var received = Channel.CreateUnbounded<(string Path, string Text)>();
        var closed = Channel.CreateUnbounded<WebSocketState>();
        await using WebApplication vnyan = await StartAsync(async context =>
        {
            using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
            byte[] buffer = new byte[1024];
            WebSocketReceiveResult part = await socket.ReceiveAsync(buffer, context.RequestAborted);
            await received.Writer.WriteAsync(
                (context.Request.Path, Encoding.UTF8.GetString(buffer, 0, part.Count)),
                context.RequestAborted
            );

            // Each connection takes one message, and closes as VNyan does when its receiver is stopped.
            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                statusDescription: null,
                context.RequestAborted
            );
            await closed.Writer.WriteAsync(socket.State, context.RequestAborted);
        });
        await using VNyanMessageSender sender = new(
            new(vnyan.Urls.Single().Replace("http:", "ws:", StringComparison.Ordinal) + "/vnyan")
        );

        await sender.SendAsync("wave", Ct);
        Assert.AreEqual(("/vnyan", "wave"), await received.Reader.ReadAsync(Ct));
        _ = await closed.Reader.ReadAsync(Ct);
        await sender.SendAsync(new Dictionary<string, string> { ["name"] = "Mia" }, Ct);
        Assert.AreEqual(("/vnyan", """{"name":"Mia"}"""), await received.Reader.ReadAsync(Ct));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Message_NothingListens_SaysSoAndCanBeDisposedAsync()
    {
        VNyanMessageSender sender = new(new("ws://127.0.0.1:1/vnyan"));

        VNyanException error = await Assert.ThrowsExactlyAsync<VNyanException>(() =>
            sender.SendAsync("wave", Ct)
        );
        await sender.DisposeAsync();

        Assert.Contains("127.0.0.1:1", error.Message);
        _ = await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
            sender.SendAsync("wave", Ct)
        );
    }

    private async Task<WebApplication> StartAsync(RequestDelegate answer)
    {
        WebApplicationBuilder builder = WebApplication.CreateEmptyBuilder(new());
        _ = builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        WebApplication app = builder.Build();
        _ = app.UseWebSockets();
        app.Run(answer);
        await app.StartAsync(Ct);
        return app;
    }
}
