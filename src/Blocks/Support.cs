using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.FieldTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.UnrealTypes;

internal sealed partial class CardPatch
{
    internal FPackageIndex EnsureOwner(string name)
    {
        var current = ImportIndex(name);
        if (current.Index != 0) return current;
        var package = name == "FunctionLibrary" ? "/Script/kards" :
            name.StartsWith("Kismet", StringComparison.Ordinal) ? "/Script/Engine" :
            throw new InvalidDataException("Missing native class " + name);
        var owner = ImportIndex(package);
        if (owner.Index == 0)
            throw new InvalidDataException("Missing native package " + package);
        return AddImport(name, owner, "Class", "/Script/CoreUObject");
    }

    internal FPackageIndex EnsureDefault(string name)
    {
        var current = ImportIndex("Default__" + name);
        if (current.Index != 0) return current;
        EnsureOwner(name);
        return AddImport("Default__" + name, ImportIndex("/Script/Engine"), name, "/Script/Engine");
    }

    private FPackageIndex AddImport(string name, FPackageIndex owner, string className, string classPackage)
    {
        Asset.Imports.Add(new Import {
            ObjectName = Name(name), OuterIndex = owner,
            ClassName = Name(className), ClassPackage = Name(classPackage),
        });
        return new FPackageIndex(-Asset.Imports.Count);
    }

    internal EX_LocalVariable Variable(string name, string kind, FunctionExport fn = null)
    {
        fn ??= Graph;
        if (fn.LoadedProperties.Any(p => p.Name.ToString() == name)) return Local(fn,name);
        var parts = kind.Split(':');
        FProperty Type(string type, string field) {
            FProperty p = type switch {
                "Byte" => new FByteProperty {Enum=new FPackageIndex(0),ElementSize=1},
                "Object" => new FObjectProperty {PropertyClass=NativeCard,ElementSize=8},
                "Bool" => new FBoolProperty {FieldSize=1,ByteMask=1,FieldMask=255,NativeBool=true,ElementSize=1},
                "Array" => new FArrayProperty {Inner=Type(parts[1],field),ElementSize=16},
                _ => new FGenericProperty {ElementSize=type switch {"Int"=>4,"Byte"=>1,"Name"=>8,"Str"=>16,"Text"=>24,_=>throw new InvalidDataException(type)}}
            };
            p.ArrayDim=EArrayDim.TArray;
            p.Flags=EObjectFlags.RF_Public;
            p.Name=Name(field);
            p.SerializedType=Name(type+"Property");
            p.RepNotifyFunc=Name("None");
            return p;
        }
        fn.LoadedProperties=[..fn.LoadedProperties, Type(parts[0], name)];
        return Local(fn,name);
    }

    internal void ReplaceFunction(FunctionExport function, Flow flow) => function.ScriptBytecode=flow.Assemble(Asset);
    internal EX_LetObj ResolveStaticCard(EX_LocalVariable destination,string name) => new()
    {
        VariableExpression=destination,
        AssignmentExpression=FunctionLibraryCall("GetStaticCard",Key(name))
    };

    internal EX_CallMath FunctionLibraryCall(string name,params KismetExpression[] parameters)
    {
        var library=EnsureOwner("FunctionLibrary");
        var index=Asset.Imports.FindIndex(x=>x.OuterIndex.Index==library.Index &&
            x.ClassName.ToString()=="Function" && x.ObjectName.ToString()==name);
        if(index<0 && name!="GetStaticCard")
            throw new InvalidDataException("Expected a verified FunctionLibrary import for "+name);
        return new EX_CallMath {
            StackNode=index>=0?new FPackageIndex(-index-1):NativeFunction("FunctionLibrary",name),
            Parameters=parameters
        };
    }
    internal EX_NameConst Key(string value) => new() {Value=Name(value)};
    internal EX_ByteConst Byte(byte value) => new() {Value=value};
    internal EX_Self Self() => new();
    internal EX_InstanceVariable Field(string name) => Member(Index(Class),name);
    internal EX_LetBool StoreBool(KismetExpression variable,KismetExpression value) =>
        new() {VariableExpression=variable,AssignmentExpression=value};
    internal EX_SetArray SetArray(KismetExpression variable, params KismetExpression[] values) =>
        new() {AssigningProperty=variable,Elements=values};
    internal EX_Context ValueOn(KismetExpression target,string field)
    {
        var property=Member(field);
        var context=Context(target,property);
        context.RValuePointer=property.Variable;
        return context;
    }
    internal EX_CallMath Valid(KismetExpression value) =>
        new() {StackNode=NativeFunction("KismetSystemLibrary","IsValid"),Parameters=[value]};
    internal void SetCdo(string field, PropertyData value)
    {
        Drop(field);
        Cdo.Data.Add(value);
    }

    internal void ImportCdo(CardPatch source,string field)
    {
        var value=source.Cdo.Data.SingleOrDefault(p=>p.Name.ToString()==field);
        Drop(field);
        if (value is null) return;
        var copy=Asset.DeserializeJsonObject<PropertyData>(source.Asset.SerializeJsonObject(value));
        Cdo.Data.Add(copy);
    }

    internal void Relocate(string before, string after,string destinationPackage)
    {
        for (int i=0;i<Asset.GetNameMapIndexList().Count;i++)
        {
            var name=Asset.GetNameReference(i).ToString();
            if (!name.Contains(before,StringComparison.Ordinal)) continue;
            if(name.StartsWith("/Game/",StringComparison.Ordinal) && name.EndsWith("/"+before,StringComparison.Ordinal))
                Asset.SetNameReference(i,new FString(destinationPackage));
            else
                Asset.SetNameReference(i,new FString(name.Replace(before,after,StringComparison.Ordinal)));
        }
        Asset.FolderName=new FString(destinationPackage);
    }
}
