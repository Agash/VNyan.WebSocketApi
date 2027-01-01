namespace VNyan.WebSocketApi.Generators.Protocol;

/// <summary>Writes the client's side for .NET and System.Text.Json, without reflection.</summary>
internal sealed class ClientSource(ProtocolTable table)
{
    private const string Namespace = "VNyan.Client";
    private const string Cancellation = "global::System.Threading.CancellationToken";

    private static readonly string[] _usings =
    [
        "System",
        "System.Collections.Immutable",
        "System.Text.Json",
        "System.Text.Json.Nodes",
        "System.Threading.Tasks",
        "VNyan.Client.Internal",
    ];

    public IEnumerable<(string Name, string Source)> Files()
    {
        yield return ("VNyanErrorCode", Errors());
        yield return ("Results", Results());
        yield return ("Events", Events());
        yield return ("VNyanEventNames", EventNames());
        yield return ("VNyanClient", Client());
        foreach (ProtocolDeclaration group in table.Of("group"))
        {
            yield return ($"{group.Second}Api", Group(group));
        }
    }

    // The name of the method in Wire that reads or writes an element.
    private static string Codec(ProtocolType type) =>
        type.Element switch
        {
            "string" => "Text",
            "int" => "Integer",
            "float" => "Number",
            "bool" => "Boolean",
            "duration" => "Duration",
            "vector" => "Vector",
            "quaternion" => "Quaternion",
            "color" => "Color",
            "numbers" => "Numbers",
            "texts" => "Texts",
            _ => string.Empty,
        };

    private static string TypeName(ProtocolType type, bool isParameter)
    {
        string dictionary = isParameter
            ? "global::System.Collections.Generic.IReadOnlyDictionary"
            : "ImmutableDictionary";
        string element = type.Element switch
        {
            "duration" => "TimeSpan",
            "vector" => "global::System.Numerics.Vector3",
            "quaternion" => "global::System.Numerics.Quaternion",
            "color" => "global::System.Drawing.Color",
            "numbers" => $"{dictionary}<string, float>",
            "texts" => $"{dictionary}<string, string>",
            string name => name,
        };
        return (type.IsList, isParameter) switch
            {
                (true, true) => $"global::System.Collections.Generic.IEnumerable<{element}>",
                (true, false) => $"ImmutableArray<{element}>",
                _ => element,
            } + (type.IsOptional ? "?" : string.Empty);
    }

    // The fields of a record. The optional ones at its end can be left out.
    private static string Fields(List<ProtocolField> fields)
    {
        int last = fields.FindLastIndex(static f => !f.ValueType.IsOptional);
        return string.Join(
            ", ",
            fields.Select(
                (f, i) =>
                    $"{TypeName(f.ValueType, isParameter: false)} {f.Pascal}{(i > last ? " = null" : string.Empty)}"
            )
        );
    }

    // An enum's values are texts on the wire.
    private static void EnumNames(SourceWriter s, ProtocolDeclaration type)
    {
        _ = s.Line()
            .Line($"internal static class {type.Name}Names")
            .Open()
            .Line($"public static {type.Name} Read(JsonElement json) => Wire.ReadText(json) switch")
            .Open();
        foreach (ProtocolField value in type.Fields)
        {
            _ = s.Line($"\"{value.Name}\" => {type.Name}.{value.Pascal},");
        }

        _ = s.Line($"string other => throw new JsonException($\"'{{other}}' is no {type.Name}.\"),")
            .Close(";")
            .Line()
            .Line(
                $"public static JsonNode Write({type.Name} value) => JsonValue.Create(value switch"
            )
            .Open();
        foreach (ProtocolField value in type.Fields)
        {
            _ = s.Line($"{type.Name}.{value.Pascal} => \"{value.Name}\",");
        }

        _ = s.Line("_ => throw new ArgumentOutOfRangeException(nameof(value)),")
            .Close(");")
            .Close();
    }

    private string Reader(ProtocolType type)
    {
        string owner = table.IsEnum(type.Element) ? type.Element + "Names" : type.Element;
        return Codec(type) is { Length: > 0 } codec ? $"Wire.Read{codec}" : $"{owner}.Read";
    }

    private bool IsValueType(ProtocolType type) =>
        type.IsList
        || type.Element
            is "int"
                or "float"
                or "bool"
                or "duration"
                or "vector"
                or "quaternion"
                or "color"
        || table.IsEnum(type.Element);

