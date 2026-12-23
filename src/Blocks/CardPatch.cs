using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.Kismet;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.UnrealTypes;
internal sealed partial class CardPatch
{
    internal UAsset Asset { get; }
    internal NormalExport Cdo { get; }
    internal ClassExport Class { get; }
    internal FunctionExport Graph { get; }
    internal FPackageIndex NativeCard { get; }
    internal FPackageIndex GraphIndex => Index(Graph);
    private readonly List<(FunctionExport Callback, int Entry)> callbacks = new();

    internal CardPatch(UAsset asset)
    {
        Asset = asset;
        Class = asset.Exports.OfType<ClassExport>().Single();
        Cdo = asset.Exports.OfType<NormalExport>().SingleOrDefault(x => x.ObjectName.ToString().StartsWith("Default__"));
        Graph = asset.Exports.OfType<FunctionExport>().SingleOrDefault(x => x.ObjectName.ToString().StartsWith("ExecuteUbergraph_"));
        NativeCard = ImportIndex("BaseCardObject");
    }

    internal FunctionExport Function(string name) => Asset.Exports.OfType<FunctionExport>().Single(e => e.ObjectName.ToString() == name);
    internal FName Name(string text) => new(Asset, text);
    internal FPackageIndex Index(Export value) => new(Asset.Exports.IndexOf(value) + 1);
    internal FPackageIndex ImportIndex(string name) => new(-1 - Asset.Imports.FindIndex(x => x.ObjectName.ToString() == name));
    internal string EnumValue(string field) => Cdo.Data.OfType<EnumPropertyData>().Single(x => x.Name.ToString() == field).Value.ToString();
    internal void EnumValue(string field, string value) => Cdo.Data.OfType<EnumPropertyData>().Single(x => x.Name.ToString() == field).Value = Name(value);
    internal void Drop(params string[] names) => Cdo.Data.RemoveAll(prop => names.Contains(prop.Name.ToString(), StringComparer.Ordinal));
    internal void Bool(string field, bool value)
    {
        var property = Cdo.Data.OfType<BoolPropertyData>().SingleOrDefault(x => x.Name.ToString() == field);
        if (property is null) Cdo.Data.Add(new BoolPropertyData(Name(field)) { Value = value });
        else { property.Value = value; property.IsZero = false; }
    }

    internal void CopyCdo(UAsset donor, string field)
    {
        var prop = donor.Exports.OfType<NormalExport>().SingleOrDefault(e => e.ObjectName.ToString().StartsWith("Default__"))
            .Data.Single(item => item.Name.ToString() == field);
        Drop(field);
        var copy = Asset.DeserializeJsonObject<PropertyData>(donor.SerializeJsonObject(prop));
        copy.Name = Name(field);
        if (copy is SoftObjectPropertyData path)
        {
            var reference = path.Value;
            path.Value = new FSoftObjectPath(new FTopLevelAssetPath(
                Name(reference.AssetPath.PackageName.ToString()), Name(reference.AssetPath.AssetName.ToString())),
                reference.SubPathString);
        }
        Cdo.Data.Add(copy);
    }

    internal void Triggers(params string[] names)
    {
        var array = Cdo.Data.OfType<ArrayPropertyData>().Single(p => p.Name.ToString() == "usedTriggers");
        var sample = (EnumPropertyData)array.Value.First();
        array.Value = names.Select((name, i) =>
        {
            var copy = Asset.DeserializeJsonObject<EnumPropertyData>(Asset.SerializeJsonObject(sample));
            copy.Name = Name(i.ToString());
            copy.Value = Name("ERegisteredCardFunction::" + name);
            return (PropertyData)copy;
        }).ToArray();
    }

    internal void RenameOverride(string before, string after)
    {
        var export = Function(before);
        var import = Asset.Imports.Single(p => p.ObjectName.ToString() == before && p.OuterIndex.Index == NativeCard.Index);
        var old = export.ObjectName;
        var replacement = Name(after);
        export.ObjectName = replacement;
        import.ObjectName = replacement;
        if (!Class.FuncMap.Remove(old, out var functionIndex))
            throw new InvalidDataException($"Missing function in class map: {before}");
        Class.FuncMap.Add(replacement, functionIndex);
    }

