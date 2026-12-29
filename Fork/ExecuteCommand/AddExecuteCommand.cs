// AI declaration: Copilot. Claude (Anthropic) writes, FrUct1s plans, reviews and tests. See Fork/README.md.
//
// Copies MnFeN's ExecuteCommand callbacks, whose source code isn't public, from the official
// Triggernometry.dll into a Triggernometry.dll built from the public source code.
//
//   AddExecuteCommand <official dll> <our dll> <output dll>
//
// The code is copied instruction by instruction and not changed. If anything it uses is missing
// in our DLL, or has a form this tool doesn't know, it stops and writes nothing.

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

// Triggernometry.dll is a shell. The plugin itself is packed inside it as this resource.
const string PluginResource = "costura.triggernometryplugin.dll.compressed";
const string InfoResource = "costura.metadata";
const string Namespace = "Triggernometry.PluginBridges.BridgeNamazu.Modules";
string[] typeNames = { "ExecuteCommandFlag", "ExecuteCommandComplexFlag", "ExecuteCommandModule" };

var (_, _, source) = Open(args[0]);
var (shell, oldPlugin, target) = Open(args[1]);

// Official type, field or method -> its copy
var types = new Dictionary<TypeDefinition, TypeDefinition>();
var fields = new Dictionary<FieldDefinition, FieldDefinition>();
var methods = new Dictionary<MethodDefinition, MethodDefinition>();

// 1. Empty types, so that they can refer to each other
foreach (var name in typeNames)
{
    var type = source.GetType($"{Namespace}.{name}") ?? throw Stop($"the official DLL has no {name}");
    if (target.GetType(type.FullName) != null) throw Stop($"our DLL already has {name}");
    if (type.HasNestedTypes || type.HasProperties || type.HasEvents || type.HasInterfaces || type.HasGenericParameters)
        throw Stop($"unknown form of {name}");
    var copy = new TypeDefinition(type.Namespace, type.Name, type.Attributes);
    types[type] = copy;
    target.Types.Add(copy);
}

// 2. Fields and methods, still without code
foreach (var (type, copy) in types)
{
    copy.BaseType = MapType(type.BaseType, null);
    foreach (var a in type.CustomAttributes) copy.CustomAttributes.Add(MapAttribute(a));

    foreach (var field in type.Fields)
    {
        var f = new FieldDefinition(field.Name, field.Attributes, MapType(field.FieldType, null));
        if (field.HasConstant) f.Constant = field.Constant;
        foreach (var a in field.CustomAttributes) f.CustomAttributes.Add(MapAttribute(a));
        copy.Fields.Add(f);
        fields[field] = f;
    }

    foreach (var method in type.Methods)
    {
        if (method.HasGenericParameters || method.HasOverrides || method.IsPInvokeImpl) throw Stop($"unknown form of {method}");
        var m = new MethodDefinition(method.Name, method.Attributes, MapType(method.ReturnType, null)) { ImplAttributes = method.ImplAttributes };
        foreach (var parameter in method.Parameters)
        {
            var p = new ParameterDefinition(parameter.Name, parameter.Attributes, MapType(parameter.ParameterType, null));
            if (parameter.HasConstant) p.Constant = parameter.Constant;
            foreach (var a in parameter.CustomAttributes) p.CustomAttributes.Add(MapAttribute(a));
            m.Parameters.Add(p);
        }
        copy.Methods.Add(m);
        methods[method] = m;
    }
}

// 3. The code of the methods
foreach (var (method, copy) in methods)
{
    foreach (var a in method.CustomAttributes) copy.CustomAttributes.Add(MapAttribute(a));
    if (method.HasBody) CopyBody(method, copy);
}

Save(args[2]);
Console.WriteLine($"Added {types.Count} types with {methods.Count} methods and {fields.Count} fields");

static Exception Stop(string reason) => new InvalidOperationException($"Stopped, nothing written: {reason}");

