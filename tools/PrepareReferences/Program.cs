using Mono.Cecil;
using System.Security.Cryptography;
using System.Xml.Linq;

if (args.Length != 2) throw new ArgumentException("Expected SPT path and repository path.");
string installation = Path.GetFullPath(args[0]), repo = Path.GetFullPath(args[1]);
string destination = Path.GetFullPath(Path.Combine(repo, ".build", "References"));
// Never overwrite or publicize any assembly in the game installation.
if (destination.StartsWith(installation.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("The repository/reference directory must be outside the SPT installation.");
string managed = Path.Combine(installation, "EscapeFromTarkov_Data", "Managed");
string core = Path.Combine(installation, "BepInEx", "core");
string plugins = Path.Combine(installation, "BepInEx", "plugins");
if (!File.Exists(Path.Combine(managed, "Assembly-CSharp.dll"))) throw new FileNotFoundException("SPT Assembly-CSharp.dll not found.");
Directory.CreateDirectory(destination);
var selected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
bool Framework(string name) => name is "mscorlib" or "netstandard" or "System" or "Microsoft.CSharp" || name.StartsWith("System.") || name.StartsWith("Mono.") || name.StartsWith("I18N") || name.StartsWith("Microsoft.");
void Add(string file) {
    if (!File.Exists(file)) return;
    try {
        using var a = AssemblyDefinition.ReadAssembly(file);
        string name = a.Name.Name;
        if (!Framework(name) && name != "0Harmony20" && name != "SPT-VR" && name != "SPT-VR-FikaSync") selected[name] = file;
    } catch (BadImageFormatException) { }
}
// Repository VR libraries and optional integration APIs are fallbacks. Installed game APIs take precedence.
foreach (string dir in new[] { "libs/Managed", "libs backup/ModSupport", "libs/ModSupport" })
    foreach (string f in Directory.EnumerateFiles(Path.Combine(repo, dir), "*.dll")) Add(f);
foreach (string f in Directory.EnumerateFiles(managed, "*.dll")) Add(f);
foreach (string name in new[] { "BepInEx.dll", "0Harmony.dll" }) Add(Path.Combine(core, name));
foreach (string relative in new[] { "Fika/Fika.Core.dll", "mpstark-dynamicmaps/DynamicMaps.dll", "DynamicMaps/DynamicMaps.dll", "Tyfon.WeaponCustomizer.dll" }) Add(Path.Combine(plugins, relative));
if (!selected.ContainsKey("Fika.Core")) throw new FileNotFoundException("Fika.Core.dll is required to compile the companion.");
// The dynamic optional-map integration needs the game runtime binder, absent from netstandard references.
selected["Microsoft.CSharp"] = Path.Combine(managed, "Microsoft.CSharp.dll");
var resolver = new DefaultAssemblyResolver();
foreach (string dir in selected.Values.Select(Path.GetDirectoryName).Append(managed).Append(core).Distinct()) resolver.AddSearchDirectory(dir!);
IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> list) { foreach (var t in list) { yield return t; foreach (var n in AllTypes(t.NestedTypes)) yield return n; } }
var references = new XElement("ItemGroup");
var manifest = new List<string> { "Assembly\tSource\tSHA256".Replace("\t", "	") };
foreach (var (name, source) in selected.OrderBy(p => p.Key)) {
    using var assembly = AssemblyDefinition.ReadAssembly(source, new ReaderParameters { AssemblyResolver = resolver });
    foreach (var type in AllTypes(assembly.MainModule.Types).Where(_ => name != "Microsoft.CSharp")) {
        // Do not expose duplicate internal annotation types embedded by third-party libraries.
        if (type.Namespace == "JetBrains.Annotations") continue;
        if (type.IsNested) type.IsNestedPublic = true; else type.IsPublic = true;
        var events = type.Events.Select(e => e.Name).ToHashSet();
        foreach (var field in type.Fields) if (!events.Contains(field.Name)) field.IsPublic = true;
        foreach (var method in type.Methods) method.IsPublic = true;
    }
    string target = Path.Combine(destination, name + ".dll");
    assembly.Write(target);
    references.Add(new XElement("Reference", new XAttribute("Include", name), new XElement("HintPath", "$(ReferenceRoot)/" + name + ".dll"), new XElement("Private", "false")));
    using var stream = File.OpenRead(source);
    manifest.Add(name + "	" + source + "	" + Convert.ToHexString(SHA256.HashData(stream)));
}
new XDocument(new XElement("Project", references)).Save(Path.Combine(destination, "References.props"));
File.WriteAllLines(Path.Combine(destination, "sources.tsv"), manifest);
Console.WriteLine($"Prepared {selected.Count} compile-only references in {destination}. No installation files were changed.");


