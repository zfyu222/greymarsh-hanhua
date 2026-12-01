using System.Text.Encodings.Web;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> types)
{
    foreach (var type in types)
    {
        yield return type;
        foreach (var nested in AllTypes(type.NestedTypes))
            yield return nested;
    }
}

if (args.Length is not (2 or 4))
    throw new ArgumentException("Specify an assembly and JSON output, or an assembly, output DLL, replacements JSON and bootstrap DLL.");

using var assembly = AssemblyDefinition.ReadAssembly(args[0]);
var methods = AllTypes(assembly.MainModule.Types).SelectMany(type => type.Methods)
    .Where(method => method.HasBody).ToArray();
var slots = methods.SelectMany(method => method.Body.Instructions
    .Where(instruction => instruction.OpCode == OpCodes.Ldstr)
    .Select(instruction => (Method: method, Instruction: instruction,
        Key: $"Greymarsh_Data/Managed/Assembly-CSharp.dll#{method.MetadataToken.ToInt32():X8}/IL_{instruction.Offset:X4}")))
    .ToDictionary(slot => slot.Key);
var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
if (args.Length == 2)
{
    File.WriteAllText(args[1], JsonSerializer.Serialize(slots.Values.Select(slot => new
    {
        resource = slot.Key,
        source = (string)slot.Instruction.Operand,
        type = slot.Method.DeclaringType.FullName,
        method = slot.Method.Name,
    }), options));
    return;
}

var replacements = JsonSerializer.Deserialize<Dictionary<string, Replacement>>(File.ReadAllText(args[2]))
    ?? throw new InvalidDataException("Missing replacements.");
foreach (var pair in replacements)
{
    if (!slots.TryGetValue(pair.Key, out var slot) || (string)slot.Instruction.Operand != pair.Value.Source)
        throw new InvalidDataException($"Source changed at {pair.Key}.");
    slot.Instruction.Operand = pair.Value.Target;
}

using var bootstrap = AssemblyDefinition.ReadAssembly(args[3]);
var install = bootstrap.MainModule.GetType("GreymarshChinese.FontSupport").Methods.Single(method => method.Name == "Install");
var start = methods.Single(method => method.DeclaringType.FullName == "GameManager" && method.Name == "Start");
var il = start.Body.GetILProcessor();
il.InsertBefore(start.Body.Instructions[0], il.Create(OpCodes.Call, assembly.MainModule.ImportReference(install)));
assembly.Write(args[1]);
using var verification = AssemblyDefinition.ReadAssembly(args[1]);
if (!verification.MainModule.AssemblyReferences.Any(reference => reference.Name == bootstrap.Name.Name))
    throw new InvalidDataException("Missing font bootstrap reference.");
foreach (var pair in replacements)
{
    var slot = slots[pair.Key];
    var method = (MethodDefinition)verification.MainModule.LookupToken(slot.Method.MetadataToken);
    var instruction = method.Body.Instructions.Single(item => item.Offset == slot.Instruction.Offset);
    if (instruction.OpCode != OpCodes.Ldstr || (string)instruction.Operand != pair.Value.Target)
        throw new InvalidDataException($"Written IL did not match at {pair.Key}.");
}
Console.WriteLine($"Patched {replacements.Count} managed string occurrences.");

record Replacement(string Source, string Target);
