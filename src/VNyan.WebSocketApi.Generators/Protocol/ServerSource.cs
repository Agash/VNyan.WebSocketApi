using static VNyan.WebSocketApi.Generators.SourceWriter;

namespace VNyan.WebSocketApi.Generators.Protocol;

/// <summary>Writes the plugin's side for .NET Standard 2.1 and Newtonsoft.Json, which reads and writes the records.</summary>
internal sealed class ServerSource(ProtocolTable table)
{
    private const string Namespace = "VNyan.WebSocketApi";

    public IEnumerable<(string Name, string Source)> Files()
    {
        yield return ("RpcErrorCode", Errors());
        yield return ("Results", Results());
        yield return ("IVNyanApi", Interfaces());
        yield return ("VNyanApiDispatcher", Dispatcher());
        yield return ("VNyanEvents", Events());
    }

    private static string TypeName(ProtocolType type) =>
        type.Element switch
        {
            "duration" => "global::System.TimeSpan",
            "vector" => "global::System.Numerics.Vector3",
            "quaternion" => "global::System.Numerics.Quaternion",
            "color" => "global::System.Drawing.Color",
            "numbers" => "global::System.Collections.Generic.Dictionary<string, float>",
            "texts" => "global::System.Collections.Generic.Dictionary<string, string>",
            string element => element,
        }
        + (type.IsList ? "[]" : string.Empty)
        + (type.IsOptional ? "?" : string.Empty);

    private static string Parameters(ProtocolDeclaration method) =>
        string.Join(
            ", ",
            method.Fields.Select(field => $"{TypeName(field.ValueType)} {field.Name}")
        );

    private bool IsValueType(ProtocolType type) =>
        !type.IsList
        && (
            type.Element
                is "int"
                    or "float"
                    or "bool"
                    or "duration"
                    or "vector"
                    or "quaternion"
                    or "color"
            || table.IsEnum(type.Element)
        );

    private string Errors()
    {
        SourceWriter s = new(Namespace);
        _ = s.Summary("Why a call failed: the codes of JSON-RPC 2.0 and the plugin's own.")
            .Line("public enum RpcErrorCode")
            .Open();
        foreach (ProtocolDeclaration error in table.Of("error"))
        {
            _ = s.Summary(error.Summary).Line($"{Pascal(error.Name)} = {error.Second},");
        }

        return s.Close().ToString();
    }

    private string Results()
    {
        SourceWriter s = new(Namespace, "Newtonsoft.Json", "System.Runtime.Serialization");
        foreach (ProtocolDeclaration type in table.Of("enum"))
        {
            _ = s.Summary(type.Summary).Line($"public enum {type.Name}").Open();
            foreach (ProtocolField value in type.Fields)
            {
                _ = s.Summary(value.Summary)
                    .Line($"[EnumMember(Value = \"{value.Name}\")]")
                    .Line($"{value.Pascal},");
            }

            _ = s.Close();
        }

        foreach (ProtocolDeclaration type in table.Of("record"))
        {
            _ = s.Summary(type.Summary);
            foreach (ProtocolField field in type.Fields)
            {
                _ = s.Param(field.Name, field.Summary);
            }

            _ = s.Line($"public sealed class {type.Name}({Parameters(type)})").Open();
            foreach (ProtocolField field in type.Fields)
            {
                string required = field.ValueType.IsOptional ? "Default" : "Always";
                _ = s.Summary(field.Summary)
                    .Line($"[JsonProperty(\"{field.Name}\", Required = Required.{required})]")
                    .Line(
                        $"public {TypeName(field.ValueType)} {field.Pascal} {{ get; }} = {field.Name};"
                    );
            }

            _ = s.Close();
        }

        return s.ToString();
    }