    private string ReadField(ProtocolField field, string from)
    {
        ProtocolType type = field.ValueType;
        string method = (type.IsOptional, type.IsList) switch
        {
            (false, false) => "Required",
            (false, true) => "RequiredList",
            _ => IsValueType(type) ? "OptionalValue" : "Optional",
        };
        return $"Wire.{method}({from}, \"{field.Name}\", {Reader(type)})";
    }

    private string Write(ProtocolField field, string value)
    {
        ProtocolType type = field.ValueType;
        string owner = table.IsEnum(type.Element) ? type.Element + "Names" : type.Element;
        string write = Codec(type) is { Length: > 0 } codec
            ? $"Wire.Write{codec}"
            : $"{owner}.Write";
        return (type.IsList, type.IsOptional && IsValueType(type)) switch
        {
            (true, _) => $"Wire.WriteList({value}, {write})",
            (_, true) => $"{write}({value}.Value)",
            _ => $"{write}({value})",
        };
    }

    // Puts fields into a JSON object; an optional one only when it has a value.
    private void Assign(
        SourceWriter s,
        string json,
        List<ProtocolField> fields,
        Func<ProtocolField, string> value
    )
    {
        foreach (ProtocolField field in fields)
        {
            string assignment = $"{json}[\"{field.Name}\"] = {Write(field, value(field))};";
            _ = field.ValueType.IsOptional
                ? s.Line($"if ({value(field)} is not null)").Open().Line(assignment).Close()
                : s.Line(assignment);
        }
    }

    private string Errors()
    {
        SourceWriter s = new(Namespace);
        _ = s.Summary("Why the plugin refused a call.").Line("public enum VNyanErrorCode").Open();
        _ = s.Summary("No reason is known, for example because the plugin did not answer.")
            .Line("None = 0,");
        foreach (ProtocolDeclaration error in table.Of("error"))
        {
            _ = s.Summary(error.Summary)
                .Line($"{SourceWriter.Pascal(error.Name)} = {error.Second},");
        }

        return s.Close().ToString();
    }

    private string Results()
    {
        SourceWriter s = new(Namespace, _usings);
        foreach (ProtocolDeclaration type in table.Of("enum"))
        {
            _ = s.Summary(type.Summary).Line($"public enum {type.Name}").Open();
            foreach (ProtocolField value in type.Fields)
            {
                _ = s.Summary(value.Summary).Line($"{value.Pascal},");
            }

            _ = s.Close();
            EnumNames(s, type);
        }

        foreach (ProtocolDeclaration type in table.Of("record"))
        {
            _ = s.Summary(type.Summary);
            foreach (ProtocolField field in type.Fields)
            {
                _ = s.Param(field.Pascal, field.Summary);
            }

            string values = string.Join(", ", type.Fields.Select(f => ReadField(f, "json")));
            _ = s.Line($"public sealed partial record {type.Name}({Fields(type.Fields)})")
                .Open()
                .Line($"internal static {type.Name} Read(JsonElement json) => new({values});");
            if (table.IsParameter(type.Name))
            {
                _ = s.Line()
                    .Line($"internal static JsonNode Write({type.Name} value)")
                    .Open()
                    .Line("JsonObject json = [];");
                Assign(s, "json", type.Fields, static f => $"value.{f.Pascal}");
                _ = s.Line("return json;").Close();
            }

            _ = s.Close();
        }

        return s.ToString();
    }

    private string Events()
    {
        SourceWriter s = new(Namespace, _usings);
        foreach (ProtocolDeclaration notice in table.Of("event", "notice"))
        {
            _ = s.Summary(notice.Summary)
                .Line($"public sealed class {notice.Second}EventArgs : EventArgs")
                .Open()
                .Line($"internal {notice.Second}EventArgs(JsonElement json)")
                .Open();
            foreach (ProtocolField field in notice.Fields)
            {
                _ = s.Line($"{field.Pascal} = {ReadField(field, "json")};");
            }

            _ = s.Close();
            foreach (ProtocolField field in notice.Fields)
            {
                _ = s.Summary(
                        "Gets "
                            + char.ToLowerInvariant(field.Summary[0])
                            + field.Summary.Substring(1)
                    )
                    .Line(
                        $"public {TypeName(field.ValueType, isParameter: false)} {field.Pascal} {{ get; }}"
                    );
            }

            _ = s.Close();
        }

        return s.ToString();
    }