    internal FPackageIndex NativeFunction(string owner, string function)
    {
        var container = EnsureOwner(owner);
        if (container.Index >= 0) throw new InvalidDataException("Missing function owner " + owner);
        var index = Asset.Imports.FindIndex(i => i.OuterIndex.Index == container.Index && i.ObjectName.ToString() == function);
        if (index < 0)
        {
            var sample = Asset.Imports.FirstOrDefault(i => i.ClassName.ToString() == "Function" && i.OuterIndex.Index == container.Index) ?? Asset.Imports.First(i => i.ClassName.ToString() == "Function");
            index = Asset.Imports.Count;
            Asset.Imports.Add(new Import
            {
                ObjectName = Name(function),
                OuterIndex = container,
                ClassName = sample.ClassName,
                ClassPackage = sample.ClassPackage,
                PackageName = sample.PackageName,
            });
        }
        return new FPackageIndex(-index - 1);
    }

    internal KismetPropertyPointer Property(FPackageIndex owner, string field) =>
        new(new FFieldPath([Name(field)], owner));
    internal EX_LocalVariable Local(FunctionExport owner, string field)
    {
        if (!owner.LoadedProperties.Any(p => p.Name.ToString() == field))
            throw new InvalidDataException($"Missing {owner.ObjectName}.{field}");
        return new EX_LocalVariable { Variable = Property(Index(owner), field) };
    }
    internal EX_LocalVariable Local(string field) => Local(Graph, field);
    internal EX_InstanceVariable Member(string field) =>
        new() { Variable = Property(NativeCard, field) };
    internal EX_InstanceVariable Member(FPackageIndex owner, string field) =>
        new() { Variable = Property(owner, field) };

    internal EX_LocalOutVariable Out(EX_LocalVariable local) => new() { Variable = local.Variable };
    internal EX_Let Set(EX_LocalOutVariable local, KismetExpression expr) =>
        new() { Value = local.Variable, Variable = local, Expression = expr };
    internal EX_Let Set(EX_LocalVariable local, KismetExpression expr) =>
        new() { Value = local.Variable, Variable = local, Expression = ReturnInto(expr, local.Variable) };
    internal EX_LetBool SetBool(EX_LocalVariable local, KismetExpression expr) =>
        new() { VariableExpression = local, AssignmentExpression = ReturnInto(expr, local.Variable) };
    internal EX_LetBool SetBool(EX_LocalOutVariable local, KismetExpression expr) =>
        new() { VariableExpression = local, AssignmentExpression = ReturnInto(expr, local.Variable) };
    private static KismetExpression ReturnInto(KismetExpression expr, KismetPropertyPointer target)
    {
        if (expr is EX_Context context) context.RValuePointer = target;
        return expr;
    }
    internal EX_SetArray ClearArray(EX_LocalVariable local) =>
        new() { AssigningProperty = local, Elements = [] };

    internal EX_FinalFunction Native(string name, params KismetExpression[] args) =>
        new() { StackNode = NativeFunction("BaseCardObject", name), Parameters = args };
    internal EX_CallMath Math(string name, params KismetExpression[] args) =>
        new() { StackNode = NativeFunction("KismetMathLibrary", name), Parameters = args };
    internal EX_Context NativeOn(KismetExpression target, string name, params KismetExpression[] args) =>
        Context(target, Native(name, args));
    internal EX_Context CardFunctions(string name, params KismetExpression[] args) =>
        Context(Member("cardFunction"), new EX_LocalVirtualFunction { VirtualFunctionName = Name(name), Parameters = args });
    internal EX_Context Context(KismetExpression target, KismetExpression call) =>
        new()
        {
            ObjectExpression = target,
            ContextExpression = call,
            Offset = call.GetSize(Asset),
            RValuePointer = new KismetPropertyPointer(new FFieldPath([], new FPackageIndex(0)))
        };
    internal EX_Context Array(string name, params KismetExpression[] args) =>
        Context(new EX_ObjectConst { Value = EnsureDefault("KismetArrayLibrary") },
            new EX_FinalFunction { StackNode = NativeFunction("KismetArrayLibrary", name), Parameters = args });

