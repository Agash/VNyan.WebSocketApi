#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi;

/// <summary>Reads the named parameters of a request.</summary>
internal static class RpcParameters
{
    private const int Arguments = 3;

    /// <summary>Reads a parameter that has to be given.</summary>
    public static T Required<T>(JObject? parameters, string name) =>
        Given(parameters, name) is { } json
            ? Read<T>(json, name)
            : throw RpcException.InvalidParameters($"The parameter '{name}' is missing.");

    /// <summary>Reads a parameter that may be missing, of a type that has a null.</summary>
    public static T? Optional<T>(JObject? parameters, string name)
        where T : class => Given(parameters, name) is { } json ? Read<T>(json, name) : null;

    /// <summary>Reads a parameter that may be missing, of a value type.</summary>
    public static T? OptionalValue<T>(JObject? parameters, string name)
        where T : struct => Given(parameters, name) is { } json ? Read<T>(json, name) : null;

    /// <summary>The three arguments a trigger or an RPC of VNyan has; those that were not given are the default.</summary>
    public static T[] Three<T>(T[]? given, T missing, string name)
    {
        if (given?.Length > Arguments)
        {
            throw RpcException.InvalidParameters(
                $"'{name}' has {given.Length.ToString(CultureInfo.InvariantCulture)} values, and VNyan takes three."
            );
        }

        T[] three = [missing, missing, missing];
        given?.CopyTo(three, 0);
        return three;
    }

    private static JToken? Given(JObject? parameters, string name) =>
        parameters?[name] is { Type: not JTokenType.Null } json ? json : null;

    private static T Read<T>(JToken json, string name)
    {
        try
        {
            return RpcJson.Read<T>(json);
        }
        catch (Exception ex)
            when (ex
                    is JsonException
                        or FormatException
                        or InvalidCastException
                        or ArgumentException
                        or OverflowException
            )
        {
            throw RpcException.InvalidParameters(
                $"The parameter '{name}' has the wrong type or value: {ex.Message}"
            );
        }
    }
}
