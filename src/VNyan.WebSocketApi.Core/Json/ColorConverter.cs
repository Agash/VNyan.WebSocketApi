#pragma warning disable RS0030 // VNyan brings Newtonsoft.Json; System.Text.Json is not there.
using System.Drawing;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNyan.WebSocketApi.Json;

/// <summary>A color: <c>"#rrggbb"</c>.</summary>
internal sealed class ColorConverter : ValueConverter<Color>
{
    protected override Color Read(JToken json) =>
        json.Value<string>() is ['#', .. { Length: 6 } digits]
        && int.TryParse(
            digits,
            NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture,
            out int rgb
        )
            ? Color.FromArgb(unchecked((int)0xFF000000) | rgb)
            : throw new JsonSerializationException($"{json} is not a color such as \"#ff8000\".");

    protected override JToken Write(Color value) =>
        new JValue("#" + (value.ToArgb() & 0xFFFFFF).ToString("x6", CultureInfo.InvariantCulture));
}