    private string Interfaces()
    {
        SourceWriter s = new(Namespace, "System.Threading.Tasks");
        _ = s.Summary("What the plugin does for one connection.")
            .Line("public interface IVNyanApi")
            .Open();
        foreach (ProtocolDeclaration group in table.Of("group"))
        {
            _ = s.Summary($"Gets the methods for {Camel(group.Summary)}")
                .Line($"I{group.Second}Api {group.Second} {{ get; }}");
        }

        _ = s.Close();
        foreach (ProtocolDeclaration group in table.Of("group"))
        {
            _ = s.Summary(group.Summary).Line($"public interface I{group.Second}Api").Open();
            foreach (
                ProtocolDeclaration method in table.Of("method").Where(m => m.Group == group.Name)
            )
            {
                _ = s.Summary(method.Summary);
                foreach (ProtocolField parameter in method.Fields)
                {
                    _ = s.Param(parameter.Name, parameter.Summary);
                }

                _ = method.Result is null
                    ? s.Line($"void {method.Action}({Parameters(method)});")
                    : s.Line("/// <returns>What the client is answered with.</returns>")
                        .Line($"{TypeName(method.Result)} {method.Action}({Parameters(method)});");
            }

            _ = s.Close();
        }

        return s.ToString();
    }

    private string Argument(ProtocolField parameter)
    {
        ProtocolType type = parameter.ValueType;
        string read = (type.IsOptional, IsValueType(type)) switch
        {
            (false, _) => "Required",
            (_, true) => "OptionalValue",
            _ => "Optional",
        };
        return $"RpcParameters.{read}<{TypeName(type with { IsOptional = false })}>(parameters, \"{parameter.Name}\")";
    }

    private string Dispatcher()
    {
        var groups = table
            .Of("group")
            .ToDictionary(static g => g.Name, static g => g.Second, StringComparer.Ordinal);
        SourceWriter s = new(Namespace, Newtonsoft);
        _ = s.Summary("Calls the method of an IVNyanApi that a request names.")
            .Line("public static class VNyanApiDispatcher")
            .Open()
            .Summary("The version of the protocol.")
            .Line($"public const int ProtocolVersion = {table.Version};")
            .Summary("Calls a method.")
            .Param("api", "What implements it.")
            .Param("method", "Its name.")
            .Param("parameters", "Its named parameters, or null.")
            .Line("/// <returns>The result as JSON, a null when it has none.</returns>")
            .Line(
                "/// <exception cref=\"RpcException\">There is no such method, or a parameter is missing or wrong.</exception>"
            )
            .Line(
                "public static JToken Dispatch(IVNyanApi api, string method, JObject? parameters)"
            )
            .Open()
            .Line("switch (method)")
            .Open();
        foreach (ProtocolDeclaration method in table.Of("method"))
        {
            string arguments = string.Join(", ", method.Fields.Select(Argument));
            string call = $"api.{groups[method.Group]}.{method.Action}({arguments})";
            _ = s.Line($"case \"{method.Name}\":");
            _ = method.Result is null
                ? s.Line($"    {call};").Line("    return JValue.CreateNull();")
                : s.Line($"    return RpcJson.Write({call});");
        }

        return s.Line("default:")
            .Line(
                "    throw new RpcException(RpcErrorCode.MethodNotFound, $\"There is no method '{method}'.\");"
            )
            .Close()
            .Close()
            .Close()
            .ToString();
    }

    private string Events()
    {
        SourceWriter s = new(Namespace, Newtonsoft);
        _ = s.Summary("The events the plugin sends.")
            .Line("public static class VNyanEvents")
            .Open();
        foreach (ProtocolDeclaration notice in table.Of("event", "notice"))
        {
            _ = s.Summary($"The name of {notice.Name}: {notice.Summary}")
                .Line($"public const string {notice.Second}Name = \"{notice.Name}\";")
                .Summary(notice.Summary);
            foreach (ProtocolField field in notice.Fields)
            {
                _ = s.Param(field.Name, field.Summary);
            }

            _ = s.Line("/// <returns>The event.</returns>")
                .Line(
                    $"public static RpcNotification {notice.Second}({Parameters(notice)}) => new({notice.Second}Name, new JObject"
                )
                .Open();
            foreach (ProtocolField field in notice.Fields)
            {
                _ = s.Line($"[\"{field.Name}\"] = RpcJson.Write({field.Name}),");
            }

            _ = s.Close(");");
        }

        string names = string.Join(", ", table.Of("event").Select(static e => $"{e.Second}Name"));
        return s.Summary("The events a connection can subscribe to.")
            .Line($"public static readonly string[] Subscribable = {{ {names} }};")
            .Close()
            .ToString();
    }
}
