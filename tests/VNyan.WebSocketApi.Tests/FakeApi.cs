using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace VNyan.WebSocketApi.Tests;

/// <summary>
/// The plugin's side of the API: remembers each call with its arguments, and answers with what a test sets. A method with
/// a result nobody set fails as one of VNyan's would.
/// </summary>
internal sealed class FakeApi : IVNyanApi
{
    private static readonly object _nothing = new();

    private readonly ConcurrentDictionary<string, object> _answers = new(StringComparer.Ordinal);

    public ConcurrentQueue<Call> Calls { get; } = new();

    public IParametersApi Parameters => Group<IParametersApi>();

    public IDictionariesApi Dictionaries => Group<IDictionariesApi>();

    public ITriggersApi Triggers => Group<ITriggersApi>();

    public IBlendShapesApi BlendShapes => Group<IBlendShapesApi>();

    public IAvatarApi Avatar => Group<IAvatarApi>();

    public IPoseApi Pose => Group<IPoseApi>();

    public ICamerasApi Cameras => Group<ICamerasApi>();

    public INetApi Net => Group<INetApi>();

    public IAudioLinkApi AudioLink => Group<IAudioLinkApi>();

    /// <summary>Sets what a method answers, by the names of its group and itself.</summary>
    public FakeApi Answers<T>(string method, T result)
        where T : notnull
    {
        _answers[method] = result;
        return this;
    }

    /// <summary>Lets a method answer that there is nothing.</summary>
    public FakeApi AnswersNull(string method)
    {
        _answers[method] = _nothing;
        return this;
    }

    public FakeApi Fails(string method, Exception exception)
    {
        _answers[method] = exception;
        return this;
    }

    /// <summary>Takes the oldest call, which has to be of the method, and returns one of its arguments.</summary>
    public T Took<T>(string method, int argument) =>
        Assert.IsInstanceOfType<T>(Took(method)[argument]);

    /// <summary>Takes the oldest call, which has to be of the method, and returns its arguments.</summary>
    public object?[] Took(string method)
    {
        Assert.IsTrue(Calls.TryDequeue(out Call? call));
        Assert.AreEqual(method, call.Method);
        return call.Arguments;
    }

    private T Group<T>()
        where T : class
    {
        T proxy = DispatchProxy.Create<T, Recorder>();
        ((Recorder)(object)proxy).Api = this;
        return proxy;
    }

    internal sealed record Call(string Method, object?[] Arguments);

    /// <summary>Stands for one group of methods.</summary>
    [SuppressMessage("Performance", "CA1812", Justification = "The proxies derive from it.")]
    [SuppressMessage("Performance", "CA1852", Justification = "The proxies derive from it.")]
    internal class Recorder : DispatchProxy
    {
        public FakeApi? Api { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (Api is not { } api || targetMethod is not { DeclaringType: { } group })
            {
                throw new InvalidOperationException("The proxy was not made by a FakeApi.");
            }

            string name = $"{group.Name[1..^3]}.{targetMethod.Name}";
            api.Calls.Enqueue(new(name, args ?? []));
            return
                !api._answers.TryGetValue(name, out object? answer)
                && targetMethod.ReturnType == typeof(void)
                ? null
                : answer switch
                {
                    Exception failure => throw failure,
                    null => throw new InvalidOperationException($"Nobody set what {name} answers."),
                    _ when answer == _nothing => null,
                    _ => answer,
                };
        }
    }
}