static (ModuleDefinition Shell, byte[] PluginBytes, ModuleDefinition Plugin) Open(string path)
{
    var shell = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(path)));
    using var unpacked = new MemoryStream();
    using (var packed = new DeflateStream(new MemoryStream(Resource(shell, PluginResource).GetResourceData()), CompressionMode.Decompress))
        packed.CopyTo(unpacked);
    var bytes = unpacked.ToArray();
    return (shell, bytes, ModuleDefinition.ReadModule(new MemoryStream(bytes)));
}

static EmbeddedResource Resource(ModuleDefinition module, string name) =>
    module.Resources.OfType<EmbeddedResource>().Single(r => r.Name == name);

void CopyBody(MethodDefinition method, MethodDefinition copy)
{
    method.Body.SimplifyMacros();
    var body = copy.Body;
    body.InitLocals = method.Body.InitLocals;
    foreach (var v in method.Body.Variables) body.Variables.Add(new VariableDefinition(MapType(v.VariableType, copy)));

    var map = new Dictionary<Instruction, Instruction>();
    foreach (var i in method.Body.Instructions)
    {
        var c = Instruction.Create(OpCodes.Nop);
        c.OpCode = i.OpCode;
        c.Operand = i.Operand switch
        {
            FieldReference f => MapField(f),
            MethodReference m => MapMethod(m, copy),
            TypeReference t => MapType(t, copy),
            VariableDefinition v => body.Variables[v.Index],
            ParameterDefinition p => p.Index < 0 ? body.ThisParameter : copy.Parameters[p.Index],
            CallSite => throw Stop($"call through a pointer in {method}"),
            var other => other, // numbers, texts and jump targets
        };
        map[i] = c;
        body.Instructions.Add(c);
    }

    // Jump targets, now that every instruction has its copy
    foreach (var c in body.Instructions)
    {
        if (c.Operand is Instruction to) c.Operand = map[to];
        else if (c.Operand is Instruction[] all) c.Operand = all.Select(x => map[x]).ToArray();
    }

    foreach (var h in method.Body.ExceptionHandlers)
        body.ExceptionHandlers.Add(new ExceptionHandler(h.HandlerType)
        {
            TryStart = map[h.TryStart],
            TryEnd = map[h.TryEnd],
            HandlerStart = map[h.HandlerStart],
            HandlerEnd = h.HandlerEnd == null ? null : map[h.HandlerEnd],
            FilterStart = h.FilterStart == null ? null : map[h.FilterStart],
            CatchType = MapType(h.CatchType, copy),
        });
    body.OptimizeMacros();
}

// The Map functions find what an official reference is called in our DLL.
// "context" is the method or type that generic parameters such as T belong to.

TypeReference MapType(TypeReference type, IGenericParameterProvider context)
{
    switch (type)
    {
        case null:
            return null;
        case GenericParameter g:
            if (g.Type == GenericParameterType.Method && context is MethodReference own) return own.GenericParameters[g.Position];
            var owner = context is MethodReference m ? m.DeclaringType : (TypeReference)context;
            return owner.GetElementType().GenericParameters[g.Position];
        case GenericInstanceType g:
            var generic = new GenericInstanceType(MapType(g.ElementType, context));
            foreach (var a in g.GenericArguments) generic.GenericArguments.Add(MapType(a, context));
            return generic;
        case ArrayType a when a.Rank == 1:
            return new ArrayType(MapType(a.ElementType, context));
        case ByReferenceType r:
            return new ByReferenceType(MapType(r.ElementType, context));
        case PointerType p:
            return new PointerType(MapType(p.ElementType, context));
        case TypeSpecification s:
            throw Stop($"unknown form of type {s}");
    }
    if (type.Scope != source && type is not TypeDefinition) return target.ImportReference(type); // from another library
    var definition = type.Resolve();
    return types.TryGetValue(definition, out var copy) ? copy
        : target.GetType(definition.FullName) ?? throw Stop($"our DLL has no {definition.FullName}");
}

