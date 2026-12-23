using UAssetAPI.ExportTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
internal sealed partial class CardPatch {
 internal static readonly string[] DualFns={"IsValidAsFirstTarget","IsValidAsSecondTarget","AreBothTargetsValid","CanPlayFromHand"};
 internal KismetExpression UnitType(KismetExpression x,byte first=3,byte last=7){
  KismetExpression test=Math("EqualEqual_ByteByte",ValueOn(x,"Type"),Byte(first));
  for(byte i=(byte)(first+1);i<=last;i++)test=Math("BooleanOR",test,Math("EqualEqual_ByteByte",ValueOn(x,"Type"),Byte(i)));
  return test;
 }
 internal void CheckPair(Flow f,FunctionExport fn,Block pair,KismetExpression a,KismetExpression b,string fail,bool checkFirst=true,bool checkSecond=true){
  var valid=Variable("PairUnit","Bool",fn);
  void Check(KismetExpression x,string side,string kind){
   f.Unless(Valid(x),fail);
   f.Unless(UnitType(x),fail);
   f.Add(NativeOn(x,"IsLocatedOnBoard",valid));f.Unless(valid,fail);
   if(!string.IsNullOrEmpty(kind)&&kind!="unit"){
    if(kind=="air")f.Unless(UnitType(x,4,5),fail);
    else if(kind=="ground")f.Unless(Math("BooleanOR",UnitType(x,3,3),UnitType(x,6,7)),fail);
    else{
     int num=System.Array.IndexOf(new[]{"","","","tank","fighter","bomber","infantry","artillery"},kind);
     if(num<3)throw new InvalidDataException("双指向类型无效");
     f.Unless(UnitType(x,(byte)num,(byte)num),fail);
    }
   }
   if(side!="any")f.Unless(Math(side=="ally"?"EqualEqual_ByteByte":"NotEqual_ByteByte",ValueOn(x,"side"),Member("side")),fail);
  }
  if(checkFirst)Check(a,pair.left,pair.filter);
  if(checkSecond)Check(b,pair.right,pair.zone);
  if(checkFirst&&checkSecond){
   f.Unless(Math("NotEqual_IntInt",ValueOn(a,"cardID"),ValueOn(b,"cardID")),fail);
   if(pair.relation!="any")f.Unless(Math(pair.relation=="same"?"EqualEqual_ByteByte":"NotEqual_ByteByte",ValueOn(a,"side"),ValueOn(b,"side")),fail);
  }
 }
 internal void SetupPair(CardPatch donor,Block pair){
  foreach(var name in DualFns){
   var fn=AddOverride(donor,name);
   var f=new Flow();
   EX_LocalVariable L(string k)=>Local(fn,k);
   bool play=name=="CanPlayFromHand",both=name=="AreBothTargetsValid";
   var ok=Out(L(play?"canIt":both?"bothTargetsAreValid":name=="IsValidAsFirstTarget"?"isValidAsFirstTarget":"isValidAsSecondTarget"));
   var reason=Out(L("reason"));
   f.Add(SetBool(ok,Flag(false)),Set(reason,Text("no_valid_targets")));
   if(play){
    var a=Variable("First","Object",fn);var b=Variable("Second","Object",fn);
    var hasA=Variable("HasFirst","Bool",fn);var hasB=Variable("HasSecond","Bool",fn);
    var output=Out(L("targetedCard"));
    f.Add(Set(Out(L("reasonParam1")),Text("")),Set(Out(L("reasonParam2")),Text("")),
      CardFunctions("GetTwoTargetedCards",Self(),hasA,hasB,a,b),Set(output,a));
    f.Unless(hasA,"return");
    f.Unless(hasB,"possible");
    f.Add(Set(output,b));CheckPair(f,fn,pair,a,b,"return");f.Jump("accept");
    f.Label("possible",new EX_Nothing());
    CheckPair(f,fn,pair,a,b,"return",true,false);
    var found=Variable("FoundSecond","Bool",fn);
    f.Add(CardFunctions("BoardHasValidSecondTarget",Self(),a,found,Variable("Possible","Object",fn),Variable("Why","Str",fn)));
    f.Unless(found,"return");f.Label("accept",new EX_Nothing());
   }else if(both){
    CheckPair(f,fn,pair,L("firstTargetCard"),L("secondTargetCard"),"return");
   }else{
    var x=L("targetedCard");
    CheckPair(f,fn,pair,x,x,"return",name=="IsValidAsFirstTarget",name=="IsValidAsSecondTarget");
   }
   f.Add(SetBool(ok,Flag(true)),Set(reason,Text("")));
   f.Finish();ReplaceFunction(fn,f);
  }
  RegisterScriptImports(DualFns);
 }
 internal static readonly string[] AuraEvents={"OnEnterPlay","OnLeaveBoardOrOwner","OnSuppressed","OnOtherCardEnterPlay","OnOtherCardLeaveBoardOrOwner","OnAfterOtherCardSuppressed","OnOtherCardReceiveDamage","OnAfterOtherCardGainDefense","OnAfterOtherCardDefenseIsSet","OnOtherCardFullyRepaired","OnOtherCardBecomingVeteran","OnStartOfTurn"};
 internal void EmitAura(Block a,string callback,Flow f,FunctionExport fn,EventDef ev,Action<EX_LocalVariable> check17){
  var id=Member("cardID");
  var active=Variable("AuraActive","Bool",fn);var buff=Variable("AuraApplied","Bool",fn);var result=Variable("AuraResult","Bool",fn);
  bool removeSource=callback is "OnLeaveBoardOrOwner" or "OnSuppressed";
  bool removeTarget=callback=="OnOtherCardLeaveBoardOrOwner";
  bool all=removeSource||callback is "OnEnterPlay" or "OnStartOfTurn" or "OnCardLocationMoved" or "OnOtherCardLocationMoved" or "OnOtherCardAbilitiesChanged" or "OnAfterAttack";
  if(!removeSource){
   f.Add(Native("IsLocatedOnBoard",active));f.Unless(active,"AuraDone");
   f.Unless(Math("Not_PreBool",Member("isSuppressed")),"AuraDone");
  }
  EX_LocalVariable card;
  EX_LocalVariable at=null;
  if(all){
   var list=Variable("AuraList",removeSource?"Array:Int":"Array:Object",fn);
   at=Variable("AuraIndex","Int",fn);card=Variable("AuraCard","Object",fn);
   f.Add(removeSource?Native("getCardsBuffedByThisCard",list):CardFunctions("GetAllUnitsOnBoard",Flag(false),list),Set(at,Int(0)));
   f.Label("AuraLoop",new EX_Nothing());f.Unless(Math("Less_IntInt",at,Array("Array_Length",list)),"AuraDone");
   if(removeSource){
    var targetId=Variable("AuraId","Int",fn);
    f.Add(Array("Array_Get",list,at,targetId),CardFunctions("GetCardFromID",targetId,card));
   }else f.Add(Array("Array_Get",list,at,card));
  }else card=Local(fn,ev.obj);
  f.Unless(Valid(card),"AuraNext");
  f.Add(NativeOn(card,"isBuffedByCard",id,buff));
  void Apply(bool drop){
   if(a.atk!=0)f.Add(CardFunctions("ChangeAttack",card,id,Int(drop?0:a.atk),Byte((byte)(drop?4:0)),Flag(false),result));
   if(a.opcost!=0)f.Add(CardFunctions("ChangeOperationCost",card,id,Int(drop?0:a.opcost),Byte((byte)(drop?4:0)),Flag(true),Flag(false),Flag(false)));
  }
  if(!removeSource&&!removeTarget){
   f.Unless(UnitType(card),"AuraNext");
   f.Add(NativeOn(card,"IsLocatedOnBoard",active));f.Unless(active,"AuraRemove");
   if(a.target=="self")f.Unless(Math("EqualEqual_IntInt",ValueOn(card,"cardID"),id),"AuraNext");
   if(a.target=="friends")f.Unless(Math("NotEqual_IntInt",ValueOn(card,"cardID"),id),"AuraNext");
   if(a.target!="everyone")f.Unless(Math(a.target=="enemies"?"NotEqual_ByteByte":"EqualEqual_ByteByte",ValueOn(card,"side"),Member("side")),"AuraRemove");
   if(a.filter=="air"){
    f.Unless(UnitType(card,4,5),"AuraRemove");
   }else if(a.filter!="all"){
    byte kind=a.filter switch{"infantry"=>6,"tank"=>3,"fighter"=>4,"bomber"=>5,"artillery"=>7,_=>throw new InvalidDataException("兵种不正确")};
    f.Unless(Math("EqualEqual_ByteByte",ValueOn(card,"Type"),Byte(kind)),"AuraRemove");
   }
   if(a.threshold>0){
    var hp=Variable("AuraHp","Int",fn);f.Add(NativeOn(card,"getTotalDefense",hp));
    f.Unless(Math("GreaterEqual_IntInt",hp,Int(a.threshold)),"AuraRemove");
   }
   if(a.test!=null)check17(card);
   f.Unless(Math("Not_PreBool",buff),"AuraNext");Apply(false);f.Jump("AuraNext");
   f.Label("AuraRemove",new EX_Nothing());
  }
  f.Unless(buff,"AuraNext");Apply(true);
  f.Label("AuraNext",new EX_Nothing());
  if(all){f.Add(Set(at,Math("Add_IntInt",at,Int(1))));f.Jump("AuraLoop");}
  f.Label("AuraDone",new EX_Nothing());
 }
}
