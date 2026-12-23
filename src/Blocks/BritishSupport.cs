using UAssetAPI.ExportTypes;
using UAssetAPI.FieldTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;

internal sealed partial class CardPatch
{
    internal void SetTags(params string[] tags)
    {
        var container = Cdo.Data.OfType<StructPropertyData>()
            .Single(p=>p.Name.ToString()=="GameplayTags");
        container.Value.OfType<GameplayTagContainerPropertyData>().Single().Value = tags.Select(Name).ToArray();
    }

    internal KismetExpression GameplayTag(string tag)
    {
        var package = ImportIndex("/Script/GameplayTags");
        if (package.Index == 0) package = AddImport("/Script/GameplayTags",new FPackageIndex(0),"Package","/Script/CoreUObject");
        var structure = ImportIndex("GameplayTag");
        if (structure.Index == 0) structure = AddImport("GameplayTag",package,"ScriptStruct","/Script/CoreUObject");
        return new EX_StructConst { Struct = structure, StructSize = 12, Value = [Key(tag)] };
    }

    internal EX_LetObj SetObject(EX_LocalVariable target, KismetExpression value) =>
        new() { VariableExpression=target, AssignmentExpression=value };

    internal void SetTriggers(IEnumerable<string> names)
    {
        var items=names.Select((x,i)=>(UAssetAPI.PropertyTypes.Objects.PropertyData)
            new UAssetAPI.PropertyTypes.Objects.EnumPropertyData(Name(i.ToString())){
                EnumType=Name("ERegisteredCardFunction"),InnerType=Name("ByteProperty"),Value=Name("ERegisteredCardFunction::"+x)
            }).ToArray();
        SetCdo("usedTriggers",new UAssetAPI.PropertyTypes.Objects.ArrayPropertyData(Name("usedTriggers")){ArrayType=Name("ByteProperty"),Value=items});
    }

    internal FunctionExport AddOverride(CardPatch donor,string name)
    {
        var template = donor.Function(name);
        var function = Asset.DeserializeJsonObject<FunctionExport>(donor.Asset.SerializeJsonObject(template));
        var inherited = NativeFunction("BaseCardObject",name);
        var index = new FPackageIndex(Asset.Exports.Count+1);
        function.ObjectName = Name(template.ObjectName.ToString());
        function.LoadedProperties=function.LoadedProperties.Where(p=>p.PropertyFlags.HasFlag(EPropertyFlags.CPF_Parm)).ToArray();
        foreach (var field in function.LoadedProperties)
        {
            field.Name = Name(field.Name.ToString());
            field.SerializedType = Name(field.SerializedType.ToString());
            field.RepNotifyFunc = Name("None");
            if(field is FEnumProperty e)
            {
                var value = donor.Asset.Imports[-e.Enum.Index-1].ObjectName.ToString();
                e.Enum=ImportIndex(value);
                if(e.Enum.Index==0)e.Enum=AddImport(value,ImportIndex("/Script/kards"),"Enum","/Script/CoreUObject");
                e.UnderlyingProp.Name = Name(e.UnderlyingProp.Name.ToString());
                e.UnderlyingProp.SerializedType = Name(e.UnderlyingProp.SerializedType.ToString());
                e.UnderlyingProp.RepNotifyFunc = Name("None");
            }
        }
        function.ClassIndex = ImportIndex("Function");
        function.SuperIndex = inherited;
        function.SuperStruct = inherited;
        function.TemplateIndex = ImportIndex("Default__Function");
        function.OuterIndex = Index(Class);
        foreach(var field in function.LoadedProperties.OfType<FObjectProperty>())
        {
            if (donor.Asset.Imports[-field.PropertyClass.Index-1].ObjectName.ToString()!="BaseCardObject")
                throw new InvalidDataException("Unmapped event object argument: "+field.Name);
            field.PropertyClass=NativeCard;
        }
        function.ScriptBytecode=[Ret(),new EX_EndOfScript()];
        function.SerializationBeforeSerializationDependencies = [inherited];
        function.CreateBeforeSerializationDependencies = [index,NativeCard];
        function.CreateBeforeCreateDependencies = [Index(Class),inherited];
        Asset.Exports.Add(function);
        Class.Children = [index, ..Class.Children];
        Class.FuncMap.Add(function.ObjectName,index);
        Class.CreateBeforeSerializationDependencies.Add(index);
        return function;
    }
}
