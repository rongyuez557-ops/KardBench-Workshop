using UAssetAPI.ExportTypes;
using UAssetAPI.FieldTypes;
using UAssetAPI.Kismet.Bytecode.Expressions;
internal sealed partial class CardPatch {
 internal EX_LocalVariable KeywordList17(string name,FunctionExport fn){
  var local=Variable(name,"Array:Byte",fn);
  var field=(FArrayProperty)fn.LoadedProperties.Single(p=>p.Name.ToString()==name);
  var inner=(FByteProperty)field.Inner;
  var keyword=ImportIndex("ECombatKeyword");
  if(keyword.Index==0)keyword=AddImport("ECombatKeyword",ImportIndex("/Script/kards"),"Enum","/Script/CoreUObject");
  field.Inner=new FEnumProperty {Enum=keyword,UnderlyingProp=inner,ElementSize=1,ArrayDim=inner.ArrayDim,Flags=inner.Flags,Name=inner.Name,SerializedType=Name("EnumProperty"),RepNotifyFunc=Name("None")};
  inner.Name=Name("UnderlyingType");
  return local;
 }
}
