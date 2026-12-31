"""Build an isolated .NET 10 probe from the library sources and the two regression methods."""
import json
from pathlib import Path
import xml.etree.ElementTree as ET

library = Path("../runtime/src/libraries/System.Numerics.Tensors")
resources = ET.parse(library / "src/Resources/Strings.resx")
with Path("Strings.cs").open("w") as f:
    print("namespace System; internal static class SR {", file=f)
    for item in resources.findall("data"):
        print("internal const string", item.attrib["name"], "=", json.dumps(item.findtext("value")), ";", file=f)
    print("internal static string Format(string s, params object?[] args) => string.Format(s, args); }", file=f)

source = (library / "tests/TensorPrimitives.Generic.cs").read_text()
region = source.split("#region Number aggregates\n")[1].split("#endregion")[0]
assert region.count("[Fact]") == 2
helpers = (library / "tests/Helpers.cs").read_text().splitlines()
lengths, = [line for line in helpers if "IEnumerable<int> TensorLengths =>" in line]
Path("Regressions.cs").write_text("""
using Xunit;
using System.Collections.Generic;
using System.Linq;
namespace System.Numerics.Tensors.Tests;
internal static class Helpers {
""" + lengths + """
}
internal class Regressions<T> where T : unmanaged, IFloatingPointIeee754<T> {
""" + region + "}\n")