    internal void GraphWith(Flow flow, params (string Callback, string Label)[] entries)
    {
        var entry = new EX_ComputedJump { CodeOffsetExpression = Local("EntryPoint") };
        flow.Body.Insert(0, entry);
        Graph.ScriptBytecode = flow.Assemble(Asset);
        var returnOffset = flow.Address("return");
        foreach (var fn in Asset.Exports.OfType<FunctionExport>().Where(x => x != Graph))
        {
            var eventCall = fn.ScriptBytecode.OfType<EX_LocalFinalFunction>()
                .SingleOrDefault(c => c.StackNode.Index == GraphIndex.Index &&
                                      c.Parameters is [EX_IntConst]);
            if (eventCall is null) continue;
            var configured = entries.SingleOrDefault(x => x.Callback == fn.ObjectName.ToString());
            ((EX_IntConst)eventCall.Parameters[0]).Value = configured.Label is null ? returnOffset : flow.Address(configured.Label);
            callbacks.Add((fn, ((EX_IntConst)eventCall.Parameters[0]).Value));
        }
        foreach (var (name, _) in entries)
            if (!callbacks.Any(x => x.Callback.ObjectName.ToString() == name))
                throw new InvalidDataException($"Missing callback {name}");
    }


    internal void RegisterScriptImports(params string[] only)
    {
        foreach (var function in Asset.Exports.OfType<FunctionExport>().Where(x => x.ScriptBytecode is { Length: > 0 } && (only.Length==0 || only.Contains(x.ObjectName.ToString()))))
        {
            uint offset = 0;
            foreach (var statement in function.ScriptBytecode)
            {
                statement.Visit(Asset, ref offset, (expression, _) =>
                {
                    if (expression is EX_CallMath math) AddDependency(math.StackNode);
                    else if (expression is EX_FinalFunction direct) AddDependency(direct.StackNode);
                    else if (expression is EX_ObjectConst constant) AddDependency(constant.Value);
                });
            }

            void AddDependency(FPackageIndex index)
            {
                if (index.Index >= 0 ||
                    function.CreateBeforeSerializationDependencies.Any(x => x.Index == index.Index) ||
                    function.SerializationBeforeSerializationDependencies.Any(x => x.Index == index.Index)) return;
                function.CreateBeforeSerializationDependencies.Add(index);
            }
        }
    }

    internal void Validate()
    {
        foreach (var f in Asset.Exports.OfType<FunctionExport>().Where(f => f.ScriptBytecode is { Length: > 0 }))
        {
            var problems = KismetCodeLayout.Validate(Asset, f);
            if (problems.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, problems));
        }
    }

    internal static EX_IntConst Int(int value) => new() { Value = value };
    internal static KismetExpression Flag(bool value) => value ? new EX_True() : new EX_False();
    internal static EX_StringConst Text(string value)
    {
        if (value.Any(ch => ch == '\0' || ch > 127))
            throw new ArgumentException("EX_StringConst requires ASCII bytes for Blueprint jump offsets.", nameof(value));
        return new EX_StringConst { Value = value };
    }
    internal static EX_Return Ret() => new() { ReturnExpression = new EX_Nothing() };
}

internal sealed class Flow
{
    internal List<KismetExpression> Body { get; } = new();
    private readonly Dictionary<string, KismetExpression> targets = new();
    private readonly Dictionary<string, int> offsets = new();
    private readonly List<(string Label, Action<uint> Set)> jumps = new();

    internal void Add(params KismetExpression[] code) => Body.AddRange(code);
    internal void Label(string name, KismetExpression first) { targets.Add(name, first); Add(first); }
    internal void Unless(KismetExpression condition, string destination)
    {
        var jump = new EX_JumpIfNot { BooleanExpression = condition };
        Add(jump);
        jumps.Add((destination, position => jump.CodeOffset = position));
    }
    internal void Jump(string destination)
    {
        var jump = new EX_Jump();
        Add(jump);
        jumps.Add((destination, position => jump.CodeOffset = position));
    }
    internal void Finish() { Label("return", CardPatch.Ret()); Add(new EX_EndOfScript()); }
    internal int Address(string label) => offsets[label];
    internal KismetExpression[] Assemble(UAsset asset)
    {
        uint offset = 0;
        foreach (var node in Body)
        {
            foreach (var target in targets.Where(x => ReferenceEquals(node, x.Value)))
                offsets.Add(target.Key, checked((int)offset));
            offset += node.GetSize(asset);
        }
        foreach (var (label, set) in jumps) set(checked((uint)offsets[label]));
        return Body.ToArray();
    }
}