FieldReference MapField(FieldReference field)
{
    if (field is FieldDefinition f)
        return fields.TryGetValue(f, out var copy) ? copy
            : target.GetType(f.DeclaringType.FullName)?.Fields.SingleOrDefault(x => x.FullName == f.FullName)
              ?? throw Stop($"our DLL has no {f}");
    var type = MapType(field.DeclaringType, null);
    var element = type.GetElementType();
    return new FieldReference(field.Name,
        field.FieldType is GenericParameter g ? element.GenericParameters[g.Position] : MapType(field.FieldType, element), type);
}

MethodReference MapMethod(MethodReference method, MethodDefinition context)
{
    if (method is GenericInstanceMethod g)
    {
        var generic = new GenericInstanceMethod(MapMethod(g.ElementMethod, context));
        foreach (var a in g.GenericArguments) generic.GenericArguments.Add(MapType(a, context));
        return generic;
    }
    if (method is MethodDefinition d)
        return methods.TryGetValue(d, out var copy) ? copy
            : target.GetType(d.DeclaringType.FullName)?.Methods.SingleOrDefault(x => x.FullName == d.FullName)
              ?? throw Stop($"our DLL has no {d}");
    if (method.DeclaringType is not GenericInstanceType) return target.ImportReference(method);

    if (method.HasGenericParameters) throw Stop($"generic method of a generic type, {method}");
    var type = MapType(method.DeclaringType, context);
    var element = type.GetElementType();
    var reference = new MethodReference(method.Name, target.TypeSystem.Void, type)
    {
        HasThis = method.HasThis,
        ExplicitThis = method.ExplicitThis,
        CallingConvention = method.CallingConvention,
    };
    reference.ReturnType = MapType(method.ReturnType, element);
    foreach (var p in method.Parameters) reference.Parameters.Add(new ParameterDefinition(MapType(p.ParameterType, element)));
    return reference;
}

CustomAttribute MapAttribute(CustomAttribute attribute)
{
    CustomAttributeArgument Value(CustomAttributeArgument v) =>
        v.Value is TypeReference or CustomAttributeArgument[] or CustomAttributeArgument
            ? throw Stop($"unknown value in attribute {attribute.AttributeType}")
            : new(MapType(v.Type, null), v.Value);

    var copy = new CustomAttribute(MapMethod(attribute.Constructor, null));
    foreach (var v in attribute.ConstructorArguments) copy.ConstructorArguments.Add(Value(v));
    foreach (var v in attribute.Properties) copy.Properties.Add(new(v.Name, Value(v.Argument)));
    foreach (var v in attribute.Fields) copy.Fields.Add(new(v.Name, Value(v.Argument)));
    return copy;
}

// Packs the plugin into its shell again, and updates the checksum and size noted there.
void Save(string path)
{
    using var plugin = new MemoryStream();
    target.Write(plugin);
    var bytes = plugin.ToArray();
    using var packed = new MemoryStream();
    using (var deflate = new DeflateStream(packed, CompressionLevel.Optimal, true)) deflate.Write(bytes);

    static string Note(byte[] b) => $"{Convert.ToHexString(SHA1.HashData(b))}|{b.Length}";
    var info = Encoding.UTF8.GetString(Resource(shell, InfoResource).GetResourceData());
    if (!info.Contains(Note(oldPlugin))) throw Stop("the checksum in our DLL has another form");

    Replace(PluginResource, packed.ToArray());
    Replace(InfoResource, Encoding.UTF8.GetBytes(info.Replace(Note(oldPlugin), Note(bytes))));
    using var output = new MemoryStream();
    shell.Write(output);
    File.WriteAllBytes(path, output.ToArray());

    void Replace(string name, byte[] data)
    {
        var old = Resource(shell, name);
        shell.Resources[shell.Resources.IndexOf(old)] = new EmbeddedResource(name, old.Attributes, data);
    }
}