    private string EventNames()
    {
        SourceWriter s = new(Namespace, _usings);
        _ = s.Summary("The names of the events a client can ask for with its options.")
            .Line("public static class VNyanEventNames")
            .Open();
        foreach (ProtocolDeclaration notice in table.Of("event"))
        {
            _ = s.Summary(notice.Summary)
                .Line($"public const string {notice.Second} = \"{notice.Name}\";");
        }

        string names = string.Join(", ", table.Of("event").Select(static e => e.Second));
        return s.Summary("Gets all of them.")
            .Line($"public static ImmutableArray<string> All {{ get; }} = [{names}];")
            .Close()
            .ToString();
    }

    private string Client()
    {
        SourceWriter s = new(Namespace, _usings);
        _ = s.Line().Line("public sealed partial class VNyanClient").Open();
        _ = s.Line("/// <summary>Gets the version of the protocol this client speaks.</summary>")
            .Line($"public static int ProtocolVersion => {table.Version};");
        foreach (ProtocolDeclaration notice in table.Of("event", "notice"))
        {
            _ = s.Summary($"Occurs when: {notice.Summary}")
                .Line($"public event EventHandler<{notice.Second}EventArgs>? {notice.Second};");
        }

        foreach (ProtocolDeclaration group in table.Of("group"))
        {
            _ = s.Summary(group.Summary)
                .Line($"public {group.Second}Api {group.Second} => field ??= new(this);");
        }

        _ = s.Line().Line("private bool Raise(string name, JsonElement data)").Open();
        _ = s.Line("switch (name)").Open();
        foreach (ProtocolDeclaration notice in table.Of("event", "notice"))
        {
            _ = s.Line($"case \"{notice.Name}\":")
                .Line($"    {notice.Second}?.Invoke(this, new(data));")
                .Line("    return true;");
        }

        return s.Line("default:").Line("    return false;").Close().Close().Close().ToString();
    }

    private string Group(ProtocolDeclaration group)
    {
        SourceWriter s = new(Namespace, _usings);
        _ = s.Summary(group.Summary)
            .Line($"public sealed partial class {group.Second}Api")
            .Open()
            .Line("private readonly VNyanClient _client;")
            .Line()
            .Line($"internal {group.Second}Api(VNyanClient client) => _client = client;");
        foreach (ProtocolDeclaration method in table.Of("method").Where(m => m.Group == group.Name))
        {
            Method(s, method);
        }

        return s.Close().ToString();
    }

    private void Method(SourceWriter s, ProtocolDeclaration method)
    {
        _ = s.Summary(method.Summary);
        foreach (ProtocolField parameter in method.Fields)
        {
            _ = s.Param(parameter.Name, parameter.Summary);
        }

        IEnumerable<string> parameters =
        [
            .. method.Fields.Select(p =>
                $"{TypeName(p.ValueType, isParameter: true)} {p.Name}{(p.ValueType.IsOptional ? " = null" : string.Empty)}"
            ),
            $"{Cancellation} ct = default",
        ];
        string result = method.Result is null
            ? string.Empty
            : $"<{TypeName(method.Result, isParameter: false)}>";
        _ = s.Param("ct", "Cancels the wait for the answer.")
            .Line(
                method.Result is null
                    ? "/// <returns>A task that ends when VNyan has done it.</returns>"
                    : "/// <returns>What VNyan answered.</returns>"
            )
            .Line(
                "/// <exception cref=\"VNyanException\">VNyan refused it, did not answer in time, or is not connected.</exception>"
            )
            .Line($"public Task{result} {method.Action}Async({string.Join(", ", parameters)})")
            .Open();
        foreach (
            ProtocolField parameter in method.Fields.Where(p =>
                !p.ValueType.IsOptional && (p.ValueType.IsList || !IsValueType(p.ValueType))
            )
        )
        {
            _ = s.Line($"ArgumentNullException.ThrowIfNull({parameter.Name});");
        }

        _ = s.Line("JsonObject parameters = [];");
        Assign(s, "parameters", method.Fields, static p => p.Name);
        string reader = method.Result switch
        {
            null => "static _ => true",
            { IsList: true } list => $"static json => Wire.ReadList(json, {Reader(list)})",
            { IsOptional: true } optional =>
                $"static json => json.ValueKind is JsonValueKind.Null ? null : {Reader(optional)}(json)",
            { } single => Reader(single),
        };
        _ = s.Line($"return _client.CallAsync(\"{method.Name}\", parameters, {reader}, ct);")
            .Close();
    }
}
