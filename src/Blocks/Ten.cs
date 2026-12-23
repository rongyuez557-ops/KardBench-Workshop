using UAssetAPI.ExportTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.UnrealTypes;
record Official(string title,string kind,string nation,string code);
internal sealed partial class CardPatch {
 internal EX_NameConst OfficialKey(string name){
  int pos=name.LastIndexOf('_');
  return pos>0 && int.TryParse(name[(pos+1)..],out int n)&&n.ToString()==name[(pos+1)..]?new EX_NameConst{Value=new FName(Asset,name[..pos],n+1)}:Key(name);
 }
 internal void Filter10(Block b,Flow f,FunctionExport fn,KismetExpression x,string skip,string prefix){
  if(b.nation!="any"){
   int nation=System.Array.IndexOf(new[]{"","Germany","Britain","Japan","Soviet","USA","France","Italy","Poland","Finland","Anzac"},b.nation);
   if(nation<=0)throw new InvalidDataException("未知阵营");
   f.Unless(Math("EqualEqual_ByteByte",ValueOn(x,"faction"),Byte((byte)nation)),skip);
  }
  if(b.filter=="weather"){
   var flags=new[]{"rain","sunny","storm"}.Select(t=>{
    var hit=Variable(prefix+t,"Bool",fn);
    f.Add(NativeOn(x,"getHasGameplayTag",GameplayTag("subtype."+t),hit));return hit;
   }).ToArray();
   f.Unless(Math("BooleanOR",flags[0],Math("BooleanOR",flags[1],flags[2])),skip);
  }else if(b.filter=="unit")f.Unless(UnitType(x),skip);
  else if(b.filter=="air")f.Unless(UnitType(x,4,5),skip);
  else if(b.filter!="all"){
   int kind=System.Array.IndexOf(new[]{"","","order","tank","fighter","bomber","infantry","artillery"},b.filter);
   if(kind<2)throw new InvalidDataException("未知类型");
   f.Unless(Math("EqualEqual_ByteByte",ValueOn(x,"Type"),Byte((byte)kind)),skip);
  }
  if(b.threshold<99){
   var cost=Variable(prefix+"K","Int",fn);f.Add(NativeOn(x,"getTotalKreditCost",cost));
   f.Unless(Math("LessEqual_IntInt",cost,Int(b.threshold)),skip);
  }
 }
 internal void All10(Flow f,FunctionExport fn,string prefix,string zone,KismetExpression side,Action<EX_LocalVariable,string> body,KismetExpression center14=null){
  var cards=Variable(prefix+"Cards","Array:Object",fn);var x=Variable(prefix+"Card","Object",fn);
  var at=Variable(prefix+"At","Int",fn);var ok=Variable(prefix+"Ok","Bool",fn);
  string skip=prefix+"Skip",end=prefix+"End";
  if(center14!=null)f.Add(CardFunctions("GetAdjacentCards",center14,Flag(false),cards),Set(at,Int(0)));
  else if(zone is "pool24" or "elite24"){
   var reserve24=Variable(prefix+"Reserve","Bool",fn);
   f.Add(CardFunctions("IsCardReserved",Member("name"),reserve24),CardFunctions("GetAllActiveStaticCards",Flag(false),reserve24,cards),Set(at,Int(0)));
  }
  else if(zone is "support" or "front"){
   if(side==null)throw new InvalidDataException("前线或支援阵线需要选择阵营");
   f.Add(zone=="front"?CardFunctions("GetCardsInFrontlineBySide",side,Flag(false),cards):CardFunctions("GetCardsInSupportLineBySide",side,Flag(true),Flag(false),cards),Set(at,Int(0)));
  }else f.Add(zone=="board"?CardFunctions("GetAllUnitsOnBoard",Flag(false),cards):CardFunctions("GetAllCards",cards),Set(at,Int(0)));
  f.Label(prefix+"Loop",new EX_Nothing());
  f.Unless(Math("Less_IntInt",at,Array("Array_Length",cards)),end);
  f.Add(Array("Array_Get",cards,at,x));f.Unless(Valid(x),skip);
  if(side!=null)f.Unless(Math("EqualEqual_ByteByte",ValueOn(x,"side"),side),skip);
  if(zone=="both"){
   var second=Variable(prefix+"Deck","Bool",fn);
   f.Add(NativeOn(x,"IsLocatedInHand",ok),NativeOn(x,"IsLocatedInDeck",second));
   f.Unless(Math("BooleanOR",ok,second),skip);
  }else if(zone=="elite24")f.Unless(Math("EqualEqual_ByteByte",ValueOn(x,"rarity"),Byte(4)),skip);
  else if(zone is not ("raw" or "pool24")){
   f.Add(NativeOn(x,zone switch{"board" or "front" or "support"=>"IsLocatedOnBoard","deck"=>"IsLocatedInDeck","hand"=>"IsLocatedInHand",_=>throw new InvalidDataException("未知区域")},ok));f.Unless(ok,skip);
  }
  body(x,skip);
  f.Label(skip,new EX_Nothing());f.Add(Set(at,Math("Add_IntInt",at,Int(1))));f.Jump(prefix+"Loop");
  f.Label(end,new EX_Nothing());
 }
 internal void Price10(Block b,Flow f,FunctionExport fn,string callback,Action<EX_LocalVariable> check25){
  var result=Variable("PriceResult","Bool",fn);
  bool remove=callback is "OnSuppressed" or "OnLeaveBoardOrOwner";
  if(!remove){
   f.Add(Native("IsLocatedOnBoard",result));f.Unless(result,"PriceDone");
   f.Unless(Math("Not_PreBool",Member("isSuppressed")),"PriceDone");
  }
  var active=Variable("PriceApplied","Bool",fn);
  All10(f,fn,"Price","raw",null,(x,skip)=>{
   f.Add(NativeOn(x,"isBuffedByCard",Member("cardID"),active));
   if(!remove){
    f.Unless(Math("EqualEqual_ByteByte",ValueOn(x,"side"),Member("side")),"DropPrice");
    var hand=Variable("PriceHand","Bool",fn);var deck=Variable("PriceDeck","Bool",fn);
    f.Add(NativeOn(x,"IsLocatedInHand",hand),NativeOn(x,"IsLocatedInDeck",deck));
    f.Unless(b.zone=="both"?Math("BooleanOR",hand,deck):b.zone=="deck"?deck:hand,"DropPrice");
    Filter10(b,f,fn,x,"DropPrice","PriceKind");check25(x);
    f.Unless(Math("Not_PreBool",active),skip);
    f.Add(CardFunctions("ChangeKreditCost",x,Member("cardID"),Int(b.n),Byte(0),Flag(false),result));f.Jump(skip);
    f.Label("DropPrice",new EX_Nothing());
   }
   f.Unless(active,skip);
   f.Add(CardFunctions("ChangeKreditCost",x,Member("cardID"),Int(0),Byte(4),Flag(false),result));
  });
  f.Label("PriceDone",new EX_Nothing());
 }
 internal void Damage10(Block b,Flow f,FunctionExport fn){
  var dmg=Local(fn,"damage");
  if(b.op=="power"){
   var output=Out(Local(fn,"newDamage"));var slots=Variable("Slots","Int",fn);
   f.Add(Set(output,dmg),CardFunctions("GetMaxKreditsBySide",Member("side"),slots));
   f.Unless(Math("LessEqual_IntInt",slots,Int(b.threshold)),"return");
   f.Add(Set(output,Math("Multiply_IntInt",dmg,Int(b.n))));
  }else{
   var add=Out(Local(fn,"damageToAdd"));var last=Out(Local(fn,"reRunAtEnd"));var x=Local(fn,"toCard");
   f.Add(Set(add,Int(0)),SetBool(last,Flag(false)));
   f.Unless(Local(fn,"fromAttack"),"return");f.Unless(Valid(x),"return");
   var board=Variable("Active","Bool",fn);
   f.Add(Native("IsLocatedOnBoard",board));f.Unless(board,"return");f.Unless(Math("Not_PreBool",Member("isSuppressed")),"return");
   f.Unless(Math("EqualEqual_ByteByte",Member("side"),ValueOn(x,"side")),"return");
   Filter10(b,f,fn,x,"return","Cap");
   var armor=Variable("Armor","Int",fn);var net=Variable("Net","Int",fn);
   f.Add(NativeOn(x,"getTotalHeavyArmor",armor),Set(net,Math("Subtract_IntInt",dmg,armor)));
   f.Unless(Math("Greater_IntInt",net,Int(b.n)),"return");
   f.Add(Set(add,Math("Subtract_IntInt",Int(b.n),net)),SetBool(last,Flag(true)));
  }
 }
 internal void Pools10(Block b,Flow f,FunctionExport fn,EX_LocalVariable options,EX_LocalVariable index){
  var phase=Variable("SecondPick","Bool",fn);var found=Variable("Selected","Bool",fn);
  f.Add(CardFunctions("JSON_GetBool",Self(),Text("TenChosen"),phase,found));
  void Deck(string key,string prefix){
   KismetExpression side=Member("side");
   if(key=="enemy"){var enemy=Variable(prefix+"Side","Byte",fn);f.Add(Native("GetOppositeSide",enemy));side=enemy;}
   All10(f,fn,prefix,"deck",side,(x,skip)=>f.Add(Set(index,Array("Array_Add",options,x))));
  }
  f.Unless(found,"FirstPool");Deck(b.right,"SecondPool");f.Jump("PoolsDone");
  f.Label("FirstPool",new EX_Nothing());Deck(b.left,"FirstDeck");f.Label("PoolsDone",new EX_Nothing());
 }
}
