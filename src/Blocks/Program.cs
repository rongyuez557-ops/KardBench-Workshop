using UAssetAPI.FieldTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.UnrealTypes;
using UAssetAPI.Unversioned;
using static CardPatch;
Console.OutputEncoding=new UTF8Encoding(false);
const string Rel="kards/Content/Blueprints/Cards/Japan/CovertOp/units/card_unit_mod_kamikaze_06_card.uasset";
var src="inputs/"+Path.GetFileName(Rel);
const string old="card_unit_mod_kamikaze_06_card";
var plans=JsonSerializer.Deserialize<Plan[]>(File.ReadAllText(args[0]));
var map=new Usmap("inputs/kards.usmap");
UAsset Read(string p)=>new UAsset(p,EngineVersion.VER_UE5_6,map);
UAsset Read13(string p){
 var item=new UAsset(EngineVersion.VER_UE5_6,map){UseSeparateBulkDataFiles=true};
 using var ms=new MemoryStream();
 foreach(var q in new[]{p,Path.ChangeExtension(p,"uexp")})ms.Write(File.ReadAllBytes(q));
 ms.Position=0;using var rd=new AssetBinaryReader(ms,item);
 item.Read(rd,[1],[]);return item;
}
if(args.Contains("enum")){
 foreach(string k in new[]{"EFactionEnum","ETypeEnum"})Console.WriteLine(k+" "+string.Join(",",map.EnumMap[k].Values.Select(i=>i.Key+"="+i.Value)));
 foreach(var f in args.Skip(3)){
 var a=new UAsset(EngineVersion.VER_UE5_6,map){UseSeparateBulkDataFiles=true};
   using var stream=new MemoryStream();
   foreach(var path in new[]{f,Path.ChangeExtension(f,"uexp")})stream.Write(File.ReadAllBytes(path));
   stream.Position=0;
   using var rd=new AssetBinaryReader(stream,a);
   a.Read(rd,Enumerable.Range(0,512).ToArray(),[]);
 var def=a.Exports.Single(x=>x.ObjectName.ToString().StartsWith("Default__"));
 var bytes=File.ReadAllBytes(Path.ChangeExtension(f,"uexp")).AsSpan((int)def.SerialOffset-File.ReadAllBytes(f).Length,(int)def.SerialSize);
 Console.WriteLine(Path.GetFileName(f)+" "+Convert.ToHexString(bytes));
 }
 return;
}
if(args.Contains("pcindex")){
 var result=new Dictionary<string,object>();
 foreach(string f in Directory.EnumerateFiles("../人机修复-1214/rng/winraw","card*.uasset",SearchOption.AllDirectories)){
  try{
   var a=new UAsset(EngineVersion.VER_UE5_6,map){UseSeparateBulkDataFiles=true};
   using var stream=new MemoryStream();
   foreach(var path in new[]{f,Path.ChangeExtension(f,"uexp")})stream.Write(File.ReadAllBytes(path));
   stream.Position=0;
   using var rd=new AssetBinaryReader(stream,a);
   a.Read(rd,Enumerable.Range(0,512).ToArray(),[]);
   var callbacks=a.Exports.Select(t=>t.ObjectName.ToString()).Where(t=>t.StartsWith("On")||t.StartsWith("Can")||t.StartsWith("Get")).ToArray();
   var tags=a.GetNameMapIndexList().Select(t=>t.ToString()).Where(t=>t.StartsWith("ERegisteredCardFunction::")).ToArray();
   var names=a.GetNameMapIndexList().Select(t=>t.ToString()).ToHashSet();
   result[Path.GetFileNameWithoutExtension(f)]=new {callbacks,tags,counter=names.Contains("GotchaTriggered"),check=names.Contains("ShouldGotchaTrigger")};
  }catch(Exception ex){Console.WriteLine(f+" "+ex.Message);}
 }
 File.WriteAllText("PC蓝图索引.json",JsonSerializer.Serialize(result));
 Console.WriteLine(result.Count);return;
}
var library=JsonSerializer.Deserialize<Library>(File.ReadAllText("events.json"));
var catalog=JsonSerializer.Deserialize<Catalog>(File.ReadAllText("catalog.json"));
var officialRefs=JsonSerializer.Deserialize<Dictionary<string,Official>>(File.ReadAllText("refs.json"));
foreach(var spec in plans){
var fresh=spec.name;
bool order=spec.kind=="order",counter=spec.kind=="gotcha",unit=!order&&!counter;
byte type=spec.kind switch{"infantry"=>6,"tank"=>3,"fighter"=>4,"bomber"=>5,"artillery"=>7,"order"=>2,"gotcha"=>11,_=>throw new InvalidDataException("类型")};
byte faction=spec.nation switch{"Germany"=>1,"Britain"=>2,"Japan"=>3,"Soviet"=>4,"USA"=>5,"France"=>6,"Italy"=>7,"Poland"=>8,"Finland"=>9,"Anzac"=>10,"Neutral"=>12,_=>throw new InvalidDataException("阵营")};
if(spec.operation is <0 or >9||spec.intro.Length>240)throw new InvalidDataException("卡牌属性超限");
if(order&&(!spec.rules.Any(r=>r.@event=="OnPlayedFromHand")||spec.rules.Any(r=>r.@event is not ("OnFrontlineOwnershipChange" or "OnOtherCardOperationKreditsSpent" or "OnAfterOtherCardChangeAttack" or "OnPlayedFromHand" or "hqHit16" or "hqGain16" or "hqSet16" or "OnAfterOtherCardDefenseIsSet" or "OnCardSpawnedInHand" or "OnCounterMeasureTriggered" or "OnIntelTriggered" or "enter16_1" or "enter16_6" or "OnCardDrawnFromDeck" or "OnOtherCardPlayedFromHand" or "OnOtherCardEnterPlay" or "OnOtherCardAttacks" or "OnAfterOtherCardAttacks" or "OnOtherCardDestroyed" or "OnOtherCardSuppressed" or "OnOtherUnitUnpinned" or "OnOtherCardLoseSmokescreen" or "OnOtherCardLeaveBoardOrOwner" or "OnOtherCardReceiveDamage" or "OnOtherCardDealDamage" or "OnEndOfTurn" or "OnStartOfTurn" or "OnOtherCardDrawnFromDeck" or "OnOtherCardSpawnedInHand" or "OnOtherCardDiscarded" or "OnOtherCardSurvivedCombat" or "OnOtherCovertCardPlayedFromHand" or "OnOtherCovertCardSpawned" or "OnSuccesfulDiscard" or "OnOtherCardMoveToFrontline" or "OnAfterOtherCardLeaveBoardOrOwner" or "OnOtherCardLocationMoved" or "OnCardReset" or "OnBeforeStartOfTurn" or "OnOtherCardAbilitiesChanged" or "OnAfterOtherCardGainDefense" or "OnOtherCardFullyRepaired"))))throw new InvalidDataException("指令需要打出时效果，附加时机请使用指令可用的事件");
if(counter&&(spec.rules.Length!=1||spec.rules[0].@event is not ("OnOtherCardPlayedFromHand" or "OnAfterOtherCardAttacks" or "OnEndOfTurn" or "OnOtherCardMoveToFrontline" or "OnOtherCardAttacks" or "OnBeforeOtherCardDeploymentTrigger" or "OnOtherCardDrawnFromDeck" or "OnFrontlineOwnershipChange" or "OnOtherCardDestroyed" or "hqHit16")||spec.rules[0].team!=(spec.rules[0].@event is "OnOtherCardDestroyed" or "hqHit16"?"ally":"enemy")))throw new InvalidDataException("反制需一个支持的触发时机，消灭或总部受伤事件选友方，其他选敌方");
if(fresh.Length!=old.Length)throw new InvalidDataException("length");
var art="t_"+fresh;
var artPath="/Game/Assets/Textures/DIY/Images/Japan/"+art;
var dest=Path.Combine(args[1],Rel.Replace(old,fresh));
if(string.IsNullOrWhiteSpace(spec.title)||spec.title.Length>32||spec.title.Any(char.IsControl))throw new InvalidDataException("卡名应为1至32字符");
string Hash(string file)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
if(Hash(src)!="825484804D4B6BD9370509959098EBA1F8714677AB8170554F652A5FC5B0715E"||Hash(Path.ChangeExtension(src,"uexp"))!="1651FAEB4FC47208A363A33F97F8CC41A3B63BFD72FD56035D49FC102F1C7674")throw new InvalidDataException("模板版本不符");
var asset=Read(src);
var c=new CardPatch(asset);
var top=spec.rules.SelectMany(r=>r.actions.Concat(r.otherwise)).ToArray();
var pair=top.Where(a=>a.op=="dual").SingleOrDefault();
var aura=top.Where(a=>a.op=="aura").SingleOrDefault();
var auraEvents17=aura?.test==null?AuraEvents:AuraEvents.Concat(new[]{"OnCardLocationMoved","OnOtherCardLocationMoved","OnOtherCardAbilitiesChanged","OnAfterAttack"}).ToArray();
string auraWords17="";
void ValidateAura17(Condition t){
 if(t.kind is "and" or "or" or "not"){ValidateAura17(t.a);if(t.kind!="not")ValidateAura17(t.b);return;}
 if(t.left is not ("item" or "self")||!(t.kind is "p15_front" or "p15_support" or "p14_faction" or "p14_name" or "p14_hp" or "isUnit" or "p17_original" or "p17_outside"||t.kind?.StartsWith("is13_")==true||t.kind?.StartsWith("tag14_")==true))throw new InvalidDataException("光环条件仅可判断自身或当前牌的位置、类型、身份、防御和词条");
}
if(aura?.test!=null)ValidateAura17(aura.test);
var gifts=top.Where(a=>a.op=="bestow").ToArray();
string GiftKey(Block x)=>"factory9_"+Array.FindIndex(gifts,t=>ReferenceEquals(t,x));
string Group(string x)=>x switch{"ally"=>"友军","enemy"=>"敌军","any"=>"任意单位",_=>throw new InvalidDataException("目标阵营")};
if(pair!=null){
 if(counter||!spec.rules.Any(r=>r.@event=="OnPlayedFromHand"&&r.test==null&&r.actions.FirstOrDefault()==pair)||pair.relation is not ("same" or "opposite" or "any"))throw new InvalidDataException("双指向须直接连接部署或打出");
 if(pair.left!="any"&&pair.right!="any"&&((pair.left==pair.right&&pair.relation=="opposite")||(pair.left!=pair.right&&pair.relation=="same")))throw new InvalidDataException("目标阵营与关系冲突");
}
if(aura!=null&&(!unit||!spec.rules.Any(r=>r.@event=="Aura"&&r.actions.Length==1&&r.actions[0]==aura&&r.test==null)||aura.atk==0&&aura.opcost==0||aura.atk is < -9 or >9||aura.opcost is < -9 or >9||aura.threshold is <0 or >99||aura.target is not ("self" or "friends" or "allies" or "enemies" or "everyone")))throw new InvalidDataException("光环只用于单位，至少设置一个非零加成");
foreach(var gift in gifts){
 if(counter||!catalog.bestow.ContainsKey(gift.trigger)||gift.children is not {Length:>0}||gift.children.Any(x=>x.op is "grant" or "bestow" or "aura" or "dual" or "duel"||x.target is "first" or "second" or "picked" or "adjacent"))throw new InvalidDataException("授予事件需要独立的触发和动作");
 foreach(var x in gift.children){
  bool holder=x.target is "self" or "allies" or "randomAlly" or "front" or "event";
  if(gift.trigger=="OnOtherCardDealDamage"&&catalog.ops[x.op].fn=="DamageCard"||
    holder&&(gift.trigger,x.op) is ("OnOtherCardReceiveDamage","hitUnit") or ("OnAfterOtherCardGainDefense","defense") or ("OnOtherUnitPinned","pin"))
    throw new InvalidDataException("该动作可能使持有者重复触发同一事件，请更换动作或目标。");
 }
}
var delays=top.Where(x=>x.op=="later").ToArray();
string DelayKey(Block a)=>"TenDelay"+Array.FindIndex(delays,x=>ReferenceEquals(x,a));
var price=top.SingleOrDefault(x=>x.op=="price");
var afterAdjust3=top.SingleOrDefault(x=>x.op=="afterAdjust3");
var adjust3=top.SingleOrDefault(x=>x.op=="adjust3");
var limit=top.SingleOrDefault(x=>x.op=="limit");
var power=top.SingleOrDefault(x=>x.op=="power");
var modifier14=top.SingleOrDefault(x=>x.op=="damageFormula14");
string modifierText14="";
if(modifier14!=null&&power!=null)throw new InvalidDataException("自身伤害改写和指挥点伤害倍率只能选一种");
string[] priceEvents={"OnEnterPlay","OnLeaveBoardOrOwner","OnSuppressed","OnStartOfTurn","OnOtherCardDrawnFromDeck","OnOtherCardSpawnedInHand","OnOtherCardReset","OnOtherCardPlayedFromHand","OnOtherCardDiscarded"};
const string capFn="OnOtherCardDealDamageAddDamage",powerFn="OnCardDealDamage_ModifyDamageDealt";
if(price!=null&&aura!=null)throw new InvalidDataException("同一来源只能放一个持续光环");
var extra=new List<string>();
if(price!=null)extra.AddRange(priceEvents);
if(power!=null||modifier14!=null)extra.Add(powerFn);
if(adjust3!=null&&(!unit||limit!=null))throw new InvalidDataException("伤害增减限单位，不能与减伤上限并存");
if(limit!=null)extra.Add(capFn);
if(extra.Count>0&&!unit)throw new InvalidDataException("持续规则只适用于单位");
foreach(var delay in delays)extra.Add(delay.trigger is "OnEndOfTurn" or "OnStartOfTurn"?delay.trigger:throw new InvalidDataException("延迟时机错误"));
string Callback16(string key)=>key switch{"loseSlot25"=>"OnAfterExtraKreditSlotGain","hqGain16"=>"OnAfterOtherCardGainDefense","hqHit16"=>"OnOtherCardReceiveDamage","hqSet16"=>"OnAfterOtherCardDefenseIsSet","combatDeath16"=>"OnOtherCardDestroyed","fightDeath16"=>"OnOtherCardDestroyed","edgePlay16"=>"OnOtherCardPlayedFromHand","leftPlay16"=>"OnOtherCardPlayedFromHand","rightPlay16"=>"OnOtherCardPlayedFromHand","combatDeal16"=>"OnOtherCardDealDamage","attackHit16"=>"OnOtherCardReceiveDamage","enter16_1"=>"OnOtherCardEnterPlay","enter16_2"=>"OnOtherCardEnterPlay","enter16_3"=>"OnOtherCardEnterPlay","enter16_4"=>"OnOtherCardEnterPlay","enter16_5"=>"OnOtherCardEnterPlay","enter16_6"=>"OnOtherCardEnterPlay",_=>key};
var callbacks=spec.rules.Select(r=>Callback16(r.@event)).Where(n=>n is not ("Aura" or "Price" or "Limit" or "Power" or "Modify14")).Concat(extra).Concat(gifts.Select(x=>x.trigger)).Concat(aura==null?System.Array.Empty<string>():auraEvents17).Concat(new[]{"OnPlayedFromHand","OnAfterAttack"}).Distinct().Where(x=>x!="OnDestroyed").Append("OnDestroyed").ToArray();
var registered=callbacks.Select(k=>library.events[k].reg).Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToArray();
foreach(var cb in callbacks){
 var srcFile=library.events[cb].source;
 if(srcFile!=null){
  var donor13=srcFile.StartsWith("callback13/")?Read13("inputs/"+srcFile):Read("inputs/events/"+srcFile);
  if(!asset.Exports.OfType<FunctionExport>().Any(f=>f.ObjectName.ToString()==cb)){
   var created=c.AddOverride(new CardPatch(donor13),cb);
   if(cb=="OnOtherCardConverted")foreach(var field in created.LoadedProperties.OfType<FArrayProperty>()){
    var inner=field.Inner;
    inner.Name=c.Name(inner.Name.ToString());
    inner.SerializedType=c.Name(inner.SerializedType.ToString());
    inner.RepNotifyFunc=c.Name("None");
   }
  }
 }
}
bool Picks14(Num14 x)=>x!=null&&(x.role=="picked"||TestPick13(x.filter)||Picks14(x.x)||Picks14(x.y));
bool NeedsPick13(IEnumerable<Block> list)=>list.Any(b=>Picks14(b.num14)||b.target is "picked" or "adjacent"||b.op=="store19"&&b.left=="picked"||b.op=="duel"&&(b.left=="picked"||b.right=="picked")||b.left?.StartsWith("picked.")==true||TestPick13(b.test)||b.alternate!=null&&NeedsPick13(b.alternate)||b.children!=null&&b.op is not ("later" or "grant" or "bestow")&&NeedsPick13(b.children));
bool TestPick13(Condition t)=>t!=null&&(Picks14(t.x)||Picks14(t.y)||t.left=="picked"||t.right=="picked"||TestPick13(t.a)||TestPick13(t.b));
bool manual=spec.rules.Where(x=>x.@event=="OnPlayedFromHand").Any(x=>NeedsPick13(x.actions.Concat(x.otherwise))||TestPick13(x.test));
var pincer15=unit&&spec.traits.Contains("hasPincer");
if(pincer15&&(manual||pair!=null))throw new InvalidDataException("夹击使用友方单位指向，请移除额外指向");
var gate15=top.SingleOrDefault(b=>b.op=="gate15");
var light15=top.SingleOrDefault(b=>b.op=="light15");
if(gate15!=null){
 if(pair!=null||!manual||top.Any(x=>x.op=="aim13")||!spec.rules.Any(r=>r.@event=="OnPlayedFromHand"&&r.actions.FirstOrDefault()==gate15))throw new InvalidDataException("自由限定目标请直接连接打出时，并使用指定目标，不能再接双指向或限定目标");
 c.AddOverride(new CardPatch(Read("inputs/events/card_unit_101st_airborne.uasset")),"CanPlayFromHand");
}
if(light15!=null){
 if(!spec.rules.Any(r=>r.@event=="OnPlayedFromHand"&&r.actions.Contains(light15))||TestPick13(light15.test))throw new InvalidDataException("手牌高亮请接在打出下方，不可引用指定目标");
 c.AddOverride(new CardPatch(Read13("inputs/callback13/card_event_air_superiority.uasset")),"ShouldHighlightInHand");
}
var aim13=top.Where(x=>x.op=="aim13").SingleOrDefault();
if(aim13!=null&&(!manual||pair!=null||!spec.rules.Any(r=>r.@event=="OnPlayedFromHand"&&r.actions.FirstOrDefault()==aim13)))throw new InvalidDataException("限定目标须接在部署或打出下方，并配合指定单位动作");
if(pair!=null){
 if(manual)throw new InvalidDataException("双指向请使用 A 或 B，不能再使用单指向");
 manual=true;
 c.SetupPair(new CardPatch(Read("inputs/events/card_event_brandenburgers.uasset")),pair);
}else if((manual||pincer15)&&gate15==null){
 var fn=c.AddOverride(new CardPatch(Read("inputs/events/card_unit_101st_airborne.uasset")),"CanPlayFromHand");
 var card=c.Variable("Target","Object",fn);
 var valid=c.Variable("TargetValid","Bool",fn);
 var output=c.Out(c.Local(fn,"canIt"));
 var reason=c.Out(c.Local(fn,"reason"));
 var f=new Flow();
 f.Add(c.SetBool(output,Flag(false)),c.Set(reason,Text("any_target")),
  c.Set(c.Out(c.Local(fn,"reasonParam1")),Text("")),c.Set(c.Out(c.Local(fn,"reasonParam2")),Text("")),
  c.CardFunctions("GetTargetedCard",c.Self(),valid,card),c.Set(c.Out(c.Local(fn,"targetedCard")),card));
 f.Unless(valid,"return");f.Unless(c.Valid(card),"return");
 f.Unless(c.UnitType(card),"return");
 f.Add(c.NativeOn(card,"IsLocatedOnBoard",valid));f.Unless(valid,"return");
 if(pincer15)f.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(card,"side"),c.Member("side")),"return");
 if(aim13!=null){
  c.Filter10(aim13,f,fn,card,"return","Aim13");
  if(aim13.left!="any")f.Unless(c.Math(aim13.left=="ally"?"EqualEqual_ByteByte":"NotEqual_ByteByte",c.ValueOn(card,"side"),c.Member("side")),"return");
  if(aim13.right=="tankInf"){
   var tank=c.Variable("AimTank","Bool",fn);var infantry=c.Variable("AimInfantry","Bool",fn);
   f.Add(c.NativeOn(card,"IsTank",tank),c.NativeOn(card,"IsInfantry",infantry));f.Unless(c.Math("BooleanOR",tank,infantry),"return");
  }else if(aim13.right!="any"){
   string gate=aim13.right switch{"damaged"=>"IsDamaged","pinned"=>"IsPinned","ground"=>"IsGroundUnit","death"=>"HasCustomAbility",_=>throw new InvalidDataException("目标状态未知")};
   f.Add(aim13.right=="death"?c.NativeOn(card,gate,Text("destruction"),valid):c.NativeOn(card,gate,valid));f.Unless(valid,"return");
  }
 }
 foreach(var rule13 in spec.rules.Where(r=>r.@event=="OnPlayedFromHand"&&r.test==null)){
  foreach(var action13 in rule13.actions.Where(x=>x.target=="picked"&&x.op is "suppress" or "pin" or "retreat")){
   var tag13=action13.op=="suppress"?"cantBeSuppressed":action13.op=="pin"?"cantBePinned":"cantRetreat";
   f.Add(c.NativeOn(card,"HasCustomAbility",Text(tag13),valid));
   f.Unless(c.Math("Not_PreBool",valid),"return");
  }
 }
 f.Add(c.SetBool(output,Flag(true)),c.Set(reason,Text("")));
 f.Finish();c.ReplaceFunction(fn,f);c.RegisterScriptImports("CanPlayFromHand");
}

var labels=new List<string>();
Block pick=null;
IEnumerable<Block> Walk18(IEnumerable<Block> list){
 foreach(var item in list){
  yield return item;
  foreach(var sub in Walk18((item.children??System.Array.Empty<Block>()).Concat(item.alternate??System.Array.Empty<Block>())))yield return sub;
 }
}
int weather18=Walk18(top).Count(x=>x.op=="forecast18");
if(weather18>1||weather18>0&&spec.rules.Any(r=>r.@event=="OnOtherCardForecasted"&&Walk18(r.actions.Concat(r.otherwise)).Any(b=>b.op=="forecast18")))throw new InvalidDataException("直接预报限一次，不能在其他牌预报时再次预报");
bool interactive=weather18>0;
foreach(var r in spec.rules)foreach(var stack in new[]{r.actions,r.otherwise})
 foreach(var b in stack.Where(b=>b.op is "choose" or "selectHand" or "payOrSelect16" or "develop" or "directed" or "discover15" or "fixed16" or "forecast" or "twice")){
  if(interactive||manual||counter||r.@event!="OnPlayedFromHand"&&!(b.op=="selectHand"&&r.@event=="OnStartOfTurn")||stack.Last()!=b||b.op=="choose"&&r.test!=null)
    throw new InvalidDataException("选择限打出末尾一次，手牌选择也可在回合开始末尾，不能同时指定场上目标，二选一需要直接连接打出事件");
  interactive=true;
  if(b.op!="choose")pick=b;
 }
if(pick!=null){
 var donor=new CardPatch(Read("inputs/events/card_event_mod_dispatch_amiens.uasset"));
 c.AddOverride(donor,"OnHandTargetSelected");
 if(pick.op=="selectHand"&&pick.test!=null)c.AddOverride(new CardPatch(Read("inputs/events/card_event_bombing_run.uasset")),"IsValidHandTarget");
 if(pick.op is "develop" or "directed" or "discover15" or "fixed16" or "twice"){
  var preset=pick.op=="directed"?catalog.pools[pick.preset]:null;
  if(preset==null&&pick.op is not ("twice" or "discover15" or "fixed16")){
  if(pick.pool.Length<3||pick.pool.Length>(pick.random?5:3)||pick.pool.Distinct().Count()!=pick.pool.Length||pick.pool.Any(n=>n<1||n>=plans.Length))throw new InvalidDataException("开发候选数量或编号错误");
  }
  var fn=c.AddOverride(donor,"GetChooseSpawnCards");
  var inner=(FObjectProperty)fn.LoadedProperties.OfType<FArrayProperty>().Single().Inner;
  inner.Name=c.Name(inner.Name.ToString());inner.SerializedType=c.Name("ObjectProperty");inner.RepNotifyFunc=c.Name("None");inner.PropertyClass=c.NativeCard;
  var options=c.Variable("Choices","Array:Object",fn);
  var card=c.Variable("Candidate","Object",fn);
  var index=c.Variable("Append","Int",fn);
  var p=new Flow();p.Add(c.ClearArray(options));
  if(pick.op=="discover15"){
   var all=c.Variable("Active15","Array:Object",fn);var pos15=c.Variable("Pos15","Int",fn);
   var reserve=c.Variable("Reserve15","Bool",fn);
   if(pick.n<0||pick.threshold>99||pick.n>pick.threshold)throw new InvalidDataException("开发费用范围无效");
   if(!byte.TryParse(pick.left,out var quality)||quality>4)throw new InvalidDataException("开发稀有度无效");
   p.Add(c.CardFunctions("IsCardReserved",c.Member("name"),reserve),
    c.CardFunctions("GetAllActiveStaticCards",Flag(false),reserve,all),c.Set(pos15,Int(0)));
   p.Label("check15",new EX_Nothing());
   p.Unless(c.Math("Less_IntInt",pos15,c.Array("Array_Length",all)),"end15");
   p.Add(c.Array("Array_Get",all,pos15,card));p.Unless(c.Valid(card),"skip15");
   if(pick.nation!="any"){
    KismetExpression Match15(string key){
     int n=Array.IndexOf(new[]{"","Germany","Britain","Japan","Soviet","USA","France","Italy","Poland","Finland","Anzac"},key);
     if(n<1)throw new InvalidDataException("开发国家无效");
     return c.Math("EqualEqual_ByteByte",c.ValueOn(card,"faction"),c.Byte((byte)n));
    }
    var accept=Match15(pick.nation);
    if(pick.right!="any")accept=c.Math("BooleanOR",accept,Match15(pick.right));
    p.Unless(accept,"skip15");
   }else if(pick.right!="any")throw new InvalidDataException("先选择第一个国家");
   if(quality>0)p.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(card,"rarity"),c.Byte(quality)),"skip15");
   if(pick.filter=="gotcha")p.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(card,"Type"),c.Byte(11)),"skip15");
   c.Filter10(pick with {nation="any",filter=pick.filter=="gotcha"?"all":pick.filter,threshold=99},p,fn,card,"skip15","Disc");
   if(pick.n>0||pick.threshold<99){
    var fee=c.Variable("Fee15","Int",fn);p.Add(c.NativeOn(card,"getTotalKreditCost",fee));
    p.Unless(c.Math("GreaterEqual_IntInt",fee,Int(pick.n)),"skip15");
    p.Unless(c.Math("LessEqual_IntInt",fee,Int(pick.threshold)),"skip15");
   }
   p.Add(c.Set(index,c.Array("Array_Add",options,card)));
   p.Label("skip15",new EX_Nothing());p.Add(c.Set(pos15,c.Math("Add_IntInt",pos15,Int(1))));p.Jump("check15");
   p.Label("end15",new EX_Nothing());
  }else if(pick.op=="twice"){
   c.Pools10(pick,p,fn,options,index);
   var can=c.AddOverride(new CardPatch(Read("inputs/events/card_unit_101st_airborne.uasset")),"CanPlayFromHand");
   var chk=new Flow();
   chk.Add(c.SetBool(c.Out(c.Local(can,"canIt")),Flag(false)),c.Set(c.Out(c.Local(can,"reason")),Text("must_have_at_least_3_cards_in_deck")),c.Set(c.Out(c.Local(can,"reasonParam1")),Text("")),c.Set(c.Out(c.Local(can,"reasonParam2")),Text("")),c.Set(c.Out(c.Local(can,"targetedCard")),new EX_NoObject()));
   foreach(var t in new[]{pick.left,pick.right}.Distinct()){
    KismetExpression side=c.Member("side");if(t=="enemy"){var opp=c.Variable("Opponent","Byte",can);chk.Add(c.Native("GetOppositeSide",opp));side=opp;}
    var ids=c.Variable("Cards"+t,"Array:Int",can);chk.Add(c.CardFunctions("GetDeckByside",side,ids));
    chk.Unless(c.Math("Greater_IntInt",c.Array("Array_Length",ids),Int(2)),"return");
   }
   chk.Add(c.SetBool(c.Out(c.Local(can,"canIt")),Flag(true)),c.Set(c.Out(c.Local(can,"reason")),Text("")));
   chk.Finish();c.ReplaceFunction(can,chk);c.RegisterScriptImports("CanPlayFromHand");
  }else{
  if(pick.op=="fixed16"&&(pick.subset==null||pick.subset.Length!=3||pick.subset.Distinct().Count()!=3||pick.subset.Any(k=>!officialRefs.ContainsKey(k))))throw new InvalidDataException("固定开发需要三张不同的官方牌");
  var candidateNames=pick.op=="fixed16"?pick.subset:preset?.names??pick.pool.Select(n=>plans[n].name).ToArray();
  if(pick.op!="fixed16"&&pick.subset!=null){
   if(preset==null || pick.subset.Length<3 || pick.subset.Distinct().Count()!=pick.subset.Length || pick.subset.Except(candidateNames).Any())
     throw new InvalidDataException("定向开发至少需要三个不同的池内候选");
   candidateNames=candidateNames.Intersect(pick.subset).ToArray();
  }
  var hasTag=c.Variable("AcceptTag","Bool",fn);
  int ordinal=0;
  foreach(var candidate in candidateNames.Distinct()){
   var skip="next"+(++ordinal);
   // UE stores an underscore-number suffix in FName.Number, not in the base string.
   EX_NameConst CandidateKey(){
    int sep=candidate.LastIndexOf('_');
    if(sep>0 && int.TryParse(candidate[(sep+1)..],out int suffix) && suffix.ToString()==candidate[(sep+1)..])
      return new EX_NameConst{Value=new FName(asset,candidate[..sep],suffix+1)};
    return c.Key(candidate);
   }
   p.Add(c.SetObject(card,c.FunctionLibraryCall("GetStaticCard",CandidateKey())));p.Unless(c.Valid(card),skip);
   p.Unless(c.Math("EqualEqual_NameName",c.ValueOn(card,"name"),CandidateKey()),skip);
   if(!string.IsNullOrEmpty(preset?.tag)){
    p.Add(c.NativeOn(card,"getHasGameplayTag",c.GameplayTag(preset.tag),hasTag));p.Unless(hasTag,skip);
   }
   p.Add(c.Set(index,c.Array("Array_Add",options,card)));p.Label(skip,new EX_Nothing());
  }
  }
  p.Add(c.Set(c.Out(c.Local(fn,"cards")),options),c.SetBool(c.Out(c.Local(fn,"markAsSeen")),Flag(false)),c.SetBool(c.Out(c.Local(fn,"keepOrder")),Flag(pick.op is not ("twice" or "discover15")&&(preset?.@fixed??!pick.random))));
  p.Finish();c.ReplaceFunction(fn,p);c.RegisterScriptImports("GetChooseSpawnCards");
 }
}
string DiscoverLabel15(Block b){
 string Nation15(string s)=>s switch{"Germany"=>"德国","Britain"=>"英国","Japan"=>"日本","Soviet"=>"苏联","USA"=>"美国","France"=>"法国","Italy"=>"意大利","Poland"=>"波兰","Finland"=>"芬兰","Anzac"=>"澳新",_=>""};
 var type15=b.filter switch{"unit"=>"单位","infantry"=>"步兵","bomber"=>"轰炸机","fighter"=>"战斗机","artillery"=>"火炮","tank"=>"坦克","air"=>"空军","gotcha"=>"反制","order"=>"指令","weather"=>"天气牌",_=>"牌"};
 return "开发"+Nation15(b.nation)+(b.right=="any"?"":"或"+Nation15(b.right))+new[]{"","普通","限定","特殊","精英"}[int.Parse(b.left)]+type15+(b.n==0&&b.threshold==99?"":$"（费用{b.n}至{b.threshold}）");
}
bool nativeMark=spec.rules.SelectMany(r=>r.actions.Concat(r.otherwise)).Count(b=>b.op=="grant")==1;

var grants=new List<(string field,Block[] actions)>();
string Emit(string callback){
 bool death=callback=="OnDestroyed",attack=callback=="OnAfterAttack";
 var fn=c.Function(callback);
 var ev=library.events[callback is "IsValidHandTarget" or "OnHandTargetSelected" or "CanPlayFromHand" or "ShouldHighlightInHand"?"OnPlayedFromHand":callback];
 var rules=spec.rules.Where(r=>Callback16(r.@event)==callback).ToArray();
 var texts=new List<string>();
 KismetExpression subject=null,other=null;
 var flow=new Flow();
 KismetExpression id=c.Member("cardID"),side=c.Member("side"),actor=c.Self();
 bool gifted=false;
 KismetExpression item=null,saved=null,result=null,staticPoolItem=null;
 EX_LocalVariable drawn=null;
 string zone=null;int level=0;
 if(callback=="OnOtherCardRetreat")flow.Add(c.SetBool(c.Out(c.Local(fn,"stopAction")),Flag(false)));
 if(callback=="OnDestructionEffectTriggered")flow.Add(c.Set(c.Out(c.Local(fn,"TriggerMultiple")),Int(0)));
 if(callback=="BlockCardFromBeingPlayedFromHand"){
  flow.Add(c.SetBool(c.Out(c.Local(fn,"blocked")),Flag(false)));
  foreach(var key3 in new[]{"reason","reasonParam1","reasonParam2"})flow.Add(c.Set(c.Out(c.Local(fn,key3)),Text("")));
  if(rules.Any(r=>r.actions.Concat(r.otherwise).Any(a=>a.op!="block3")))throw new InvalidDataException("打出检查仅能阻止打出");
 }
 if(callback=="OnOtherCardAttacks")flow.Add(c.SetBool(c.Out(c.Local(fn,"stopAttack")),Flag(false)),c.SetBool(c.Out(c.Local(fn,"AttackedAndStopped")),Flag(false)));
 if(callback=="OnBeforeOtherCardDeploymentTrigger")flow.Add(c.SetBool(c.Out(c.Local(fn,"cancelDeploymentEffect")),Flag(false)));
 if(callback is "OnCardDealDamage" or "OnCounterMeasureTriggered")flow.Add(c.SetBool(c.Out(c.Local(fn,"qqq")),Flag(false)));
 if(callback==powerFn&&modifier14==null||callback==capFn&&adjust3==null){
  c.Damage10(callback==powerFn?power:limit,flow,fn);flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }


 if(callback=="OnPlayedFromHand"&&pair!=null)c.CheckPair(flow,fn,pair,c.Local(fn,"targetCard"),c.Local(fn,"secondTargetCard"),"return");
 int i=0;
 KismetExpression Side(bool enemy){
  if(!enemy)return side;
  var opp=c.Variable("Opp"+(++i),"Byte",fn);
  flow.Add(c.NativeOn(actor,"GetOppositeSide",opp));return opp;
 }
 KismetExpression HQ(KismetExpression team){
  var h=c.Variable("Hq"+(++i),"Object",fn);
  flow.Add(c.CardFunctions("GetLocationCardBySide",h,c.Variable("Index"+i,"Int",fn),team));return h;
 }
 KismetExpression Metric(string key){
  if(key=="calc")return result??throw new InvalidDataException("计算结果只能在计算积木内部引用");
  var m=catalog.metrics[key];
  string name="Value"+(++i);
  var team=Side(m.enemy);
  var value=c.Variable(name,"Int",fn);
  if(m.kind=="memory")flow.Add(c.Set(value,Int(0)),c.CardFunctions("JSON_GetInt",actor,Text("Factory7_"+key[^1]),value,c.Variable(name+"Found","Bool",fn)));
  else if(m.kind=="hq")flow.Add(c.NativeOn(HQ(team),"getTotalDefense",value));
  else if(m.kind=="int")flow.Add(c.CardFunctions(m.fn,team,value));
  else if(m.kind=="global")flow.Add(c.CardFunctions(m.fn,value));
  else{
   var array=c.Variable(name+"Items",m.kind is "ids" or "globalIds"?"Array:Int":"Array:Object",fn);
   flow.Add(m.kind switch{
    "onboard14"=>c.CardFunctions(m.fn,Flag(true),array),
    "front"=>c.CardFunctions(m.fn,team,Flag(true),array),
    "units"=>c.CardFunctions(m.fn,team,Flag(true),Flag(true),array),
    "globalIds"=>c.CardFunctions(m.fn,array),
    _=>c.CardFunctions(m.fn,team,array)});
   return c.Array("Array_Length",array);
  }
  return value;
 }
  EX_LocalVariable onceTurn=null;
  int nesting15=0;
  string onceKey="";string checkExit13="return";
  string Side14(string t)=>t=="enemy"?"敌方":t=="ally"?"友方":"双方";
  string Zone14(string z)=>z=="support"?"支援阵线":z=="front"?"前线":z=="deck"?"牌库":z=="hand"?"手牌":z=="both"?"手牌及牌库":"战场";
  KismetExpression targeted15=null;
  KismetExpression Object14(string role)=> (role switch{
   "first" when pair!=null&&callback=="OnPlayedFromHand"=>c.Local(fn,"targetCard"),"second" when pair!=null&&callback=="OnPlayedFromHand"=>c.Local(fn,"secondTargetCard"),"item"=>item,"saved"=>saved,"event"=>subject,"other"=>other,"self"=>actor,"picked" when targeted15!=null=>targeted15,"picked" when callback=="OnPlayedFromHand"=>c.Local(fn,"targetCard"),_=>null
  })??throw new InvalidDataException("这里无法使用该对象，请检查事件、遍历或找回记录的范围");
  string Slot14(string slot)=>slot is "A" or "B" or "C" or "D" or "E" or "F" or "G" or "H" ?slot:throw new InvalidDataException("无效记忆槽");
  string Attr14(string key)=>key switch{"atk"=>"getTotalAttack","hp"=>"getTotalDefense","cost"=>"getTotalKreditCost","op"=>"getTotalOperationCost",_=>throw new InvalidDataException("请选择要比较的属性")};
  string AttrName14(string key)=>catalog.predicates13["p14_"+key].text;
  (string next,string done,KismetExpression index,KismetExpression length)? loop15=null;
  EX_LocalVariable Temp15(string type)=>c.Variable("List15_"+(++i),type,fn);
  EX_LocalVariable steps19=null;
  var locals19=new Dictionary<string,EX_LocalVariable>();
  EX_LocalVariable Local19(string slot){
   slot=Slot14(slot);
   if(!locals19.TryGetValue(slot,out var n))locals19.Add(slot,n=c.Variable("Local19_"+slot,"Int",fn));
   return n;
  }
  string SlotName15(string key,string slot)=>key switch{
   "num"=>"Factory14_Num"+Slot14(slot),"flag"=>"Factory14_Flag"+Slot14(slot),"id"=>"Factory14_ID"+Slot14(slot),
   "list"=>"Factory15_List"+Slot14(slot),_=>throw new InvalidDataException("无效记忆类型")};
  EX_LocalVariable ReadList15(string slot){
   var ids=Temp15("Array:Int");flow.Add(c.Array("Array_Clear",ids),c.CardFunctions("JSON_GetIntArray",actor,Text(SlotName15("list",slot)),ids,Temp15("Bool")));return ids;
  }
  (KismetExpression n,string description) Count15(string team,string area,Condition test,int depth){
   if(++nesting15>4||depth>6||area is not ("board" or "deck" or "hand" or "support" or "front")||team is not ("ally" or "enemy" or "any"))throw new InvalidDataException("范围错误或筛选嵌套过深");
   var prior=item;var oldExit=checkExit13;var count=Temp15("Int");flow.Add(c.Set(count,Int(0)));var phrase="";
   c.All10(flow,fn,"Group15"+(++i),area,team=="any"?null:Side(team=="enemy"),(obj,skip)=>{
    item=obj;checkExit13=skip;
    if(test!=null){var filter=Test(test,depth+1);flow.Unless(filter.code,skip);phrase="中"+filter.words;}
    flow.Add(c.Set(count,c.Math("Add_IntInt",count,Int(1))));
   });
   item=prior;checkExit13=oldExit;nesting15--;
   return (count,Side14(team)+Zone14(area)+phrase+"的牌数");
  }
  (KismetExpression code,string words) Test15(Condition t,Predicate13 p){
   var key=t.kind;
   if(key.StartsWith("p15_tag")){
    var obj=Object14(t.left);flow.Unless(c.Valid(obj),checkExit13);var yes=Temp15("Bool");
    flow.Add(c.NativeOn(obj,"HasCustomAbility",Text(p.tag),yes));return (yes,library.targets[t.left]+p.text);
   }
   if(key is "p15_none" or "p15_exists"){
    var group=Count15(t.left,t.right,t.a,1);
    return (c.Math(key=="p15_none"?"EqualEqual_IntInt":"Greater_IntInt",group.n,Int(0)),group.description+(key=="p15_none"?"为0":"大于0"));
   }
   if(key is "p15_front" or "p15_support"){
    var obj=Object14(t.left);flow.Unless(c.Valid(obj),checkExit13);
    var ok=Temp15("Bool");flow.Add(c.NativeOn(obj,"IsLocatedOnBoard",ok));
    KismetExpression location=c.ValueOn(obj,"location");
    var loc15=Temp15("Byte");
    if(key=="p15_support")flow.Add(c.CardFunctions("GetSupportLineLocationBySide",c.ValueOn(obj,"side"),loc15));
    var where=c.Math("EqualEqual_ByteByte",location,key=="p15_front"?c.Byte(7):loc15);
    return (c.Math("BooleanAND",ok,where),library.targets[t.left]+p.text);
   }
   if(key is "p15_first" or "p15_last"){
    var loop=loop15??throw new InvalidDataException("首项、末项判断应在列表遍历中使用");
    return (c.Math("EqualEqual_IntInt",loop.index,key=="p15_first"?Int(0):c.Math("Subtract_IntInt",loop.length,Int(1))),p.text);
   }
   var slot=Slot14(t.slot);
   if(key is "p15_any" or "p15_empty" or "p15_has"){
    var ids=ReadList15(slot);
    if(key=="p15_has"){
     var obj=Object14(t.left);flow.Unless(c.Valid(obj),checkExit13);
     return (c.Array("Array_Contains",ids,c.ValueOn(obj,"cardID")),"列表"+slot+"包含"+library.targets[t.left]);
    }
    return (c.Math(key=="p15_any"?"Greater_IntInt":"EqualEqual_IntInt",c.Array("Array_Length",ids),Int(0)),"列表"+slot+(key=="p15_any"?"不为空":"为空"));
   }
   var found=Temp15("Bool");var value=Temp15("Int");var boolean=key=="p15_marked";
   if(key is "p15_set" or "p15_marked"){
    var obj=Object14(t.left);flow.Unless(c.Valid(obj),checkExit13);
    flow.Add(c.CardFunctions(boolean?"JSON_GetBool":"JSON_GetInt",obj,Text(SlotName15(boolean?"flag":"num",slot)),boolean?Temp15("Bool"):value,found));
    return (found,library.targets[t.left]+p.text+slot);
   }
   if(key is "p15_isSaved" or "p15_recorded"){
    flow.Add(c.Set(value,Int(0)),c.CardFunctions("JSON_GetInt",actor,Text(SlotName15("id",slot)),value,found));
    if(key=="p15_isSaved"){
     var obj=Object14(t.left);flow.Unless(c.Valid(obj),checkExit13);
     return (c.Math("BooleanAND",found,c.Math("EqualEqual_IntInt",value,c.ValueOn(obj,"cardID"))),library.targets[t.left]+p.text+slot);
    }
    var resolved=Temp15("Object");var ok=Temp15("Bool");var end="Checked15"+(++i);
    flow.Add(c.SetBool(ok,Flag(false)));flow.Unless(found,end);flow.Unless(c.Math("Greater_IntInt",value,Int(0)),end);
    flow.Add(c.CardFunctions("GetCardFromID",value,resolved),c.SetBool(ok,c.Valid(resolved)));flow.Label(end,new EX_Nothing());return (ok,"记录对象"+slot+"仍有效");
   }
   throw new InvalidDataException("未知列表条件");
  }

  (KismetExpression value,string title) Number14(Num14 x,string done,int depth=0){
   if(x==null||depth>7)throw new InvalidDataException("算式缺少参数或超过八层");
   var key="Formula"+(++i);
   if(x.kind is "n16_A" or "n16_B"){
    var card16=Object14(x.kind=="n16_A"?"first":"second");var value16=c.Variable(key,"Int",fn);
    flow.Unless(c.Valid(card16),done);flow.Add(c.NativeOn(card16,Attr14(x.attr),value16));return (value16,"目标"+x.kind[^1]+AttrName14(x.attr));
   }
   if(x.kind=="ks3_armor"){
    var target=Object14(x.role);var armor3=Temp15("Int");
    flow.Unless(c.Valid(target),done);flow.Add(c.NativeOn(target,"getTotalHeavyArmor",armor3));
    return(armor3,library.targets[x.role]+"重甲");
   }
   if(x.kind=="ks3_spent"){
    var field3=callback switch{
     "OnOperationKreditsSpent" or "OnOtherCardOperationKreditsSpent"=>"kreditsSpent",
     "OnAfterAttack" or "OnAfterOtherCardAttacks"=>"attackCost",
     "OnMoveToFrontline" or "OnOtherCardMoveToFrontline"=>"moveCost",
     _=>throw new InvalidDataException("此时机没有行动花费")};
    return(c.Local(fn,field3),"本次行动花费");
   }
   if(x.kind=="n16_damage"&&callback is capFn or "OnOtherCardReceiveDamage" or "OnOtherCardDealDamage" or "OnReceiveDamage" or "OnCardDealDamage")return(c.Local(fn,"damage"),"本次伤害");
   if(x.kind=="n16_gained"&&callback is "OnAfterOtherCardGainDefense" or "OnAfterGainDefense")return(c.Local(fn,"defenseGained"),"本次获得的防御");
   if(x.kind=="n16_delta"&&callback=="OnAfterOtherCardChangeAttack")return(c.Local(fn,"changedAmount"),"本次攻击变化");
   if(x.kind.StartsWith("n16_"))throw new InvalidDataException("本事件不提供这个数值");
   if(x.kind=="n15_count")return Count15(x.role,x.attr,x.filter,depth);
   if(x.kind=="n15_size")return (c.Array("Array_Length",ReadList15(x.slot)),"列表"+x.slot+"长度");
   if(x.kind=="n15_index"){
    var loop=loop15??throw new InvalidDataException("序号只能放在列表遍历内");
    return (c.Math("Add_IntInt",loop.index,Int(1)),"当前序号");
   }
   if(x.kind=="n19_var")return (Local19(x.slot),"临时变量"+x.slot);
   if(x.kind is "n19_id" or "n19_flag"){
    var obj=Object14(x.role);flow.Unless(c.Valid(obj),done);
    if(x.kind=="n19_id")return(c.ValueOn(obj,"cardID"),library.targets[x.role]+"实例编号");
    var ok=Temp15("Bool");var on=Temp15("Bool");var n=Temp15("Int");
    flow.Add(c.Set(n,Int(0)),c.SetBool(on,Flag(false)),c.CardFunctions("JSON_GetBool",obj,Text(SlotName15("flag",x.slot)),on,ok));
    flow.Unless(ok,key+"Off");flow.Unless(on,key+"Off");flow.Add(c.Set(n,Int(1)));flow.Label(key+"Off",new EX_Nothing());
    return(n,library.targets[x.role]+"标记值"+x.slot);
   }
   if(x.kind=="literal14")return x.n is >=0 and <=999?(Int(x.n),x.n.ToString()):throw new InvalidDataException("数字范围为0至999");
   if(x.kind=="metric14")return (Metric(x.metric),catalog.metrics[x.metric].text);
   if(x.kind=="result14")return (Metric("calc"),"计算结果");
   if(x.kind=="eventDamage14"&&(callback=="OnCardDealDamage"||callback==powerFn))return (c.Local(fn,"damage"),"本次伤害值");
   var v=c.Variable(key,"Int",fn);
   if(x.kind is "stat14" or "mem14" or "baseCost14" or "n17_keywords"){
    var obj=Object14(x.role);flow.Unless(c.Valid(obj),done);var name=library.targets[x.role];
    if(x.kind=="n17_keywords"){
     var words17=c.KeywordList17(key+"Keywords",fn);
     flow.Add(c.NativeOn(obj,"GetCombatKeywords",words17,v));return (v,name+"对战词条数");
    }
    if(x.kind=="baseCost14"){flow.Add(c.NativeOn(obj,"getAndDecryptKredit",v));return (v,name+"卡面原始费用");}
    if(x.kind=="stat14"){
     flow.Add(c.NativeOn(obj,Attr14(x.attr),v));return (v,name+AttrName14(x.attr));
    }
    flow.Add(c.Set(v,Int(0)),c.CardFunctions("JSON_GetInt",obj,Text("Factory14_Num"+Slot14(x.slot)),v,c.Variable(key+"Found","Bool",fn)));
    return (v,name+"记录的数字"+x.slot);
   }
   var (method,symbol)=x.kind switch{
    "plus14"=>("Add_IntInt","+"),"minus14"=>("Subtract_IntInt","−"),"times14"=>("Multiply_IntInt","×"),
    "div14"=>("Divide_IntInt","整除"),"mod14"=>("Percent_IntInt","取余"),"low14"=>("Min","与其取小"),"high14"=>("Max","与其取大"),
    _=>throw new InvalidDataException("算式积木无效或缺少伤害时机")};
   var l=Number14(x.x,done,depth+1);var r=Number14(x.y,done,depth+1);
   if(x.kind is "div14" or "mod14"){
    if(x.y.kind=="literal14"&&x.y.n==0)throw new InvalidDataException("除数不能是零");
    flow.Add(c.Set(v,Int(0)));flow.Unless(c.Math("NotEqual_IntInt",r.value,Int(0)),key+"End");
   }
   flow.Add(c.Set(v,c.Math(method,l.value,r.value)));
   if(x.kind is "div14" or "mod14")flow.Label(key+"End",new EX_Nothing());
   return (v,"（"+l.title+symbol+r.title+"）");
  }
  (KismetExpression value,string title) Amount14(Num14 x,string done){
   var formula=Number14(x,done);var v=c.Variable("Bounded"+(++i),"Int",fn);
   flow.Add(c.Set(v,c.Math("Clamp",formula.value,Int(0),Int(999))));
   return (v,formula.title);
  }

  (KismetExpression code,string words) Predicate14(Condition t,Predicate13 def){
   var k=t.kind;string suffix="_"+(++i);
   var ok=c.Variable("Match14"+suffix,"Bool",fn);
   if(k=="p14_topNavy"){
    flow.Add(c.CardFunctions("IsTopDeckNavy",Side(t.left=="enemy"),ok));return (ok,Side14(t.left)+def.text);
   }
   if(k is "p14_fromAttack" or "p14_fromFight" or "p14_retaliation"){
    if(callback==capFn&&k!="p14_fromFight")return (c.Local(fn,def.fn),def.text);
    if(k=="p14_retaliation")throw new InvalidDataException("防守伤害条件仅可放在结算伤害增减");
    if(callback!=powerFn)throw new InvalidDataException("伤害来源条件请放在改写伤害的条件槽");
    return (c.Local(fn,def.fn),def.text);
   }
   if(k=="p14_math"){
    var lhs=Number14(t.x,checkExit13);var rhs=Number14(t.y,checkExit13);
    var cmp=t.op switch{"<"=>"Less",">"=>"Greater","="=>"EqualEqual","!="=>"NotEqual","<="=>"LessEqual",">="=>"GreaterEqual",_=>throw new InvalidDataException("请选择比较符")};
    return (c.Math(cmp+"_IntInt",lhs.value,rhs.value),lhs.title+t.op+rhs.title);
   }
   if(k is "p14_result" or "p14_damage"){
    KismetExpression source=k=="p14_result"?result:callback=="OnCardDealDamage"||callback==powerFn?c.Local(fn,"damage"):null;
    if(source==null||t.n is <0 or >999)throw new InvalidDataException("比较需要对应的计算或伤害事件，阈值 0 至 999");
    var cmp=t.op switch{"<"=>"Less",">"=>"Greater","="=>"EqualEqual","!="=>"NotEqual","<="=>"LessEqual",">="=>"GreaterEqual",_=>throw new InvalidDataException("请选择比较符")};
    return (c.Math(cmp+"_IntInt",source,Int(t.n)),def.text+t.op+t.n);
   }
   var x=Object14(t.left);var words=library.targets[t.left]+def.text;
   if(k=="p14_valid")return (c.Valid(x),words);
   flow.Unless(c.Valid(x),checkExit13);
   if(k is "p14_name" or "p14_sameName"){
    KismetExpression otherName;
    if(k=="p14_name"){
     if(!officialRefs.TryGetValue(t.right,out var reference))throw new InvalidDataException("卡名无效");
     otherName=c.OfficialKey(t.right);words=library.targets[t.left]+"是「"+reference.title+"」";
    }else{
     var y=Object14(t.right);flow.Unless(c.Valid(y),checkExit13);otherName=c.ValueOn(y,"name");words=library.targets[t.left]+"与"+library.targets[t.right]+"同名";
    }
    return (c.Math("EqualEqual_NameName",c.ValueOn(x,"name"),otherName),words);
   }
   if(k=="p14_faction"){
    int n=Array.IndexOf(new[]{"","Germany","Britain","Japan","Soviet","USA","France","Italy","Poland","Finland","Anzac"},t.right);
    if(t.right=="Neutral")n=12;
    if(n<1)throw new InvalidDataException("请选择国家");
    return (c.Math("EqualEqual_ByteByte",c.ValueOn(x,"faction"),c.Byte((byte)n)),words+new[]{"","德国","英国","日本","苏联","美国","法国","意大利","波兰","芬兰","澳新","","中立"}[n]);
   }
   if(k is "p14_same" or "p14_sameSide" or "p14_sameNation"){
    var y=Object14(t.right);flow.Unless(c.Valid(y),checkExit13);
    var key=k=="p14_same"?"cardID":k=="p14_sameSide"?"side":"faction";
    return (c.Math(key=="cardID"?"EqualEqual_IntInt":"EqualEqual_ByteByte",c.ValueOn(x,key),c.ValueOn(y,key)),library.targets[t.left]+"与"+library.targets[t.right]+def.text);
   }
   if(k is "p14_atk" or "p14_hp" or "p14_cost" or "p14_op" or "p14_memory"){
    if(t.n is <0 or >999)throw new InvalidDataException("阈值应为 0 至 999");
    var lhs=c.Variable("Left14"+suffix,"Int",fn);
    if(k=="p14_memory"){
     flow.Add(c.Set(lhs,Int(0)),c.CardFunctions("JSON_GetInt",x,Text("Factory14_Num"+Slot14(t.slot)),lhs,ok));words+=t.slot;
    }else flow.Add(c.NativeOn(x,def.fn,lhs));
    KismetExpression rhs=Int(t.n);var tail=t.n.ToString();
    if(!string.IsNullOrEmpty(t.right)&&t.right!="num"){
     var y=Object14(t.right);flow.Unless(c.Valid(y),checkExit13);
     var other14=c.Variable("Right14"+suffix,"Int",fn);flow.Add(c.NativeOn(y,Attr14(t.attr),other14));rhs=other14;tail=library.targets[t.right]+AttrName14(t.attr);
    }
    var cmp=t.op switch{"<"=>"Less",">"=>"Greater","="=>"EqualEqual","!="=>"NotEqual","<="=>"LessEqual",">="=>"GreaterEqual",_=>throw new InvalidDataException("请选择比较符")};
    return (c.Math(cmp+"_IntInt",lhs,rhs),words+t.op+tail);
   }
   if(k=="p14_mark"){
    flow.Add(c.SetBool(ok,Flag(false)),c.CardFunctions("JSON_GetBool",x,Text("Factory14_Flag"+Slot14(t.slot)),ok,c.Variable("Present14"+suffix,"Bool",fn)));words+=t.slot;
   }else if(k.StartsWith("tag14_"))flow.Add(c.NativeOn(x,def.fn,c.GameplayTag(def.tag),ok));
   else if(k.StartsWith("from14_"))flow.Add(c.NativeOn(x,def.fn,Text(def.tag),id,ok));
   else if(k=="p14_buff")flow.Add(c.NativeOn(x,def.fn,id,ok));
   else if(k=="p14_reserve")flow.Add(c.CardFunctions(def.fn,c.ValueOn(x,"name"),ok));
   else if(k is "p14_allyUnit" or "p14_enemyUnit")flow.Add(c.NativeOn(x,def.fn,Side(k=="p14_enemyUnit"),ok));
   else throw new InvalidDataException("未知条件");
   return (ok,words);
  }

  (KismetExpression code,string words) Test(Condition cond,int level=0){
   if(level>12||cond==null)throw new InvalidDataException("条件缺失或嵌套过深");
   if(cond.kind is "p17_startDraw" or "p17_extraDraw"){
    if(callback!="OnOtherCardDrawnFromDeck")throw new InvalidDataException("请在抽牌时判断抽牌来源");
    var start17=c.Local(fn,"StartOfTurnDraw");
    return (cond.kind=="p17_startDraw"?start17:c.Math("Not_PreBool",start17),catalog.predicates13[cond.kind].text);
   }
   if(cond.kind?.StartsWith("p16_")==true){
    string text16=catalog.predicates13[cond.kind].text;
    if(cond.kind is "p16_full" or "p16_room"){
     var location=Temp15("Byte");var full=Temp15("Bool");
     flow.Add(c.CardFunctions("GetSupportLineLocationBySide",Side(cond.left=="enemy"),location),c.CardFunctions("IsLocationFull",location,full));
     return (cond.kind=="p16_room"?c.Math("Not_PreBool",full):full,Side14(cond.left)+text16);
    }
    if(cond.kind is "p16_combat" or "p16_counter" or "p16_redirect" or "p16_attack" or "p16_fallen" or "p16_fight" or "p16_together"){
     if(callback!=catalog.predicates13[cond.kind].fn&&!(cond.kind=="p16_redirect"&&callback=="OnCardDealDamage"))throw new InvalidDataException("请在对应事件下读取"+text16);
     var prop16=cond.kind switch{"p16_combat"=>"isCombatDamage","p16_counter"=>"CounterDamage","p16_redirect"=>"isRedirected","p16_attack"=>"fromAttack","p16_fallen"=>"destroyedInCombat","p16_fight"=>"destroyedInFight",_=>"selfIsAlsoGettingDestroyed"};
     return (c.Local(fn,prop16),text16);
    }
    var obj=Object14(cond.left);flow.Unless(c.Valid(obj),checkExit13);
    if(cond.kind is "p16_left" or "p16_right" or "p16_edge"){
     var leftEdge=Temp15("Bool");var rightEdge=Temp15("Bool");
     if(cond.kind!="p16_right")flow.Add(c.CardFunctions("WasLeftMostCardWhenPlayedFromHand",obj,leftEdge));
     if(cond.kind!="p16_left")flow.Add(c.CardFunctions("WasRightMostCardWhenPlayedFromHand",obj,rightEdge));
     return (cond.kind=="p16_edge"?c.Math("BooleanOR",leftEdge,rightEdge):cond.kind=="p16_left"?leftEdge:rightEdge,library.targets[cond.left]+text16);
    }
    if(cond.kind is "p16_isA" or "p16_isB" or "p16_neither"){
     var aid=Object14("first");var bid=Object14("second");
     KismetExpression Same16(KismetExpression other16)=>c.Math("EqualEqual_IntInt",c.ValueOn(obj,"cardID"),c.ValueOn(other16,"cardID"));
     return (cond.kind=="p16_neither"?c.Math("Not_PreBool",c.Math("BooleanOR",Same16(aid),Same16(bid))):Same16(cond.kind=="p16_isA"?aid:bid),library.targets[cond.left]+text16);
    }
    throw new InvalidDataException("未知目标条件");
   }
   if(cond.kind is "pay" or "once"){
    if(level!=0||counter)throw new InvalidDataException("支付与首次仅可直接放入非反制的如果条件");
    if(cond.kind=="pay"){
     if(cond.n is <1 or >99)throw new InvalidDataException("支付数量应为 1 至 99");
     return (c.Math("GreaterEqual_IntInt",Metric("credit"),Int(cond.n)),"能支付 "+cond.n+" 指挥点，扣除后");
    }
    if(!unit)throw new InvalidDataException("每回合首次仅可用于单位");
    onceTurn=c.Variable("OnceTurn"+(++i),"Int",fn);
    var last=c.Variable("Previous"+i,"Int",fn);
    var found=c.Variable("Existing"+i,"Bool",fn);
    flow.Add(c.CardFunctions("GetTurnNumber",onceTurn),c.CardFunctions("JSON_GetInt",c.Self(),Text(onceKey),last,found));
    return (c.Math("BooleanOR",c.Math("Not_PreBool",found),c.Math("NotEqual_IntInt",onceTurn,last)),"本回合首次触发本规则");
   }
   if(cond.kind is "and" or "or" or "not"){
    var l=Test(cond.a,level+1);
    if(cond.kind=="not")return (c.Math("Not_PreBool",l.code),"非（"+l.words+"）");
    var r=Test(cond.b,level+1);
    return (c.Math(cond.kind=="and"?"BooleanAND":"BooleanOR",l.code,r.code),"（"+l.words+(cond.kind=="and"?"且":"或")+r.words+"）");
   }
   if(cond.kind is "leftEdge" or "rightEdge"){
    if(callback!="OnPlayedFromHand")throw new InvalidDataException("手牌位置仅用于打出时");
    var edge=c.Variable("Edge"+(++i),"Bool",fn);
    flow.Add(c.CardFunctions(cond.kind=="leftEdge"?"WasLeftMostCardWhenPlayedFromHand":"WasRightMostCardWhenPlayedFromHand",c.Self(),edge));
    return (edge,cond.kind=="leftEdge"?"打出时在手牌最左":"打出时在手牌最右");
   }
   if(cond.kind!=null&&catalog.predicates13.TryGetValue(cond.kind,out var test13)){
    if(cond.kind is "ks3_death" or "ks3_combat"){
     if(callback!=test13.fn)throw new InvalidDataException("事件条件不匹配");
     return(c.Local(fn,cond.kind=="ks3_death"?"SelfAlsoDestroyed":"isCombatDamage"),test13.text);
    }
    if(cond.kind.StartsWith("p15_"))return Test15(cond,test13);
    if(cond.kind.Contains("14_"))return Predicate14(cond,test13);
    KismetExpression obj=Object14(cond.left);
    // Match card_event_mountain_offense: static templates store the intrinsic flag.
    // Use object identity so nested scans and live units keep their dynamic getter.
    if(cond.kind=="is13_alpine" && staticPoolItem!=null && ReferenceEquals(obj,staticPoolItem))
     return (c.ValueOn(obj,"hasAlpine"), library.targets[cond.left]+test13.text);
    if(obj==null)throw new InvalidDataException("条件缺少对应的目标");
    flow.Unless(c.Valid(obj),checkExit13);
    if(cond.kind=="ks3_targets"){
     var match3=Temp15("Bool");flow.Add(c.SetBool(match3,Flag(false)));
     foreach(var field3 in new[]{"currentTarget","secondTarget"}){
      var skip3="SkipTarget"+(++i);var pick3=Temp15("Object");
      flow.Add(c.SetObject(pick3,c.ValueOn(obj,field3)));flow.Unless(c.Valid(pick3),skip3);
      flow.Add(c.SetBool(match3,c.Math("BooleanOR",match3,c.Math("EqualEqual_IntInt",c.ValueOn(pick3,"cardID"),id))));
      flow.Label(skip3,new EX_Nothing());
     }
     return(match3,library.targets[cond.left]+test13.text);
    }
    if(cond.kind is "ks3_seen" or "ks3_mobilized" or "ks3_suppressed" or "ks3_salvaged")
     return (c.ValueOn(obj,test13.fn),library.targets[cond.left]+test13.text);
    if(cond.kind=="ks3_elite")
     return (c.Math("EqualEqual_ByteByte",c.ValueOn(obj,"rarity"),c.Byte(4)),library.targets[cond.left]+test13.text);
    if(cond.kind is "p18_self" or "p18_other")
     return (c.Math(cond.kind=="p18_self"?"EqualEqual_IntInt":"NotEqual_IntInt",c.ValueOn(obj,"cardID"),c.Member("cardID")),library.targets[cond.left]+test13.text);
    if(cond.kind is "p18_left" or "p18_right" or "p18_edge" or "p18_only" or "p18_middle"){
     var hand18=Temp15("Bool");
     flow.Add(c.NativeOn(obj,"IsLocatedInHand",hand18));
     KismetExpression Edge18(string which){
      var end18="Edge18Done"+(++i);
      var found18=Temp15("Bool");var match18=Temp15("Bool");var card18=c.Variable("Edge18Card"+(++i),"Object",fn);
      flow.Add(c.SetBool(match18,Flag(false)));
      flow.Unless(hand18,end18);
      flow.Add(c.CardFunctions("Get"+which+"MostCardInHand",obj,found18,card18));
      flow.Unless(found18,end18);flow.Unless(c.Valid(card18),end18);
      flow.Add(c.SetBool(match18,c.Math("EqualEqual_IntInt",c.ValueOn(card18,"cardID"),c.ValueOn(obj,"cardID"))));
      flow.Label(end18,new EX_Nothing());return match18;
     }
     var result18=cond.kind=="p18_right"?Edge18("Right"):Edge18("Left");
     if(cond.kind is "p18_only" or "p18_edge" or "p18_middle"){
      result18=c.Math(cond.kind=="p18_only"?"BooleanAND":"BooleanOR",result18,Edge18("Right"));
      if(cond.kind=="p18_middle")result18=c.Math("BooleanAND",hand18,c.Math("Not_PreBool",result18));
     }
     return(result18,library.targets[cond.left]+test13.text);
    }
    if(cond.kind is "p17_even" or "p17_odd"){
     var cost17=c.Variable("Parity17"+(++i),"Int",fn);flow.Add(c.NativeOn(obj,"getAndDecryptKredit",cost17));
     return (c.Math("EqualEqual_IntInt",c.Math("Percent_IntInt",cost17,Int(2)),Int(cond.kind=="p17_even"?0:1)),library.targets[cond.left]+test13.text);
    }
    if(cond.kind is "p17_outside" or "p17_original"){
     var generated17=c.Math("Greater_IntInt",c.ValueOn(obj,"cardID"),Int(1000));
     return (cond.kind=="p17_outside"?generated17:c.Math("Not_PreBool",generated17),library.targets[cond.left]+test13.text);
    }
    var outcome=c.Variable("Cond13_"+(++i),"Bool",fn);
    flow.Add(test13.fn=="HasCustomAbility"?c.NativeOn(obj,test13.fn,Text(test13.tag),outcome):test13.fn=="IsVeteran"?c.NativeOn(obj,test13.fn,Flag(false),outcome):c.NativeOn(obj,test13.fn,outcome));
    return (outcome,library.targets[cond.left]+test13.text);
   }
   if(cond.kind is "onBoard" or "inHand" or "inDeck" or "isUnit" or "friendly"){
    KismetExpression obj=Object14(cond.left);
    if(obj==null)throw new InvalidDataException("此事件没有指定的判断对象");
    var who=library.targets[cond.left];
    flow.Unless(c.Valid(obj),checkExit13);
    if(cond.kind=="friendly")return (c.Math("EqualEqual_ByteByte",c.ValueOn(obj,"side"),side),who+"属于我方");
    var check12=c.Variable("Filter"+(++i),"Bool",fn);
    var (call12,text12)=cond.kind switch{"onBoard"=>("IsLocatedOnBoard","在场上"),"inHand"=>("IsLocatedInHand","在手中"),"inDeck"=>("IsLocatedInDeck","在牌库"),_=>("IsUnit","是单位")};
    flow.Add(c.NativeOn(obj,call12,check12));
    return (check12,who+text12);
   }
   if(cond.kind is "front" or "turn" or "fallen"){
    var sideName=cond.left=="enemy"?"敌方":"我方";
    if(cond.kind=="turn"){
     var current=c.Variable("Turn"+(++i),"Byte",fn);
     flow.Add(c.CardFunctions("GetPlayingSide",current));
     return (c.Math("EqualEqual_ByteByte",current,Side(cond.left=="enemy")),"当前为"+sideName+"回合");
    }
    var flag=c.Variable("Check"+(++i),"Bool",fn);
    if(cond.kind=="fallen"){
     flow.Add(c.CardFunctions("GetUnitDestroyedThisTurn",flag));return (flag,"本回合有单位被消灭");
    }
    flow.Add(c.CardFunctions("DoesSideControlTheFrontline",Side(cond.left=="enemy"),flag));
    return (flag,sideName+"控制前线");
   }
  var op=cond.op switch{"<"=>"Less",">"=>"Greater","="=>"EqualEqual","!="=>"NotEqual","<="=>"LessEqual",">="=>"GreaterEqual",_=>throw new InvalidDataException("比较符")};
  if(cond.n is <0 or >999)throw new InvalidDataException("阈值范围0到999");
  var lhs=Metric(cond.left);
  var rhs=cond.right==""?Int(cond.n):Metric(cond.right);
  return (c.Math(op+"_IntInt",lhs,rhs),catalog.metrics[cond.left].text+cond.op+(cond.right==""?cond.n.ToString():catalog.metrics[cond.right].text));
  }
 if(aura!=null&&auraEvents17.Contains(callback))c.EmitAura(aura,callback,flow,fn,ev,x=>{
  var oldItem=item;var oldExit=checkExit13;item=x;checkExit13="AuraRemove";
  var gate17=Test(aura.test,1);flow.Unless(gate17.code,"AuraRemove");auraWords17="当"+gate17.words+"时，";
  item=oldItem;checkExit13=oldExit;
 });
 if(price!=null&&priceEvents.Contains(callback))c.Price10(price,flow,fn,callback,x=>{
  if(price.test==null)return;
  ValidateAura17(price.test);
  var old=item;var exit=checkExit13;
  item=x;checkExit13="DropPrice";var check=Test(price.test,1);
  flow.Unless(check.code,"DropPrice");item=old;checkExit13=exit;
 });
 if(callback=="IsValidHandTarget"){
  item=c.Local(fn,"targetedCard");
  var ok=c.Out(c.Local(fn,"isIt"));var reason=c.Out(c.Local(fn,"reason"));
  flow.Add(c.SetBool(ok,Flag(false)),c.Set(reason,Text("Invalid hand target")));
  flow.Unless(c.Valid(item),"return");
  flow.Unless(Test(pick.test,1).code,"return");
  flow.Add(c.SetBool(ok,Flag(true)),c.Set(reason,Text("")));
  flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }
 if(callback=="CanPlayFromHand"){
  var candidate=Temp15("Object");var ok=Temp15("Bool");targeted15=candidate;
  var can=c.Out(c.Local(fn,"canIt"));var reason=c.Out(c.Local(fn,"reason"));
  flow.Add(c.SetBool(can,Flag(false)),c.Set(reason,Text("any_target")),c.Set(c.Out(c.Local(fn,"reasonParam1")),Text("")),c.Set(c.Out(c.Local(fn,"reasonParam2")),Text("")),
   c.CardFunctions("GetTargetedCard",actor,ok,candidate),c.Set(c.Out(c.Local(fn,"targetedCard")),candidate));
  flow.Unless(ok,"return");flow.Unless(c.Valid(candidate),"return");
  var isHq=Temp15("Bool");flow.Add(c.NativeOn(candidate,"IsLocation",isHq),c.NativeOn(candidate,"IsLocatedOnBoard",ok));
  var unitOnBoard=c.Math("BooleanAND",ok,c.UnitType(candidate));
  flow.Unless(gate15.right switch{"unit"=>unitOnBoard,"hq"=>isHq,"either"=>c.Math("BooleanOR",isHq,unitOnBoard),_=>throw new InvalidDataException("请选择目标类型")},"return");
  if(gate15.left!="any")flow.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(candidate,"side"),Side(gate15.left=="enemy")),"return");
  if(gate15.test!=null){var gate=Test(gate15.test,1);flow.Unless(gate.code,"return");}
  flow.Add(c.SetBool(can,Flag(true)),c.Set(reason,Text("")));
  flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }
 if(callback=="ShouldHighlightInHand"){
  var output=c.Out(c.Local(fn,"shouldHighlight"));flow.Add(c.SetBool(output,Flag(false)));
  var gate=Test(light15.test,1);flow.Add(c.SetBool(output,gate.code));flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }
 if(callback=="OnOtherCardDealDamageAddDamageAfterCalc"){
  subject=c.Local(fn,"cardDealingDamage");other=c.Local(fn,"toCard");
  var addPost=c.Out(c.Local(fn,"damageToAdd"));
  flow.Add(c.Set(addPost,Int(0)),c.SetBool(c.Out(c.Local(fn,"stopAdding")),Flag(false)));
  flow.Unless(c.Local(fn,"isRedirected"),"return");
  var onPost=Temp15("Bool");flow.Add(c.Native("IsLocatedOnBoard",onPost));flow.Unless(onPost,"return");
  checkExit13="return";
  if(afterAdjust3.test!=null)flow.Unless(Test(afterAdjust3.test,1).code,"return");
  var post=Number14(afterAdjust3.num14,"return");flow.Add(c.Set(addPost,post.value));
  flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }
 if(callback==capFn&&adjust3!=null){
  subject=c.Local(fn,"cardDealingDamage");other=c.Local(fn,"toCard");
  var add3=c.Out(c.Local(fn,"damageToAdd"));var late3=c.Out(c.Local(fn,"reRunAtEnd"));
  flow.Add(c.Set(add3,Int(0)),c.SetBool(late3,Flag(false)));
  var board3=Temp15("Bool");flow.Add(c.Native("IsLocatedOnBoard",board3));flow.Unless(board3,"return");
  flow.Unless(c.Math("Not_PreBool",c.Member("isSuppressed")),"return");
  checkExit13="return";
  if(adjust3.test!=null)flow.Unless(Test(adjust3.test,1).code,"return");
  var value3=Number14(adjust3.num14,"return");
  flow.Add(c.Set(add3,value3.value),c.SetBool(late3,Flag(adjust3.right=="late")));
  flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }
 if(callback==powerFn&&modifier14!=null){
  subject=c.Local(fn,"toCard");var outgoing=c.Out(c.Local(fn,"newDamage"));
  flow.Add(c.Set(outgoing,c.Local(fn,"damage")));
  if(modifier14.test!=null){
   var gate=Test(modifier14.test,1);flow.Unless(gate.code,"return");modifierText14="若"+gate.words+"，";
  }
  var m=Amount14(modifier14.num14,"return");flow.Add(c.Set(outgoing,m.value));
  modifierText14+="自身造成的伤害改为"+m.title+"。";
  flow.Finish();c.ReplaceFunction(fn,flow);return "";
 }
 void TriggerCounter(bool cancelOrder){
  if(!counter||gifted)return;
  var can=c.Variable("CanCounter"+(++i),"Bool",fn);
  var used=c.Variable("UsedCounter"+(++i),"Bool",fn);
  KismetExpression trigger17=callback is "OnOtherCardDrawnFromDeck" or "OnOtherCardReceiveDamage"?null:subject;
  if(callback=="OnFrontlineOwnershipChange"){
   var mover17=c.Variable("Instigator17"+(++i),"Object",fn);
   flow.Add(c.CardFunctions("GetCardFromID",c.Local(fn,"instigator"),mover17));trigger17=mover17;
  }
  if(trigger17!=null)flow.Unless(c.Valid(trigger17),"return");
  if(callback is "OnOtherCardDestroyed" or "OnOtherCardReceiveDamage")flow.Unless(c.Valid(other),"return");
  flow.Add(c.Native("ShouldGotchaTrigger",trigger17??new EX_NoObject(),can));
  flow.Unless(can,"return");
  flow.Add(c.CardFunctions("GotchaTriggered",c.Self(),callback is "OnOtherCardDestroyed" or "OnOtherCardReceiveDamage"?c.ValueOn(other,"cardID"):trigger17==null?id:c.ValueOn(trigger17,"cardID"),Flag(cancelOrder),Flag(false),used));
 }
 bool OnlyCombat3(Condition t)=>t?.kind=="ks3_combat"||t?.kind=="and"&&(OnlyCombat3(t.a)||OnlyCombat3(t.b));
 string Sequence(Block[] seq,bool nested=false){
  if(!nested)TriggerCounter(seq.Any(x=>x.op=="cancel3"));
  if(seq.Length>12)throw new InvalidDataException("每段最多12块");
  var phrases=new List<string>();
  EX_LocalVariable spawned=null;
  int position23=0;
  bool NeedResult23()=>seq.Skip(position23).TakeWhile(x=>x.op is not ("spawn" or "spawnFront" or "muster16" or "spawn16" or "copyHand15" or "copyBoard15" or "deploy17")&&!(x.op=="ref"&&x.zone!="deck")).Any(x=>x.target=="spawned"||x.op=="fightSpawn");
  void ResolveResult23(EX_LocalVariable cardId){
   var done="Spawned23"+(++i);spawned=c.Variable(done+"Obj","Object",fn);
   flow.Add(c.SetObject(spawned,new EX_NoObject()));flow.Unless(c.Math("Greater_IntInt",cardId,Int(0)),done);
   flow.Add(c.CardFunctions("GetCardFromID",cardId,spawned));flow.Label(done,new EX_Nothing());
  }
  foreach(var a in seq){
   position23++;
   var o=catalog.ops[a.op];
   if(gate15!=null&&gate15.right!="unit"&&a.target=="picked"&&a.op is not ("hitUnit" or "defense" or "minusHp" or "setHp" or "full" or "save14" or "bind" or "adj15" or "adj14" or "pin" or "area15_hit" or "splash16"))throw new InvalidDataException("允许总部时请选择伤害、防御、修复或记录动作");
   if(callback=="OnCardDealDamage"&&o.fn is ("DamageCard" or "DamageMultipleCards")&&!(a.op=="damageSelf"&&!nested&&rules.Any(r=>ReferenceEquals(r.actions,seq)&&OnlyCombat3(r.test))))throw new InvalidDataException("自身造成伤害时不能反复造成伤害");
   if((callback=="OnDeckShuffled"&&a.op=="shuffleDeck")||
      (callback=="OnAfterDeckChanged"&&(a.op is "draw" or "enemyDraw" or "shuffle" or "mill" or "millQuiet" or "topDeck" or "stealDeck" or "returnDeck" or "take"||a.op=="ref"&&a.zone=="deck"))||
      (callback=="OnAfterChangeAttack"&&a.target=="self"&&a.op is "attack" or "minusAtk" or "setAtk" or "temp" or "swapAtkHp" or "swapAtkOp")||
      (callback=="OnAfterGainDefense"&&a.target=="self"&&a.op=="defense")||
      (callback=="OnAfterDefenseIsSet"&&a.target=="self"&&a.op=="setHp")||
      (callback=="OnReceiveDamage"&&a.target=="self"&&a.op=="hitUnit"))throw new InvalidDataException("动作会重新触发相同事件，请更换时机或目标");
   if(callback=="OnAfterChangeAttack"&&a.target=="self"&&o.fn=="ChangeAttack")throw new InvalidDataException("自身攻击变化后不能再次调整自身攻击");
   if(callback=="OnOtherCardDiscarded"&&a.op is "forceDiscard" or "discard13")throw new InvalidDataException("不能在弃牌时重复弃牌");
   if((callback=="OnOtherCardSpawnedInHand"&&(a.op=="hand"||a.op=="ref"&&a.zone=="hand"))||(callback=="OnOtherCardDrawnFromDeck"&&a.op=="take"))throw new InvalidDataException("该动作会再次触发手牌事件");
   if(level>0&&(a.op is "dual" or "grant" or "bestow" or "later"||a.op=="duel"&&a.left==null))throw new InvalidDataException("请把授予、双指向和延迟放在外层");
   if(a.op=="scan"&&a.zone is not ("board" or "front" or "support")&&a.children.Any(x=>x.target=="item"&&x.op is "kill" or "hitUnit" or "pin" or "front"))throw new InvalidDataException("该动作需要场上的单位");
   if(!gifted&&!unit&&o.unit&&!(order&&a.target=="self"&&a.op is ("topDeck" or "discard13" or "showCard" or "minusCost" or "setCost" or "cost" or "lower15_Cost" or "lend15_Cost" or "revoke15_Cost" or "countdown" or "decrement"))&&(a.op=="grant"||string.IsNullOrEmpty(a.target)||a.target=="self"))throw new InvalidDataException("非单位不能操作自身单位属性");
   if(death&&o.unit&&(a.op=="grant"||string.IsNullOrEmpty(a.target)||a.target=="self"))throw new InvalidDataException("亡计不能强化已离场的自身");
   if(o.text.Contains('@')?a.n<1||a.n>=plans.Length:a.n<0||a.n>(a.op.StartsWith("lock15_")?9999:a.op=="chance13"?100:99))throw new InvalidDataException("参数超出范围");

   if(callback=="OnAfterOtherCardGainDefense"&&a.op=="heal"&&rules.Any(r=>r.@event=="hqGain16"))throw new InvalidDataException("总部增加防御后不能立即重复增加总部防御");
   if(callback=="OnAfterOtherCardDefenseIsSet"&&a.op=="setHQ16")throw new InvalidDataException("防止重复设置总部防御");
   if(a.op is "lethal16" or "hitHQ16"){
    if(a.n is <1 or >99||string.IsNullOrEmpty(a.target))throw new InvalidDataException("请选择目标和伤害量");
    var done16="DamageEnd16"+(++i);var obj16=Object14(a.target);flow.Unless(c.Valid(obj16),done16);
    if(a.op=="hitHQ16"){
     if(a.left is not ("ally" or "enemy"))throw new InvalidDataException("请选择总部");
     var h16=HQ(Side(a.left=="enemy"));flow.Unless(c.Valid(h16),done16);
     var ids16=V("Array:Int");flow.Add(c.Array("Array_Clear",ids16),c.Set(V("Int"),c.Array("Array_Add",ids16,c.ValueOn(obj16,"cardID"))),c.Set(V("Int"),c.Array("Array_Add",ids16,c.ValueOn(h16,"cardID"))),c.CardFunctions("DamageMultipleCards",ids16,Int(a.n),id,V("Array:Int")));
     phrases.Add("对"+library.targets[a.target]+"及"+Side14(a.left)+"总部同时造成 "+a.n+" 点伤害");
    }else{
     if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("请接入消灭后的动作");
     var slain16=V("Bool");flow.Add(c.SetBool(slain16,Flag(false)),c.CardFunctions("DamageCard",obj16,Int(a.n),id,Flag(false),Flag(false),Flag(false),slain16));flow.Unless(slain16,done16);
     var oldExit=checkExit13;checkExit13=done16;var desc16=Sequence(a.children,true);checkExit13=oldExit;level--;
     phrases.Add("对"+library.targets[a.target]+"造成 "+a.n+" 点伤害，若因此消灭【"+desc16+"】");
    }
    flow.Label(done16,new EX_Nothing());continue;
   }
   if(a.op is "split16" or "fall16"){
    if(a.n is <1 or >99||a.left is not ("ally" or "enemy")||a.right is not ("unit" or "either"))throw new InvalidDataException("请检查随机分配数量和目标");
    if(callback is "OnOtherCardReceiveDamage" or "OnOtherCardDealDamage" or "OnReceiveDamage")throw new InvalidDataException("伤害事件中不能反复触发随机伤害");
    var round16=V("Int");var options16=V("Array:Object");var victim16=V("Object");
    var label16="Salvo16"+(++i);var end16=label16+"End";var team16=Side(a.left=="enemy");
    flow.Add(c.Set(round16,Int(0)));flow.Label(label16,new EX_Nothing());
    flow.Unless(c.Math("Less_IntInt",round16,Int(a.n)),end16);
    flow.Add(c.Array("Array_Clear",options16),c.CardFunctions("GetCardsOnBoardBySide",team16,Flag(a.right=="unit"),Flag(false),options16));
    flow.Unless(c.Math("Greater_IntInt",c.Array("Array_Length",options16),Int(0)),end16);
    flow.Add(c.CardFunctions("GetRandomCard",options16,Flag(false),victim16));flow.Unless(c.Valid(victim16),end16);
    flow.Add(c.CardFunctions("DamageCard",victim16,a.op=="fall16"?c.Math("Subtract_IntInt",Int(a.n),round16):Int(1),id,a.op=="split16"?c.Math("Greater_IntInt",round16,Int(0)):Flag(false),Flag(false),Flag(false),V("Bool")),c.Set(round16,c.Math("Add_IntInt",round16,Int(1))));
    flow.Jump(label16);flow.Label(end16,new EX_Nothing());
    phrases.Add("对"+Side14(a.left)+(a.right=="unit"?"单位":"单位和总部")+(a.op=="split16"?"逐点随机分配 "+a.n+" 点伤害":"随机连击，伤害从 "+a.n+" 递减到 1"));continue;
   }
   if(a.op=="spend16"){
    if(++level>5||counter||a.n is <1 or >99||a.children==null||a.children.Length==0&&a.alternate is not {Length:>0})throw new InvalidDataException("自动支付请填 1 至 99，并至少接一个分支");
    var code="Spend16"+(++i);var limit=code+"End";var oldExit=checkExit13;
    var cash=V("Int");flow.Add(c.CardFunctions("GetKreditsBySide",side,cash));
    flow.Unless(c.Math("GreaterEqual_IntInt",cash,Int(a.n)),code+"Else");
    flow.Add(c.CardFunctions("GiveKreditsBySide",side,Int(-a.n),id,V("Bool")));
    checkExit13=limit;
    var paid=Sequence(a.children,true);
    flow.Jump(limit);flow.Label(code+"Else",new EX_Nothing());
    var unpaid=a.alternate is {Length:>0}?"，否则【"+Sequence(a.alternate,true)+"】":"";
    flow.Label(limit,new EX_Nothing());level--;checkExit13=oldExit;
    phrases.Add("若可能，花费 "+a.n+" 指挥点"+(paid.Length>0?"【"+paid+"】":"")+unpaid);continue;
   }
   if(a.op.StartsWith("swap16_")||a.op=="pair16"){
    if(pair==null||callback!="OnPlayedFromHand")throw new InvalidDataException("交换或处理两个目标需要先连接双指向");
    var first=c.Local(fn,"targetCard");var second=c.Local(fn,"secondTargetCard");
    var stop="PairEnd16"+(++i);
    flow.Unless(c.Valid(first),stop);flow.Unless(c.Valid(second),stop);
    if(a.op=="pair16"){
     if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("请连接对两个目标执行的动作，最多嵌套五层");
     var prior=item;var exit=checkExit13;var pairAt=V("Int");var items=V("Array:Object");var selected=V("Object");
     var key="PairRun"+(++i);
     flow.Add(c.Set(pairAt,Int(0)),c.Array("Array_Clear",items),c.Set(V("Int"),c.Array("Array_Add",items,first)),c.Set(V("Int"),c.Array("Array_Add",items,second)));
     flow.Label(key,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",pairAt,Int(2)),stop);
     flow.Add(c.Array("Array_Get",items,pairAt,selected));flow.Unless(c.Valid(selected),key+"Next");
     item=selected;checkExit13=key+"Next";var words=Sequence(a.children,true);item=prior;checkExit13=exit;
     flow.Label(key+"Next",new EX_Nothing());flow.Add(c.Set(pairAt,c.Math("Add_IntInt",pairAt,Int(1))));flow.Jump(key);
     level--;phrases.Add("对 A、B 依次执行【"+words+"】");
    }else if(a.op=="swap16_location"){
     if(pair.relation!="same"&&(pair.left=="any"||pair.left!=pair.right))throw new InvalidDataException("交换位置请限定同阵营");
     var moved=V("Bool");var oldLoc=V("Byte");var oldPos=V("Int");
     flow.Add(c.CardFunctions(o.fn,c.ValueOn(first,"cardID"),id,c.ValueOn(second,"location"),c.ValueOn(second,"locationNumber"),moved,oldLoc,oldPos));
     flow.Unless(moved,stop);
     flow.Add(c.CardFunctions(o.fn,c.ValueOn(second,"cardID"),id,oldLoc,oldPos,V("Bool"),V("Byte"),V("Int")));
     phrases.Add(o.text);
    }else{
     var stats=a.op=="swap16_all"?new[]{"atk","hp","op","cost"}:new[]{a.op[7..]};
     var buffer=new List<(string stat,EX_LocalVariable v1,EX_LocalVariable v2)>();
     foreach(var stat in stats){
      var v1=V("Int");var v2=V("Int");
      flow.Add(c.NativeOn(first,Attr14(stat),v1),c.NativeOn(second,Attr14(stat),v2));
      buffer.Add((stat,v1,v2));
     }
     foreach(var (stat,v1,v2) in buffer){
      var call=stat switch{"atk"=>"ChangeAttack","hp"=>"ChangeDefense","op"=>"ChangeOperationCost",_=>"ChangeKreditCost"};
      void Apply16(KismetExpression obj,KismetExpression value){
       flow.Add(stat=="op"?c.CardFunctions(call,obj,id,value,c.Byte(2),Flag(false),Flag(false),Flag(false)):c.CardFunctions(call,obj,id,value,c.Byte(2),Flag(false),V("Bool")));
      }
      Apply16(first,v2);Apply16(second,v1);
     }
     phrases.Add(o.text);
    }
    flow.Label(stop,new EX_Nothing());continue;
   }
   if(a.op.StartsWith("area15_")||a.op=="splash16"){
    var key="Area15"+(++i);var done=key+"Done";var skip=key+"Next";
    if(a.left is not ("ally" or "enemy" or "any")||a.zone is not ("board" or "both" or "front" or "support" or "adjacent" or "hand" or "deck" or "backHQ"))throw new InvalidDataException("未知范围");
    var isList=a.op=="area15_collect";
    if(!isList&&a.zone is "hand" or "deck")throw new InvalidDataException("群体结算仅适用于战场");
    bool canHQ=isList||a.op is "area15_hit" or "splash16";
    var pool=V("Array:Object");var at15=V("Int");var unit15=V("Object");var ids=V(a.op=="area15_retreat"?"Array:Object":"Array:Int");
    flow.Add(c.Array("Array_Clear",ids),c.Set(at15,Int(0)));
    KismetExpression teamArea=a.left=="any"?null:Side(a.left=="enemy");
    var covert=Flag(a.right=="all");
    if(a.zone=="adjacent"){
     var center=Object14(a.target);flow.Unless(c.Valid(center),done);
     flow.Add(c.CardFunctions("GetAdjacentCards",center,covert,pool));
     if(a.op=="splash16")flow.Add(c.Set(V("Int"),c.Array("Array_Add",pool,center)));
    }else if(a.zone is "both" or "backHQ")flow.Add(c.CardFunctions("GetAllCardsOnBoard",covert,pool));
    else if(a.zone is "hand" or "deck")flow.Add(c.CardFunctions("GetAllCards",pool));
    else flow.Add(c.CardFunctions("GetAllUnitsOnBoard",covert,pool));
    flow.Label(key,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",at15,c.Array("Array_Length",pool)),done+"Gather");
    flow.Add(c.Array("Array_Get",pool,at15,unit15));flow.Unless(c.Valid(unit15),skip);
    if(teamArea!=null)flow.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(unit15,"side"),teamArea),skip);
    if(a.zone is "hand" or "deck"){
     var ok=V("Bool");flow.Add(c.NativeOn(unit15,a.zone=="hand"?"IsLocatedInHand":"IsLocatedInDeck",ok));flow.Unless(ok,skip);
    }else if(!canHQ)flow.Unless(c.UnitType(unit15),skip);
    if(a.zone is "front" or "support" or "backHQ"){
     var loc=V("Byte");if(a.zone!="front")flow.Add(c.CardFunctions("GetSupportLineLocationBySide",c.ValueOn(unit15,"side"),loc));
     flow.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(unit15,"location"),a.zone=="front"?c.Byte(7):loc),skip);
    }
    string filter15="";
    if(a.test!=null){
     var prev=item;var oldExit=checkExit13;item=unit15;checkExit13=skip;
     var pred=Test(a.test,1);flow.Unless(pred.code,skip);filter15="中符合「"+pred.words+"」的牌";item=prev;checkExit13=oldExit;
    }
    flow.Add(c.Set(V("Int"),c.Array("Array_Add",ids,a.op=="area15_retreat"?unit15:c.ValueOn(unit15,"cardID"))));
    flow.Label(skip,new EX_Nothing());flow.Add(c.Set(at15,c.Math("Add_IntInt",at15,Int(1))));flow.Jump(key);
    flow.Label(done+"Gather",new EX_Nothing());
    string place=a.zone switch{"backHQ"=>"支援阵线含总部","both"=>"战场（含总部）","board"=>"场上单位","adjacent"=>library.targets[a.target]+"的相邻目标",_=>Zone14(a.zone)};
    string caption=Side14(a.left)+place+(a.op=="splash16"?"及其中心":"")+filter15;
    if(isList){
     flow.Add(c.CardFunctions("JSON_SetIntArray",actor,Text(SlotName15("list",a.slot)),ids,V("Bool")),c.CardFunctions("PersistCustomFields",id,Flag(false)));
     caption="将"+caption+"记入列表"+a.slot;
    }else{
     flow.Unless(c.Math("Greater_IntInt",c.Array("Array_Length",ids),Int(0)),done);
     KismetExpression qty=Int(a.n);string label=a.n.ToString();
     if(a.num14!=null)(qty,label)=Amount14(a.num14,done);
     if(a.op is "area15_hit" or "splash16")flow.Unless(c.Math("Greater_IntInt",qty,Int(0)),done);
     flow.Add(a.op switch{
      "area15_hit" or "splash16"=>c.CardFunctions(o.fn,ids,qty,id,V("Array:Int")),
      "area15_retreat"=>c.CardFunctions(o.fn,ids,id),
      "area15_kill" or "area15_countKill17" or "area15_salvage"=>c.CardFunctions(o.fn,ids,id,V("Int")),
      "area15_suppress" or "area15_remove"=>c.CardFunctions(o.fn,ids,id,V("Bool")),
      "area15_hp" or "area15_loss"=>c.CardFunctions(o.fn,ids,a.op=="area15_hp"?qty:c.Math("Subtract_IntInt",Int(0),qty),id,V("Int")),
      "area15_convert" when officialRefs.TryGetValue(a.asset,out var def15)&&def15.kind is not ("order" or "countermeasure")=>c.CardFunctions(o.fn,ids,id,c.OfficialKey(a.asset),Int(0),Flag(false),V("Array:Int")),
      _=>throw new InvalidDataException("群体转换请指定单位牌")});
     caption+="，"+o.text.Replace("#",label)+(a.op=="area15_convert"?"「"+officialRefs[a.asset].title+"」":"");
    }
    if(a.op=="area15_countKill17"){
     if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("请接入消灭后的动作");
     var prior17=result;var exit17=checkExit13;var count17=V("Int");
     flow.Add(c.Set(count17,c.Array("Array_Length",ids)));result=count17;checkExit13=done;
     caption+="，按目标数量【"+Sequence(a.children,true)+"】";result=prior17;checkExit13=exit17;level--;
    }
    flow.Label(done,new EX_Nothing());phrases.Add(caption);continue;
   }

   if(a.op is "log15" or "logSelf15"){
    flow.Add(c.CardFunctions("AddToBattleLog",a.op=="log15"?Int(0):id,id,Flag(false),Flag(true)));
    phrases.Add(o.text);continue;
   }
   if(a.op.StartsWith("lock15_")||a.op=="unlock15"){
    bool release=a.op=="unlock15";var code=release?a.right:a.op[7..];var team15=Side(a.left=="enemy");
    if(!byte.TryParse(code,out var kind)||kind>5||!release&&a.n<1)throw new InvalidDataException("请选择有效限制和持续回合");
    flow.Add(release?c.CardFunctions(o.fn,team15,c.Byte(kind),id,Flag(false),V("Int")):c.CardFunctions(o.fn,team15,c.Byte(kind),id,Int(a.n)));
    phrases.Add(Side14(a.left)+(release?"解除本牌施加的":"持续"+a.n+"回合")+catalog.ops["lock15_"+code].text);continue;
   }
   if(a.op.StartsWith("flagAdd15_")||a.op.StartsWith("flagRemove15_")){
    var obj=Object14(a.target);var stop="AbilityDone"+(++i);
    flow.Unless(c.Valid(obj),stop);flow.Unless(c.UnitType(obj),stop);
    var holder=c.ValueOn(obj,"cardID");
    flow.Add(a.op.StartsWith("flagAdd")?c.CardFunctions(o.fn,Text(o.tag),holder,id,Flag(true),Flag(false),Flag(false),V("Bool")):
     c.CardFunctions(o.fn,Text(o.tag),holder,id,Flag(false),V("Bool")));
    flow.Label(stop,new EX_Nothing());phrases.Add(library.targets[a.target]+o.text);continue;
   }
   if(a.op is "gate15" or "light15"){
    if(level!=0||callback!="OnPlayedFromHand")throw new InvalidDataException("打出限制和高亮应放在打出事件下");
    if(a.op=="gate15")phrases.Add("限定"+Side14(a.left)+(a.right=="unit"?"单位":a.right=="hq"?"总部":"单位或总部"));
    continue;
   }
   if(a.op is "set19" or "add19" or "store19" or "resolve19" or "copy19" or "reset19" or "while19" or "until19"){
    var prefix="Flow19"+(++i);var stop=prefix+"End";var words=o.text;
    if(a.op is "set19" or "add19"){
     var local=Local19(a.slot);var val=Number14(a.num14,stop);
     flow.Add(c.Set(local,a.op=="add19"?c.Math("Add_IntInt",local,val.value):val.value));words+=a.slot+" "+val.title;
    }else if(a.op is "while19" or "until19"){
     if(a.test==null||a.children is not {Length:>0}||++level>5)throw new InvalidDataException("条件循环需要判断、次数和内部动作，最多嵌套五层");
     var limit=V("Int");var pos=V("Int");var bound=Amount14(a.num14,stop);
     var begin=prefix+"Begin";var next=prefix+"Next";
     flow.Add(c.Set(limit,c.Math("Min",bound.value,Int(32))),c.Set(pos,Int(0)));
     flow.Label(begin,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",pos,limit),stop);
     steps19??=Temp15("Int");
     flow.Unless(c.Math("Less_IntInt",steps19,Int(256)),stop);
     flow.Add(c.Set(steps19,c.Math("Add_IntInt",steps19,Int(1))));
     var prev=loop15;var oldExit=checkExit13;checkExit13=stop;loop15=(next,stop,pos,limit);
     var gate=Test(a.test,1);checkExit13=oldExit;
     flow.Unless(a.op=="until19"?c.Math("Not_PreBool",gate.code):gate.code,stop);
     words+="（"+gate.words+"），最多"+bound.title+"轮【"+Sequence(a.children,true)+"】";
     loop15=prev;level--;flow.Label(next,new EX_Nothing());flow.Add(c.Set(pos,c.Math("Add_IntInt",pos,Int(1))));flow.Jump(begin);
    }else if(a.op=="copy19"){
     var ids=ReadList15(a.slot);
     flow.Add(c.CardFunctions("JSON_SetIntArray",actor,Text(SlotName15("list",a.right)),ids,V("Bool")),c.CardFunctions("PersistCustomFields",id,Flag(false)));
     words+=a.slot+"覆盖到"+a.right;
    }else{
     var owner=Object14(a.target);flow.Unless(c.Valid(owner),stop);var ok=V("Bool");
     var name=Text(SlotName15("id",a.slot));words+=library.targets[a.target]+a.slot;
     if(a.op=="resolve19"){
      if(a.children is not {Length:>0}||++level>5)throw new InvalidDataException("引用需要内部动作，最多嵌套五层");
      var key=V("Int");var obj=V("Object");
      flow.Add(c.Set(key,Int(0)),c.CardFunctions("JSON_GetInt",owner,name,key,ok));flow.Unless(ok,stop);
      flow.Unless(c.Math("Greater_IntInt",key,Int(0)),stop);flow.Add(c.CardFunctions("GetCardFromID",key,obj));flow.Unless(c.Valid(obj),stop);
      var prev=saved;saved=obj;words+="【"+Sequence(a.children,true)+"】";saved=prev;level--;
     }else{
      if(a.op=="store19"){
       var src=Object14(a.left);flow.Unless(c.Valid(src),stop);
       flow.Add(c.CardFunctions("JSON_SetInt",owner,name,c.ValueOn(src,"cardID"),ok));words+="指向"+library.targets[a.left];
      }else foreach(var kind in new[]{"num","id","flag","list"})flow.Add(c.CardFunctions("JSON_Clear",owner,Text(SlotName15(kind,a.slot)),ok));
      flow.Add(c.CardFunctions("PersistCustomFields",c.ValueOn(owner,"cardID"),Flag(false)));
     }
    }
    flow.Label(stop,new EX_Nothing());phrases.Add(words);continue;
   }
   if((a.op.EndsWith("15")&&a.op!="discover15")||a.op is "reverse19" or "index19"){
    var k=a.op;var prefix="ListTask"+(++i);var stop=prefix+"Stop";
    string words=o.text;
    if(k is "skip15" or "break15"){
     var loop=loop15??throw new InvalidDataException("跳出操作只能放在列表遍历内");
     flow.Jump(k=="skip15"?loop.next:loop.done);
    }else if(k is "push15" or "unique15" or "remove15" or "clear15"){
     var name=Text(SlotName15("list",a.slot));var ok=V("Bool");
     if(k=="clear15"){flow.Add(c.CardFunctions("JSON_Clear",actor,name,ok));words+=a.slot;}
     else{
      var obj=Object14(a.target);flow.Unless(c.Valid(obj),stop);var objId=c.ValueOn(obj,"cardID");
      if(k=="unique15")flow.Unless(c.Math("Not_PreBool",c.Array("Array_Contains",ReadList15(a.slot),objId)),stop);
      flow.Add(c.CardFunctions(k=="remove15"?"JSON_RemoveFromIntArray":"JSON_AddToIntArray",actor,name,objId,ok));
      words=library.targets[a.target]+(k=="remove15"?"移出":k=="unique15"?"不重复加入":"加入")+"列表"+a.slot;
     }
     flow.Add(c.CardFunctions("PersistCustomFields",id,Flag(false)));
    }else if(k is "erase15" or "toggle15" or "replace15" or "inc15"){
     var obj=Object14(a.target);flow.Unless(c.Valid(obj),stop);var ok=V("Bool");
     var type=k=="erase15"?a.right:k=="toggle15"?"flag":"num";var name=Text(SlotName15(type,a.slot));
     if(k=="erase15"){
      flow.Add(c.CardFunctions("JSON_Clear",obj,name,ok));words="清除"+library.targets[a.target]+(type=="flag"?"标记":type=="id"?"记录对象":type=="list"?"列表":"记忆数字")+a.slot;
     }else if(k=="toggle15"){
      var v=V("Bool");flow.Add(c.SetBool(v,Flag(false)),c.CardFunctions("JSON_GetBool",obj,name,v,ok),c.CardFunctions("JSON_SetBool",obj,name,c.Math("Not_PreBool",v),ok));words="切换"+library.targets[a.target]+"标记"+a.slot;
     }else{
      var n=Number14(a.num14,stop);
      KismetExpression val=n.value;
      if(k=="inc15"){
       var current=V("Int");flow.Add(c.Set(current,Int(0)),c.CardFunctions("JSON_GetInt",obj,name,current,ok));val=c.Math("Add_IntInt",current,val);
      }
      flow.Add(c.CardFunctions("JSON_SetInt",obj,name,val,ok));words=library.targets[a.target]+"记忆数字"+a.slot+(k=="inc15"?"增加":"设为")+n.title;
     }
     flow.Add(c.CardFunctions("PersistCustomFields",c.ValueOn(obj,"cardID"),Flag(false)));
    }else if(k is "copyHand15" or "copyDeck15" or "copyBottom15" or "copyBoard15" or "pull15"){
     if(callback=="OnOtherCardSpawnedInHand"&&k=="copyHand15"||callback=="OnOtherCardDrawnFromDeck"&&k=="pull15"||callback=="OnOtherCardEnterPlay"&&k=="copyBoard15"||callback is "OnAfterDeckChanged" or "OnDeckShuffled"&&k is "copyDeck15" or "copyBottom15")throw new InvalidDataException("此动作会再次触发当前时机");
     var obj=Object14(a.target);flow.Unless(c.Valid(obj),stop);
     var name=c.ValueOn(obj,"name");var dest=Side(a.left=="enemy");
     if(k=="pull15"){
      var ok=V("Bool");flow.Add(c.NativeOn(obj,"IsLocatedInDeck",ok));flow.Unless(ok,stop);
      flow.Add(c.CardFunctions("DrawSpecificCardFromDeckBySide",id,c.ValueOn(obj,"cardID"),c.ValueOn(obj,"side"),Flag(false)));
      words="从所属牌库抽取"+library.targets[a.target];
     }else{
      words="将"+library.targets[a.target]+"的同名牌加入"+Side14(a.left);
      if(k=="copyHand15"){
       var resultId23=V("Int");
       flow.Add(c.CardFunctions("SpawnCardInHandBySide",dest,name,id,Flag(true),Flag(false),Flag(false),Text(""),c.Member("campaignName"),c.Byte(0),resultId23));words+="手牌";
       if(NeedResult23())ResolveResult23(resultId23);
      }else if(k=="copyBoard15"){
       flow.Unless(c.UnitType(obj),stop);var loc=V("Byte");var rid=V("Int");
       flow.Add(c.CardFunctions("GetSupportLineLocationBySide",dest,loc),c.CardFunctions("SpawnCardToBoard",name,dest,loc,Int(-1),Int(0),c.Member("isGoldCard"),Flag(false),id,c.Byte(0),Flag(false),Flag(false),rid));words+="支援阵线";if(NeedResult23())ResolveResult23(rid);
      }else{
       flow.Add(c.CardFunctions("SpawnCardInDeckBySide",dest,name,id,Int(1),c.Byte(0),Flag(false),Flag(k=="copyBottom15"),Flag(k=="copyDeck15"),Flag(false),Flag(false),V("Array:Int")));words+=k=="copyBottom15"?"牌库底":"牌库并洗牌";
      }
     }
    }else{
     if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("列表需要内部动作，最多套五层");
     var oldItem=item;var oldZone=zone;var prevLoop=loop15;var oldDrawn=drawn;
     var ids=V("Array:Int");var pos15=V("Int");var total=V("Int");var obj=V("Object");var rid=V("Int");
     var next=prefix+"Next";var begin=prefix+"Begin";var one=k is "index19" or "index15" or "pick15" or "peek15";
     zone="list";drawn=null;
     if(k is "loop15" or "reverse19" or "index19" or "index15" or "pick15"){
      ids=ReadList15(a.slot);words+=a.slot;if(k=="index15")words="取列表"+a.slot+"第"+a.n+"张";
     }else if(k=="peek15"){
      flow.Add(c.CardFunctions("GetDeckByside",Side(a.left=="enemy"),ids));zone="deck";words="揭示"+Side14(a.left)+"牌库顶牌";drawn=V("Bool");flow.Add(c.SetBool(drawn,Flag(false)));
     }else if(k=="drawList15"){
      if(a.n<1||a.n>10||callback=="OnOtherCardDrawnFromDeck")throw new InvalidDataException("抽取1至10张，请勿在抽牌事件中重复抽牌");
      flow.Add(c.CardFunctions("DrawCardsFromDeckBySide",id,Side(a.left=="enemy"),Int(a.n),Flag(false),Flag(false),ids,new EX_FloatConst{Value=0.4f}));
      zone="hand";words=Side14(a.left)+"抽"+a.n+"张并逐张处理";
     }else if(k=="deadTurn15"){
      var turn=V("Int");flow.Add(c.CardFunctions("GetTurnNumber",turn),c.CardFunctions("GetDestroyedCardsIDsByTurn",turn,ids));
     }else if(k is "lastTurn15" or "thisTurn15" or "battle15" or "deadBattle15")flow.Add(c.CardFunctions(o.fn,ids));
     else throw new InvalidDataException("未知列表来源");
     if(k=="index15"&&a.n<1)throw new InvalidDataException("序号从1开始");
     flow.Add(c.Set(total,c.Array("Array_Length",ids)));flow.Unless(c.Math("Greater_IntInt",total,Int(0)),stop);
     if(k=="pick15")flow.Add(c.CardFunctions("RandomIntFromRangeWithStream",Int(0),c.Math("Subtract_IntInt",total,Int(1)),pos15));
     else if(k=="index19"){
      var index=Number14(a.num14,stop);flow.Unless(c.Math("Greater_IntInt",index.value,Int(0)),stop);
      flow.Add(c.Set(pos15,c.Math("Subtract_IntInt",index.value,Int(1))));words+="序号"+index.title;
     }else if(k=="reverse19")flow.Add(c.Set(pos15,c.Math("Subtract_IntInt",total,Int(1))));
     else flow.Add(c.Set(pos15,Int(k=="index15"?a.n-1:0)));
     flow.Label(begin,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",pos15,total),stop);if(k=="reverse19")flow.Unless(c.Math("GreaterEqual_IntInt",pos15,Int(0)),stop);
     flow.Add(c.Array("Array_Get",ids,pos15,rid));flow.Unless(c.Math("Greater_IntInt",rid,Int(0)),next);
     flow.Add(c.CardFunctions("GetCardFromID",rid,obj));flow.Unless(c.Valid(obj),next);
     if(k=="peek15")flow.Add(c.CardFunctions("RevealCard",rid,id,V("Int")));
     if(k=="drawList15"){var handOk=V("Bool");flow.Add(c.NativeOn(obj,"IsLocatedInHand",handOk));flow.Unless(handOk,next);}
     item=obj;loop15=(next,stop,pos15,total);string filter="";
     if(a.test!=null){var oldExit=checkExit13;checkExit13=next;var gate=Test(a.test,1);checkExit13=oldExit;flow.Unless(gate.code,next);filter="，若"+gate.words;}
     words+=filter+"【"+Sequence(a.children,true)+"】";
     item=oldItem;zone=oldZone;loop15=prevLoop;drawn=oldDrawn;
     flow.Label(next,new EX_Nothing());
     if(!one){flow.Add(c.Set(pos15,c.Math(k=="reverse19"?"Subtract_IntInt":"Add_IntInt",pos15,Int(1))));flow.Jump(begin);}
     level--;
    }
    flow.Label(stop,new EX_Nothing());phrases.Add(words);continue;
   }

   if(a.op=="copies14"){
    if(!officialRefs.ContainsKey(a.asset)||a.left is not ("ally" or "enemy"))throw new InvalidDataException("请选择卡牌和阵营");
    if(callback is "OnDeckShuffled" or "OnAfterDeckChanged" or "OnOtherCardSpawnedInDeck")throw new InvalidDataException("避免在牌库变化时循环加入卡牌");
    var endCopies="Copies14End"+(++i);var copies=Amount14(a.num14,endCopies);
    flow.Unless(c.Math("Greater_IntInt",copies.value,Int(0)),endCopies);
    flow.Add(c.CardFunctions("SpawnCardInDeckBySide",Side(a.left=="enemy"),c.OfficialKey(a.asset),id,c.Math("Min",copies.value,Int(40)),c.Byte(0),Flag(false),Flag(false),Flag(false),Flag(false),Flag(true),V("Array:Int")));
    flow.Label(endCopies,new EX_Nothing());phrases.Add("将"+copies.title+"张「"+officialRefs[a.asset].title+"」洗入"+Side14(a.left)+"卡组");continue;
   }
   if(a.op is "deck14" or "hand14" or "repeatBy14"){
    if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("有序遍历或重复需要内部动作");
    var loopKey="Ordered14"+(++i);var done14=loopKey+"Done";var skip14=loopKey+"Skip";
    var at14=V("Int");var limit14=V("Int");var oldItem=item;var oldZone=zone;var oldDraw=drawn;var oldResult=result;
    bool repeat=a.op=="repeatBy14";bool deck=a.op=="deck14";
    if(repeat&&level!=1)throw new InvalidDataException("动态重复请放在事件外层");
    var cards14=V(deck?"Array:Int":"Array:Object");var current14=V("Object");
    var words14="";
    if(repeat){
     var times=Amount14(a.num14,done14);words14="重复"+times.title+"次";
     flow.Add(c.Set(limit14,c.Math("Min",times.value,Int(12))));
    }else{
     if(a.left is not ("ally" or "enemy")||a.right is not ("start" or "end")||a.n<1||a.threshold<1||a.threshold>99)throw new InvalidDataException("顺序或张数错误");
     var team14=Side(a.left=="enemy");zone=deck?"deck":"hand";
     flow.Add(c.CardFunctions(deck?"GetDeckByside":"GetCardsInHandBySide",team14,cards14));
     flow.Add(c.Set(limit14,c.Math("Min",Int(a.n),c.Math("Subtract_IntInt",c.Array("Array_Length",cards14),Int(a.threshold-1)))));
     words14=Side14(a.left)+(deck?(a.right=="start"?"牌顶":"牌底"):(a.right=="start"?"手牌左侧":"手牌右侧"))+"起第"+a.threshold+"张开始，依次处理"+a.n+"张";
    }
    flow.Add(c.Set(at14,Int(0)));flow.Label(loopKey,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",at14,limit14),done14);
    var pos14=V("Int");flow.Add(c.Set(pos14,c.Math("Add_IntInt",at14,Int(1))));result=pos14;
    if(!repeat){
     var idx14=V("Int");KismetExpression offset14=c.Math("Add_IntInt",at14,Int(a.threshold-1));
     if(a.right=="end")offset14=c.Math("Subtract_IntInt",c.Math("Subtract_IntInt",c.Array("Array_Length",cards14),Int(1)),offset14);
     flow.Add(c.Set(idx14,offset14));
     if(deck){
      var cardId14=V("Int");flow.Add(c.Array("Array_Get",cards14,idx14,cardId14));
      flow.Unless(c.Math("Greater_IntInt",cardId14,Int(0)),skip14);flow.Add(c.CardFunctions("GetCardFromID",cardId14,current14));
     }else flow.Add(c.Array("Array_Get",cards14,idx14,current14));
     flow.Unless(c.Valid(current14),skip14);
     var inZone14=V("Bool");flow.Add(c.NativeOn(current14,deck?"IsLocatedInDeck":"IsLocatedInHand",inZone14));flow.Unless(inZone14,skip14);
     item=current14;drawn=V("Bool");flow.Add(c.SetBool(drawn,Flag(false)));
    }
    var wordsIn14=Sequence(a.children,true);
    flow.Label(skip14,new EX_Nothing());flow.Add(c.Set(at14,c.Math("Add_IntInt",at14,Int(1))));flow.Jump(loopKey);
    flow.Label(done14,new EX_Nothing());phrases.Add(words14+"【"+wordsIn14+"】");
    level--;item=oldItem;zone=oldZone;drawn=oldDraw;result=oldResult;continue;
   }

   if(a.op=="math14"){
    if(a.children is not {Length:>0}||++level>5)throw new InvalidDataException("计算算式需要内部动作，最多套五层");
    var endMath="MathDone"+(++i);var prev=result;var expr=Amount14(a.num14,endMath);
    result=expr.value;var word=Sequence(a.children,true);result=prev;level--;flow.Label(endMath,new EX_Nothing());
    phrases.Add("计算"+expr.title+"【"+word+"】");continue;
   }
   if(a.op.EndsWith("14")){
    var label14="Do14_"+(++i);var stop=label14+"End";var action=a.op;
    var scope14=action is "sum14" or "sample14" or "sampleKill14" or "read14" or "recall14" or "random14" or "first14" or "each14" or "adj14" or "min14" or "max14" or "count14";
    if(scope14&&(action!="sampleKill14"&&a.children is not {Length:>0}||++level>5))throw new InvalidDataException("请加入内部动作，最多套五层");
    string phrase=o.text;
    if(action is "read14" or "write14" or "add14" or "flag14" or "recall14" or "save14" or "forget14"){
     var slot=Slot14(a.slot);var flag=action=="flag14";var link=action is "save14" or "recall14" or "forget14";
     var holder=link?actor:Object14(a.target);var name=Text("Factory14_"+(link?"ID":flag?"Flag":"Num")+slot);
     flow.Unless(c.Valid(holder),stop);
     var found=V("Bool");var value=V("Int");
     phrase=(link?"":library.targets[a.target])+o.text+slot;
     if(action is "read14" or "recall14" or "add14")flow.Add(c.Set(value,Int(0)),c.CardFunctions("JSON_GetInt",holder,name,value,found));
     if(action=="recall14"){
      var resolved=V("Object");flow.Unless(found,stop);flow.Unless(c.Math("Greater_IntInt",value,Int(0)),stop);
      flow.Add(c.CardFunctions("GetCardFromID",value,resolved));flow.Unless(c.Valid(resolved),stop);
      var old=saved;saved=resolved;phrase+="【"+Sequence(a.children,true)+"】";saved=old;
     }else if(action=="read14"){
      var old=result;result=value;phrase+="【"+Sequence(a.children,true)+"】";result=old;
     }else{
      if(flag){
       flow.Add(c.CardFunctions("JSON_SetBool",holder,name,Flag(a.right=="on"),found));phrase+=a.right=="on"?"开启":"关闭";
      }else{
       KismetExpression val=Int(a.n);
       if(action=="save14"){
        var obj=Object14(a.target);flow.Unless(c.Valid(obj),stop);val=c.ValueOn(obj,"cardID");phrase="将"+library.targets[a.target]+"记为"+slot;
       }else if(action=="forget14")val=Int(0);
       else{
        if(a.right=="calc")val=result??throw new InvalidDataException("数字来源需要计算结果");
        if(action=="add14")val=c.Math("Add_IntInt",value,val);phrase+=a.right=="calc"?"计算结果":a.n.ToString();
       }
       flow.Add(c.CardFunctions("JSON_SetInt",holder,name,val,found));
      }
      flow.Add(c.CardFunctions("PersistCustomFields",c.ValueOn(holder,"cardID"),Flag(false)));
     }
    }else if(scope14){
     var oldZone=zone;var oldItem=item;var oldResult=result;var oldDraw=drawn;var oldExit=checkExit13;
     var adj=action=="adj14";var each=adj||action=="each14";var count=action is "count14" or "sum14";
     var ranked=action is "min14" or "max14";
     zone=adj?"board":a.zone;
     if(zone is "pool24" or "elite24"){
      if(action!="random14"||a.left!="any"||a.children.Any(x=>x.target!="item"||x.op is not ("copyHand15" or "copyDeck15" or "copyBottom15" or "copyBoard15")))throw new InvalidDataException("可用牌池仅支持双方随机并复制当前牌");
     }else if(zone is not ("board" or "front" or "support" or "hand" or "deck" or "both"))throw new InvalidDataException("选择区域无效");
     var center=adj?Object14(a.target):null;
     if(adj)flow.Unless(c.Valid(center),stop);
     drawn=V("Bool");flow.Add(c.SetBool(drawn,Flag(false)));
     var countValue14=V("Int");flow.Add(c.Set(countValue14,Int(0)));
     var options=V("Array:Object");var best=V("Int");var selected=V("Object");
     if(!each&&!count)flow.Add(c.Array("Array_Clear",options));
     var words="";string inside="";
     c.All10(flow,fn,label14+"List",zone,adj||a.left=="any"?null:Side(a.left=="enemy"),(x,skip)=>{
      if(!adj)c.Filter10(a,flow,fn,x,skip,label14+"Filter");
      item=x;
      if(a.test!=null){
       var priorStatic=staticPoolItem;
       if(zone is "pool24" or "elite24")staticPoolItem=x;
       checkExit13=skip;var test=Test(a.test,1);checkExit13=oldExit;
       staticPoolItem=priorStatic;
       flow.Unless(test.code,skip);words="且"+test.words;
      }
      if(each){inside=Sequence(a.children,true);return;}
      if(count){
       KismetExpression inc=Int(1);
       if(action=="sum14"){var val=V("Int");flow.Add(c.NativeOn(x,Attr14(a.relation),val));inc=val;}
       flow.Add(c.Set(countValue14,c.Math("Add_IntInt",countValue14,inc)));return;
      }
      if(ranked){
       var stat=V("Int");flow.Add(c.NativeOn(x,Attr14(a.relation),stat));
       flow.Unless(c.Math("BooleanOR",c.Math("EqualEqual_IntInt",countValue14,Int(0)),c.Math(action=="max14"?"Greater_IntInt":"Less_IntInt",stat,best)),skip);
       flow.Add(c.Set(best,stat),c.Array("Array_Clear",options));
      }
      if(action=="first14")flow.Unless(c.Math("EqualEqual_IntInt",countValue14,Int(0)),skip);
      flow.Add(c.Set(V("Int"),c.Array("Array_Add",options,x)),c.Set(countValue14,Int(1)));
     },center);
     item=oldItem;
     if(action is "sample14" or "sampleKill14"){
      bool killGroup=action=="sampleKill14";
      if(a.n<1||killGroup&&zone is not ("front" or "support" or "board"))throw new InvalidDataException("随机选取至少一张，群体消灭只能选择战场");
      var pickLoop=label14+"Sample";var done=pickLoop+"Done";var pickedIds=V("Array:Int");
      flow.Add(c.Set(countValue14,Int(0)),c.Array("Array_Clear",pickedIds));
      flow.Label(pickLoop,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",countValue14,Int(a.n)),done);
      flow.Unless(c.Math("Greater_IntInt",c.Array("Array_Length",options),Int(0)),done);
      flow.Add(c.CardFunctions("GetRandomCard",options,Flag(false),selected));flow.Unless(c.Valid(selected),done);
      flow.Add(c.SetBool(V("Bool"),c.Array("Array_RemoveItem",options,selected)),c.Set(countValue14,c.Math("Add_IntInt",countValue14,Int(1))));
      if(killGroup)flow.Add(c.Set(V("Int"),c.Array("Array_Add",pickedIds,c.ValueOn(selected,"cardID"))));
      else{
       item=selected;flow.Add(c.SetBool(drawn,Flag(false)));inside=Sequence(a.children,true);
      }
      flow.Jump(pickLoop);flow.Label(done,new EX_Nothing());
      if(killGroup){
       flow.Unless(c.Math("Greater_IntInt",countValue14,Int(0)),stop);
       flow.Add(c.CardFunctions("DestroyMultipleCards",pickedIds,id,V("Int")));
      }
     }else if(!each){
      if(count){result=countValue14;zone=oldZone;drawn=oldDraw;}
      else{
       flow.Unless(c.Math("Greater_IntInt",countValue14,Int(0)),stop);
       if(action=="random14")flow.Add(c.CardFunctions("GetRandomCard",options,Flag(false),selected));
       else flow.Add(c.Array("Array_Get",options,Int(0),selected));
       flow.Unless(c.Valid(selected),stop);item=selected;
      }
      inside=Sequence(a.children,true);
     }
     phrase=(adj?library.targets[a.target]+"的相邻单位":(a.zone=="pool24"?"可用牌池":a.zone=="elite24"?"可用精英牌池":Side14(a.left)+Zone14(a.zone))+FilterText(a))+words+"，"+(ranked?AttrName14(a.relation)+(action=="max14"?"最高":"最低")+"的首张":o.text+(action=="sum14"?AttrName14(a.relation):action.StartsWith("sample")?a.n+"张":""))+(inside==""?"":"【"+inside+"】");
     zone=oldZone;item=oldItem;result=oldResult;drawn=oldDraw;checkExit13=oldExit;
    }else throw new InvalidDataException("无效的筛选动作");
    if(scope14)level--;flow.Label(stop,new EX_Nothing());phrases.Add(phrase);continue;
   }


   if(a.op.StartsWith("batch")){
    var group13=V(a.op=="batchRetreat"?"Array:Object":"Array:Int");var added13=V("Int");
    string tag13="Group13_"+(++i);string done13=tag13+"Done";
    if(a.zone is not ("board" or "front" or "support"))throw new InvalidDataException("群体结算需要选择战场区域");
    flow.Add(c.Array("Array_Clear",group13));
    c.All10(flow,fn,tag13,a.zone,a.left=="any"?null:Side(a.left=="enemy"),(x,skip)=>{
     c.Filter10(a,flow,fn,x,skip,tag13+"Filter");
     flow.Add(c.Set(added13,c.Array("Array_Add",group13,a.op=="batchRetreat"?x:c.ValueOn(x,"cardID"))));
    });
    flow.Unless(c.Math("Greater_IntInt",c.Array("Array_Length",group13),Int(0)),done13);
    flow.Add(a.op switch{
     "batchHit"=>c.CardFunctions(o.fn,group13,Int(a.n),id,V("Array:Int")),
     "batchRetreat"=>c.CardFunctions(o.fn,group13,id),
     "batchKill" or "batchSalvage"=>c.CardFunctions(o.fn,group13,id,V("Int")),
     "batchSuppress" or "batchRemove"=>c.CardFunctions(o.fn,group13,id,V("Bool")),
     "batchHp" or "batchMinusHp"=>c.CardFunctions(o.fn,group13,Int(a.op=="batchHp"?a.n:-a.n),id,V("Int")),
     "batchConvert" when officialRefs.TryGetValue(a.asset,out var conversion)&&conversion.kind is not ("order" or "countermeasure")=>c.CardFunctions(o.fn,group13,id,c.OfficialKey(a.asset),Int(0),Flag(false),V("Array:Int")),
     _=>throw new InvalidDataException("未知群体效果或非单位转换目标")});
    flow.Label(done13,new EX_Nothing());phrases.Add(Describe(a));continue;
   }
   if(a.op=="aim13"){
    if(a!=aim13||level>0)throw new InvalidDataException("限定目标只能在最外层");
    phrases.Add(Describe(a));continue;
   }
   if(a.op=="if13"){
    if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("如果需要内部动作，最多嵌套五层");
    var branch13="Branch13_"+(++i);
    checkExit13=branch13+"End";
    var t13=Test(a.test,1);
    flow.Unless(t13.code,branch13+"Else");
    var yes13=Sequence(a.children,true);
    flow.Jump(branch13+"End");flow.Label(branch13+"Else",new EX_Nothing());
    var no13=a.alternate is {Length:>0}?"，否则【"+Sequence(a.alternate,true)+"】":"";
    flow.Label(branch13+"End",new EX_Nothing());level--;
    phrases.Add("若"+t13.words+"【"+yes13+"】"+no13);continue;
   }
   if(a.op is "repeat13" or "roll13" or "chance13"){
    if(++level>5||a.children is not {Length:>0}||counter)throw new InvalidDataException("流程积木需要内部动作，仅限单位或指令，最多嵌套五层");
    var key13="Flow13_"+(++i);var stop13=key13+"End";
    var value13=V("Int");var prev13=result;
    if(a.op=="repeat13"){
     if(a.n<1||a.n>12||level>1)throw new InvalidDataException("重复次数为1到12，须在最外层");
     flow.Add(c.Set(value13,Int(0)));flow.Label(key13,new EX_Nothing());
     flow.Unless(c.Math("Less_IntInt",value13,Int(a.n)),stop13);
    }else{
     if(a.op=="roll13"&&a.threshold>a.n)throw new InvalidDataException("随机区间下限大于上限");
     flow.Add(c.CardFunctions("RandomIntFromRangeWithStream",Int(a.op=="roll13"?a.threshold:1),Int(a.op=="roll13"?a.n:100),value13));
     if(a.op=="chance13")flow.Unless(c.Math("LessEqual_IntInt",value13,Int(a.n)),stop13);
     else result=value13;
    }
    var inside13=Sequence(a.children,true);result=prev13;
    if(a.op=="repeat13"){flow.Add(c.Set(value13,c.Math("Add_IntInt",value13,Int(1))));flow.Jump(key13);}
    flow.Label(stop13,new EX_Nothing());level--;phrases.Add(Describe(a)+"【"+inside13+"】");continue;
   }
   if(a.op is "bind" or "scan" or "calc" or "phase" or "upgrade"){
    if(++level>5||a.children is not {Length:>0})throw new InvalidDataException("容器需要内部动作，最多嵌套五层");
    string key="Ten"+(++i),end=key+"Done",desc="";
    if(a.op=="scan"){
     if(a.zone is not ("board" or "front" or "support" or "hand" or "deck" or "both"))throw new InvalidDataException("筛选区域错误");
     var prev=item;var oldZone=zone;zone=a.zone;var lastDrawn=drawn;drawn=V("Bool");flow.Add(c.SetBool(drawn,Flag(false)));
     c.All10(flow,fn,key,a.zone,a.left=="any"?null:Side(a.left=="enemy"),(x,skip)=>{
      c.Filter10(a,flow,fn,x,skip,key+"Filter");item=x;
      desc=Sequence(a.children,true);
     });item=prev;zone=oldZone;drawn=lastDrawn;
    }else if(a.op=="bind"){
     var prev=saved;
     KismetExpression obj=a.target switch{"self"=>actor,"picked" when callback=="OnPlayedFromHand"=>c.Local(fn,"targetCard"),"event"=>subject,"spawned"=>spawned,"item"=>item,_=>null};
     if(obj==null)throw new InvalidDataException("找不到要记录的对象");
     saved=obj;flow.Unless(c.Valid(saved),end);desc=Sequence(a.children,true);saved=prev;
    }else if(a.op=="calc"){
     var prev=result;
     KismetExpression lhs;
     if(a.left.Contains(".")){
      var obj=Object14(a.left.Split('.')[0]);
      flow.Unless(c.Valid(obj),end);
      var val=V("Int");
      flow.Add(c.NativeOn(obj,a.left.Split('.')[1] switch{"atk"=>"getTotalAttack","hp"=>"getTotalDefense","op"=>"getTotalOperationCost","cost"=>"getTotalKreditCost",_=>throw new InvalidDataException("无效属性")},val));lhs=val;
     }else lhs=Metric(a.left);
     var temp=V("Int");result=temp;
     if(a.relation=="rev")flow.Add(c.Set(temp,c.Math("Subtract_IntInt",Int(a.n),lhs)));
     else flow.Add(c.Set(temp,c.Math(a.relation switch{"+"=>"Add_IntInt","-"=>"Subtract_IntInt","×"=>"Multiply_IntInt",_=>throw new InvalidDataException("无效算式")},lhs,Int(a.n))));
     flow.Unless(c.Math("GreaterEqual_IntInt",temp,Int(0)),key+"Zero");flow.Jump(key+"Ready");
     flow.Label(key+"Zero",c.Set(temp,Int(0)));flow.Label(key+"Ready",new EX_Nothing());
     desc=Sequence(a.children,true);result=prev;
    }else{
     if(!unit)throw new InvalidDataException("形态仅限单位");
     var has=V("Bool");var native=V("Bool");var flag=V("Bool");
     flow.Add(c.CardFunctions("JSON_GetBool",actor,Text("TenUpgraded"),flag,has),c.NativeOn(actor,"IsVeteran",Flag(false),native));
     var up=c.Math("BooleanOR",native,has);
     flow.Unless(a.op=="upgrade"||a.left=="base"?c.Math("Not_PreBool",up):up,end);
     if(a.op=="upgrade")flow.Add(c.CardFunctions("JSON_SetBool",actor,Text("TenUpgraded"),Flag(true),has),c.CardFunctions("PersistCustomFields",id,Flag(false)));
     desc=Sequence(a.children,true);
    }
    flow.Label(end,new EX_Nothing());phrases.Add(Describe(a)+"【"+desc+"】");level--;continue;
   }
   if(a.op is "echo3" or "block3"){
    if(callback!=o.fn)throw new InvalidDataException("动作时机不匹配");
    if(a.op=="echo3")flow.Add(c.Set(c.Out(c.Local(fn,"TriggerMultiple")),Int(1)));
    else flow.Add(c.SetBool(c.Out(c.Local(fn,"blocked")),Flag(true)));
    phrases.Add(o.text);continue;
   }
   if(a.op=="cancel3"){
    if(nested||!counter||callback!="OnOtherCardPlayedFromHand")throw new InvalidDataException("反制指令仅可用于反制牌出牌监听的外层");
    phrases.Add(o.text);continue;
   }
   if(a.op=="interrupt3"){
    if(callback!="OnOtherCardAttacks")throw new InvalidDataException("中断交战仅用于单位攻击时");
    flow.Add(c.SetBool(c.Out(c.Local(fn,"AttackedAndStopped")),Flag(true)));phrases.Add(o.text);continue;
   }
   if(a.op is "stopAttack17" or "fallenAttack17" or "cancelDeploy17"){
    if(callback!=o.fn)throw new InvalidDataException("此动作只能连接到"+library.events[o.fn].text);
    if(a.op=="fallenAttack17"){
     var still17=V("Bool");flow.Add(c.SetBool(still17,Flag(false)),c.NativeOn(subject,"IsLocatedOnBoard",still17),c.SetBool(c.Out(c.Local(fn,"AttackedAndStopped")),c.Math("Not_PreBool",still17)));
    }else flow.Add(c.SetBool(c.Out(c.Local(fn,a.op=="stopAttack17"?"stopAttack":"cancelDeploymentEffect")),Flag(true)));
    phrases.Add(o.text);continue;
   }
   if(a.op is "addTag17" or "dropTag17"){
    if(!CardPatch.Subtypes17.Contains(a.right))throw new InvalidDataException("请选择支持的类别标签");
    var obj17=Object14(a.target);var skip17="TagDone17"+(++i);flow.Unless(c.Valid(obj17),skip17);
    var tid17=c.ValueOn(obj17,"cardID");var tag17=c.GameplayTag(a.right);
    flow.Add(a.op=="addTag17"?c.CardFunctions(o.fn,tag17,tid17,id,V("Int")):c.CardFunctions(o.fn,tag17,tid17,id,Flag(false),V("Int")));
    flow.Label(skip17,new EX_Nothing());phrases.Add("为"+library.targets[a.target]+o.text+"「"+library.traits[a.right]+"」");continue;
   }
   if(a.op is "remove17" or "discard17" or "deploy17"){
    if(item==null||zone!="deck"||callback is "OnAfterDeckChanged" or "OnOtherCardDiscarded"||a.op=="deploy17"&&callback=="OnOtherCardEnterPlay")throw new InvalidDataException("需要在牌库中处理当前牌，请避免重复触发事件");
    bool bindDeploy23=a.op=="deploy17"&&NeedResult23();
    if(bindDeploy23){spawned=V("Object");flow.Add(c.SetObject(spawned,new EX_NoObject()));}
    var done17="DeckAction17"+(++i);var ok17=V("Bool");var ref17=c.ValueOn(item,"cardID");
    flow.Unless(c.Valid(item),done17);flow.Add(c.NativeOn(item,"IsLocatedInDeck",ok17));flow.Unless(ok17,done17);
    if(a.op=="deploy17"){
     flow.Unless(c.UnitType(item),done17);var loc17=V("Byte");var dest17=c.ValueOn(item,"side");var spawned17=V("Int");
     flow.Add(c.Set(spawned17,Int(-1)),c.CardFunctions("GetSupportLineLocationBySide",dest17,loc17),c.CardFunctions("SpawnCardToBoard",c.ValueOn(item,"name"),dest17,loc17,Int(-1),Int(0),c.Member("isGoldCard"),Flag(false),id,c.Byte(0),Flag(false),Flag(false),spawned17));
     flow.Unless(c.Math("Greater_IntInt",spawned17,Int(0)),done17);if(bindDeploy23)flow.Add(c.CardFunctions("GetCardFromID",spawned17,spawned));
    }
    flow.Add(c.CardFunctions("DiscardCardFromDeck",ref17,id,Flag(a.op!="discard17"),a.op=="deploy17"?c.ValueOn(item,"hasCovert"):Flag(false),V("Bool")));
    flow.Label(done17,new EX_Nothing());phrases.Add(o.text);continue;
   }
   if(a.op.StartsWith("tutor17_")||a.op.StartsWith("seek17_")){
    bool seek17=a.op.StartsWith("seek17_");var oldResult17=result;
    if(seek17&&a.children is not {Length:>0})throw new InvalidDataException("请接入处理当前牌的动作");
    if(++level>5||a.n is <1 or >99||a.left is not ("ally" or "enemy")||a.threshold is <0 or >99)throw new InvalidDataException("请检查检索数量、阵营和费用上限");
    if(!seek17&&callback is ("OnAfterDeckChanged" or "OnOtherCardDrawnFromDeck" or "OnOtherCardSpawnedInHand" or "OnCardDrawnFromDeck"))throw new InvalidDataException("抽取会再次触发当前事件");
    var oldZone17=zone;var oldItem17=item;var oldExit17=checkExit13;var oldDraw17=drawn;
    var key17="Tutor17_"+(++i);var begin17=key17+"Begin";var scan17=key17+"Scan";var next17=key17+"Next";var choose17=key17+"Choose";var end17=key17+"End";
    var who17=Side(a.left=="enemy");var ids17=V("Array:Int");var pool17=V("Array:Object");var at17=V("Int");var best17=V("Int");
    var id17=V("Int");var card17=V("Object");var chosen17=V("Object");var times17=V("Int");var valid17=V("Bool");var words17="";
    flow.Add(c.Set(times17,Int(0)));if(!seek17)flow.Label(begin17,new EX_Nothing());
    flow.Unless(c.Math("Less_IntInt",times17,Int(a.n)),end17);
    flow.Add(c.Array("Array_Clear",ids17),c.Array("Array_Clear",pool17),c.CardFunctions("GetDeckByside",who17,ids17),c.Set(at17,Int(0)));
    flow.Label(scan17,new EX_Nothing());
    flow.Unless(c.Math("Less_IntInt",at17,c.Array("Array_Length",ids17)),choose17);
    KismetExpression pos17=at17;
    if(a.op is "tutor17_bottom" or "seek17_bottom")pos17=c.Math("Subtract_IntInt",c.Math("Subtract_IntInt",c.Array("Array_Length",ids17),Int(1)),at17);
    flow.Add(c.Array("Array_Get",ids17,pos17,id17),c.CardFunctions("GetCardFromID",id17,card17));
    flow.Unless(c.Valid(card17),next17);flow.Add(c.NativeOn(card17,"IsLocatedInDeck",valid17));flow.Unless(valid17,next17);
    c.Filter10(a,flow,fn,card17,next17,key17+"Filter");
    zone="deck";item=card17;checkExit13=next17;
    if(a.test!=null){var test17=Test(a.test,1);flow.Unless(test17.code,next17);words17="且"+test17.words;}
    if(a.op is "tutor17_min" or "tutor17_max"){
     var cost17=V("Int");flow.Add(c.NativeOn(card17,"getTotalKreditCost",cost17));
     flow.Unless(c.Math("BooleanOR",c.Math("EqualEqual_IntInt",c.Array("Array_Length",pool17),Int(0)),c.Math(a.op=="tutor17_min"?"Less_IntInt":"Greater_IntInt",cost17,best17)),next17);
     flow.Add(c.Set(best17,cost17),c.Array("Array_Clear",pool17));
    }
    flow.Add(c.Set(V("Int"),c.Array("Array_Add",pool17,card17)));
    if(a.op is "tutor17_top" or "tutor17_bottom")flow.Jump(choose17);
    flow.Label(next17,new EX_Nothing());flow.Add(c.Set(at17,c.Math("Add_IntInt",at17,Int(1))));flow.Jump(scan17);
    flow.Label(choose17,new EX_Nothing());
    if(seek17){flow.Label(begin17,new EX_Nothing());flow.Unless(c.Math("Less_IntInt",times17,Int(a.n)),end17);}
    flow.Unless(c.Math("Greater_IntInt",c.Array("Array_Length",pool17),Int(0)),end17);
    flow.Add(a.op is "tutor17_random" or "seek17_random"?c.CardFunctions("GetRandomCard",pool17,Flag(false),chosen17):c.Array("Array_Get",pool17,Int(0),chosen17));flow.Unless(c.Valid(chosen17),end17);
    if(seek17){
     flow.Add(c.SetBool(V("Bool"),c.Array("Array_RemoveItem",pool17,chosen17)),c.NativeOn(chosen17,"IsLocatedInDeck",valid17));flow.Unless(valid17,begin17);
     flow.Add(c.Set(times17,c.Math("Add_IntInt",times17,Int(1))));result=times17;
    }else flow.Add(c.CardFunctions("DrawSpecificCardFromDeckBySide",id,c.ValueOn(chosen17,"cardID"),who17,Flag(false)),c.Set(times17,c.Math("Add_IntInt",times17,Int(1))));
    var inside17="";zone=seek17?"deck":"hand";item=chosen17;drawn=seek17?V("Bool"):null;if(seek17)flow.Add(c.SetBool(drawn,Flag(false)));checkExit13=begin17;
    if(a.children is {Length:>0}){
     if(!seek17){flow.Add(c.NativeOn(chosen17,"IsLocatedInHand",valid17));flow.Unless(valid17,begin17);}
     inside17=Sequence(a.children,true);
    }
    flow.Jump(begin17);flow.Label(end17,new EX_Nothing());
    result=oldResult17;zone=oldZone17;item=oldItem17;drawn=oldDraw17;checkExit13=oldExit17;level--;
    phrases.Add(Side14(a.left)+o.text+" ×"+a.n+"，"+FilterText(a)+words17+(inside17==""?"":(seek17?"，依次【":"，每张入手后【")+inside17+"】"));continue;
   }
   if(a.op=="take"){
    if(item==null||zone!="deck")throw new InvalidDataException("抽取当前牌须置于牌库遍历内");
    var done=drawn??throw new InvalidDataException("抽取需要牌库");
    var finish="NoDraw"+(++i);
    flow.Unless(c.Math("Not_PreBool",done),finish);
    flow.Unless(c.Math("EqualEqual_ByteByte",c.ValueOn(item,"side"),side),finish);
    flow.Add(c.SetBool(done,Flag(true)),c.CardFunctions("DrawSpecificCardFromDeckBySide",id,c.ValueOn(item,"cardID"),side,Flag(false)));
    flow.Label(finish,new EX_Nothing());phrases.Add("抽取首张匹配的己方牌");continue;
   }
   if(a.op is "muster16" or "spawn16"){
    if(callback=="OnOtherCardEnterPlay")throw new InvalidDataException("进场事件中请勿再次召集或生成单位");
    if(!officialRefs.TryGetValue(a.asset,out var unit16)||unit16.kind is "order" or "countermeasure"||a.zone is not ("board" or "front" or "near" or "before")||a.left is not ("ally" or "enemy"))throw new InvalidDataException("召集或生成请选一个单位和有效阵线");
    var team16=Side(a.left=="enemy");var loc16=V("Byte");var rid16=V("Int");
    if(a.zone!="front")flow.Add(c.CardFunctions("GetSupportLineLocationBySide",team16,loc16));
    KismetExpression index16=Int(-1);
    if(a.zone is "near" or "before"){
     var ownerHQ=HQ(team16);
     index16=c.Math("Add_IntInt",c.ValueOn(ownerHQ,"locationNumber"),Int(a.zone=="near"?1:0));
    }
    flow.Add(c.Set(rid16,Int(-1)),c.CardFunctions("SpawnCardToBoard",c.OfficialKey(a.asset),team16,a.zone=="front"?c.Byte(7):loc16,index16,Int(0),c.Member("isGoldCard"),Flag(a.right=="blitz"),id,c.Byte(0),Flag(false),Flag(a.op=="muster16"),rid16));
    spawned=V("Object");flow.Add(c.SetObject(spawned,new EX_NoObject()));
    var skip16="SkipMuster"+(++i);flow.Unless(c.Math("Greater_IntInt",rid16,Int(0)),skip16);
    flow.Add(c.CardFunctions("GetCardFromID",rid16,spawned));flow.Label(skip16,new EX_Nothing());
    phrases.Add((a.left=="ally"?"友方":"敌方")+(a.op=="muster16"?"召集":"生成")+"「"+unit16.title+"」至"+(a.zone switch{"front"=>"前线","near"=>"总部右侧","before"=>"总部左侧",_=>"支援阵线"})+(a.right=="blitz"?"并获得闪击":""));continue;
   }
   if(a.op=="ref"){
    if(!officialRefs.TryGetValue(a.asset,out var def))throw new InvalidDataException("未识别的官方资产");
    var name=c.OfficialKey(a.asset);var destSide=Side(a.left=="enemy");
    if(a.zone=="hand"){
     var resultId23=V("Int");
     flow.Add(c.CardFunctions("SpawnCardInHandBySide",destSide,name,id,Flag(true),Flag(false),Flag(false),Text(""),c.Member("campaignName"),c.Byte(0),resultId23));
     if(NeedResult23())ResolveResult23(resultId23);
    }
    else if(a.zone=="deck")flow.Add(c.CardFunctions("SpawnCardInDeckBySide",destSide,name,id,Int(1),c.Byte(0),Flag(false),Flag(false),Flag(true),Flag(false),Flag(false),V("Array:Int")));
    else{
     if(def.kind is "order" or "countermeasure")throw new InvalidDataException("只有单位可以进入支援阵线");
     var loc=V("Byte");var rid=V("Int");
     flow.Add(c.CardFunctions("GetSupportLineLocationBySide",destSide,loc),c.CardFunctions("SpawnCardToBoard",name,destSide,loc,Int(-1),Int(0),c.Member("isGoldCard"),Flag(false),id,c.Byte(0),Flag(false),Flag(false),rid));
     spawned=V("Object");var skip="RefSkip"+(++i);flow.Add(c.SetObject(spawned,new EX_NoObject()));flow.Unless(c.Math("Greater_IntInt",rid,Int(0)),skip);
     flow.Add(c.CardFunctions("GetCardFromID",rid,spawned));flow.Label(skip,new EX_Nothing());
    }
    phrases.Add(Describe(a));continue;
   }
   if(a.op=="later"){
    if(nested||a.children is not {Length:>0})throw new InvalidDataException("延迟执行只允许放在事件外层");
    var key=DelayKey(a);var stamp=V("Int");
    flow.Add(c.CardFunctions("GetTurnNumber",stamp),c.CardFunctions("JSON_SetInt",actor,Text(key),stamp,V("Bool")));
    if(a.target!="none"){
     KismetExpression obj=a.target switch{"spawned"=>spawned,"picked" when callback=="OnPlayedFromHand"=>c.Local(fn,"targetCard"),"event"=>subject,"self"=>actor,_=>null};
     if(obj==null)throw new InvalidDataException("延迟目标不存在");
     var tmp=V("Int");var miss="DelayNull"+(++i);
     flow.Add(c.Set(tmp,Int(-1)));flow.Unless(c.Valid(obj),miss);flow.Add(c.Set(tmp,c.ValueOn(obj,"cardID")));flow.Label(miss,new EX_Nothing());
     flow.Add(c.CardFunctions("JSON_SetInt",actor,Text(key+"ID"),tmp,V("Bool")));
    }
    flow.Add(c.CardFunctions("PersistCustomFields",id,Flag(false)));
    phrases.Add(Describe(a)+"【"+string.Join("，",a.children.Select(Describe))+"】");continue;
   }
   if(a.op=="twice"){
    if(nested||callback!="OnPlayedFromHand")throw new InvalidDataException("双阶段开发位置错误");
    flow.Add(c.CardFunctions("selectCardToDraw",id,Flag(false),Flag(false),V("Int")));phrases.Add(Describe(a));continue;
   }


   if(a.op=="dual"){
    if(nested||callback!="OnPlayedFromHand")throw new InvalidDataException("双指向位置错误");
    phrases.Add("指定不同的 A（"+Group(a.left)+"）和 B（"+Group(a.right)+"）"+(a.relation=="same"?"，同阵营":a.relation=="opposite"?"，不同阵营":""));continue;
   }
   if(a.op=="duel"&&a.left!=null){
    var x24=Object14(a.left);var y24=Object14(a.right);var skip24="noFight"+(++i);
    foreach(var side24 in new[]{x24,y24}){
     flow.Unless(c.Valid(side24),skip24);
     flow.Unless(c.UnitType(side24),skip24);
     var live24=V("Bool");flow.Add(c.NativeOn(side24,"IsLocatedOnBoard",live24));flow.Unless(live24,skip24);
    }
    flow.Unless(c.Math("NotEqual_ByteByte",c.ValueOn(x24,"side"),c.ValueOn(y24,"side")),skip24);
    flow.Add(c.CardFunctions("MakeCardsFight",x24,y24,id,V("Int")));
    flow.Label(skip24,new EX_Nothing());phrases.Add("使"+library.targets[a.left]+"与"+library.targets[a.right]+"战斗");continue;
   }
   if(a.op=="duel"){
    if(nested||callback!="OnPlayedFromHand"||pair==null)throw new InvalidDataException("交战需要双指向");
    var first=c.Local(fn,"targetCard");var second=c.Local(fn,"secondTargetCard");
    flow.Unless(c.Valid(first),"return");flow.Unless(c.Valid(second),"return");
    flow.Add(c.CardFunctions("MakeCardsFight",first,second,id,V("Int")));phrases.Add(o.text);continue;
   }
   if(a.op=="bestow"&&nested)throw new InvalidDataException("不能嵌套授予事件");
   if(a.op.StartsWith("mem")){
    if(a.slot is not ("A" or "B" or "C"))throw new InvalidDataException("记忆编号");
    KismetExpression val=Int(a.op=="memReset"?0:a.n);
    if(a.op is "memAdd" or "memSub")val=c.Math(a.op=="memAdd"?"Add_IntInt":"Subtract_IntInt",Metric("memo"+a.slot),val);
    flow.Add(c.CardFunctions("JSON_SetInt",actor,Text("Factory7_"+a.slot),val,V("Bool")),c.CardFunctions("PersistCustomFields",id,Flag(false)));
    phrases.Add(Describe(a));continue;
   }
   if(a.op.StartsWith("picked")){
    if(callback!="OnHandTargetSelected")throw new InvalidDataException("选中动作需放入开发或手牌选择内");
    var chosen13=c.ValueOn(subject,"cardID");
    if(a.op is "pickedPlay13" or "pickedFront13")flow.Unless(c.UnitType(subject),"return");
    if(a.op=="pickedShuffle13")flow.Add(c.CardFunctions("MoveCardToTopOfOwnersDeck",chosen13,id,Int(0),V("Int")));
    if(a.op=="pickedConvert13"){
     if(!officialRefs.TryGetValue(a.asset,out var cc13)||cc13.kind is "order" or "countermeasure")throw new InvalidDataException("请指定转换单位");
     var list13=V("Array:Int");
     flow.Add(c.Array("Array_Clear",list13),c.Set(V("Int"),c.Array("Array_Add",list13,chosen13)),
      c.CardFunctions(o.fn,list13,id,c.OfficialKey(a.asset),Int(0),Flag(false),V("Array:Int")));
    }else flow.Add(a.op switch{
     "pickedShuffle13"=>c.CardFunctions(o.fn,side,Flag(false),id,V("Bool")),
     "pickedPlay13" or "pickedFront13"=>c.CardFunctions(o.fn,subject,Flag(a.op=="pickedFront13"),id,V("Int"),Int(-1)),
     "pickedSet13"=>c.CardFunctions(o.fn,subject,id,Int(a.n),c.Byte(2),Flag(false),V("Bool")),
     "pickedDiscard13"=>c.CardFunctions(o.fn,chosen13,id,Flag(false),Flag(false),V("Bool")),
     "pickedReveal13"=>c.CardFunctions(o.fn,chosen13,id,V("Int")),
     "pickedCopy13"=>c.CardFunctions(o.fn,side,c.ValueOn(subject,"name"),id,Flag(true),Flag(false),Flag(false),Text(""),c.Member("campaignName"),c.Byte(0),V("Int")),
     "pickedBlitz"=>c.CardFunctions(o.fn,c.ValueOn(subject,"cardID"),id),
     "pickedTop"=>c.CardFunctions(o.fn,c.ValueOn(subject,"cardID"),id,Int(0),V("Int")),
     "pickedLeft"=>c.CardFunctions(o.fn,subject,V("Bool")),
     _=>c.CardFunctions(o.fn,subject,id,Int(a.op=="pickedDiscount"?-a.n:a.n),c.Byte(1),Flag(false),V("Bool"))});
    phrases.Add(Describe(a));continue;
   }
   if(a.op is "choose" or "selectHand" or "payOrSelect16" or "develop" or "directed" or "discover15" or "fixed16" or "forecast"){
    if(nested||death||callback!="OnPlayedFromHand"&&!(a.op=="selectHand"&&callback=="OnStartOfTurn"))throw new InvalidDataException("不能嵌套选择");
    if(a.op=="choose"){
     if(a.children.Length==0||a.alternate.Length==0)throw new InvalidDataException("二选一缺少分支");
     var option=V("Byte");flow.Add(c.Native("WhichChooseOne",option));
     flow.Unless(c.Math("EqualEqual_ByteByte",option,c.Byte(0)),"second");
     labels.Add(Sequence(a.children,true));flow.Jump("choiceDone");flow.Label("second",new EX_Nothing());
     flow.Unless(c.Math("EqualEqual_ByteByte",option,c.Byte(1)),"choiceDone");
     labels.Add(Sequence(a.alternate,true));flow.Label("choiceDone",new EX_Nothing());
     phrases.Add("二选一【"+string.Join("】或【",labels)+"】");
    }else{
     if(a.op=="payOrSelect16"){
      if(a.n is <1 or >99||a.children is not {Length:>0})throw new InvalidDataException("请设置支付数额和选中后动作");
      var available16=V("Int");flow.Add(c.CardFunctions("GetKreditsBySide",side,available16));
      flow.Unless(c.Math("GreaterEqual_IntInt",available16,Int(a.n)),"SelectInstead16");
      flow.Add(c.CardFunctions("GiveKreditsBySide",side,Int(-a.n),id,V("Bool")));flow.Jump("ChoiceEnd16");
      flow.Label("SelectInstead16",new EX_Nothing());
     }
     flow.Add(a.op=="forecast"?c.CardFunctions("Forecast",c.Self(),V("Int")):a.op is "develop" or "directed" or "discover15" or "fixed16"?c.CardFunctions(o.fn,id,Flag(false),Flag(false),V("Int")):c.CardFunctions(o.fn,id,V("Int")));
     if(a.op=="payOrSelect16")flow.Label("ChoiceEnd16",new EX_Nothing());
     phrases.Add((a.op=="payOrSelect16"?"若可能，花费 "+a.n+" 指挥点，否则选择一张手牌":a.op=="forecast"?"预报天气":a.op=="fixed16"?"开发【"+string.Join("、",a.subset.Select(k=>officialRefs[k].title))+"】":a.op=="discover15"?DiscoverLabel15(a):a.op=="directed"?"开发【"+catalog.pools[a.preset].text+(a.subset==null?"":" · 自选"+a.subset.Length+"张")+"】":a.op=="develop"?(a.random?"随机开发":"开发")+"【"+string.Join("、",a.pool.Select(n=>plans[n].title))+"】":"选择一张手牌")+(a.children.Length==0?"":"，选中后【"+string.Join("，",a.children.Select(Describe))+"】"));
    }
    continue;
   }
   if(a.op=="grant"){
    if(nested||death)throw new InvalidDataException("不能嵌套亡计");
    if(a.children is not {Length:>0})throw new InvalidDataException("请添加亡计动作");
    string field="FactoryDeath"+grants.Count;
    if(nativeMark){
     var marker=c.Member("customName2");
     flow.Add(new EX_Let{Value=marker.Variable,Variable=marker,Expression=c.Key("FactoryDeathActive")});
     flow.Add(c.CardFunctions("PersistCustomFields",id,Flag(false)));
    }else flow.Add(c.CardFunctions("JSON_SetBool",c.Self(),Text(field),Flag(true),V("Bool")),
             c.CardFunctions("PersistCustomFields",id,Flag(false)));
    grants.Add((field,a.children));phrases.Add("获得亡计【"+string.Join("，",a.children.Select(Describe))+"】");continue;
   }
   var team=Side(a.target=="enemySide"||a.target!="allySide"&&o.enemy);
   KismetExpression target=actor;
   var mark="T"+(++i);
   EX_LocalVariable at=null,list=null;
   if(o.unit){
    switch(a.target){
     case null:case "":case "self":break;
     case "item":case "saved":
      target=(a.target=="item"?item:saved)??throw new InvalidDataException("未绑定的对象");break;
     case "spawned":
      target=spawned??throw new InvalidDataException("先在同一段中召唤单位");
      flow.Unless(c.Valid(target),mark+"skip");break;
     case "first":case "second":
      if(pair==null||callback!="OnPlayedFromHand"||nested)throw new InvalidDataException("A、B 目标只能在双指向的打出动作使用");
      target=c.Local(fn,a.target=="first"?"targetCard":"secondTargetCard");flow.Unless(c.Valid(target),mark+"skip");break;
     case "picked":
      target=c.Local(fn,"targetCard");flow.Unless(c.Valid(target),mark+"skip");if(a.op=="pin")flow.Unless(c.UnitType(target),mark+"skip");break;
     case "anyAlly14":case "anyEnemy14":case "randomAlly":case "randomEnemy":
      if(a.target.EndsWith("14")&&a.op!="hitUnit")throw new InvalidDataException("含总部的随机目标只支持伤害");
      var choices=V("Array:Object");var choice=V("Object");target=choice;
      flow.Add(c.CardFunctions("GetCardsOnBoardBySide",Side(a.target is "randomEnemy" or "anyEnemy14"),Flag(!a.target.EndsWith("14")),Flag(false),choices));
      flow.Unless(c.Math("Less_IntInt",Int(0),c.Array("Array_Length",choices)),mark+"skip");
      flow.Add(c.CardFunctions("GetRandomCard",choices,Flag(false),choice));flow.Unless(c.Valid(choice),mark+"skip");break;
     case "event":case "other":
      target=(a.target=="event"?subject:other)??throw new InvalidDataException("此事件没有对应目标");
      flow.Unless(c.Valid(target),mark+"skip");break;
     case "adjacent":case "allies":case "enemies":case "friends":case "front":case "enemyFront":
      list=V("Array:Object");at=V("Int");var unit=V("Object");target=unit;
      var t=Side(a.target is "enemies" or "enemyFront");
      if(a.target=="adjacent"){
       var center=c.Local(fn,"targetCard");
       flow.Unless(c.Valid(center),mark+"end");
       flow.Add(c.CardFunctions("GetAdjacentCards",center,Flag(false),list));
      }else flow.Add(a.target is "front" or "enemyFront"?c.CardFunctions("GetCardsInFrontlineBySide",t,Flag(false),list):c.CardFunctions("GetCardsOnBoardBySide",t,Flag(true),Flag(false),list));
      flow.Add(c.Set(at,Int(0)));flow.Label(mark+"loop",new EX_Nothing());
      flow.Unless(c.Math("Less_IntInt",at,c.Array("Array_Length",list)),mark+"end");
      flow.Add(c.Array("Array_Get",list,at,unit));flow.Unless(c.Valid(target),mark+"skip");
      if(a.target=="friends")flow.Unless(c.Math("NotEqual_IntInt",c.ValueOn(target,"cardID"),id),mark+"skip");
      break;
     default:throw new InvalidDataException("未知单位目标");
    }
   }
   if(a.op is "repeatDeploy" or "fireDeath" or "stealDeath" or "consumeDeath" or "stealConsume"){
    if(a.target=="self"&&(a.op=="repeatDeploy"&&callback=="OnPlayedFromHand"||a.op!="repeatDeploy"&&callback=="OnDestroyed"))throw new InvalidDataException("不能递归触发自身的当前事件");
    if(callback=="OnPlayedFromHand"&&a.op=="repeatDeploy")
      flow.Unless(c.Math("NotEqual_IntInt",c.ValueOn(target,"cardID"),id),mark+"skip");
   }
   if(a.op=="takeControl")flow.Unless(c.Math("NotEqual_ByteByte",c.ValueOn(target,"side"),side),mark+"skip");
   if(o.where is "deck" or "hand" or "board"){
    if(a.target=="item"&&zone!="list"&&zone!=o.where&&!(o.where=="board"&&zone is "support" or "front"))throw new InvalidDataException("请在正确区域使用"+o.text);
    var inZone=V("Bool");
    flow.Add(c.NativeOn(target,o.where=="deck"?"IsLocatedInDeck":o.where=="hand"?"IsLocatedInHand":"IsLocatedOnBoard",inZone));
    flow.Unless(inZone,mark+"skip");
    if(a.op is "directPlay" or "directFront")flow.Unless(c.UnitType(target),mark+"skip");
   }
   if(a.op=="repeatDeploy"){
    flow.Unless(c.Math("Not_PreBool",c.ValueOn(target,"waitWithOnOtherCardPlayedUntilHandTargetSelected")),mark+"skip");
   }
   if(a.op=="convert13"&&(!officialRefs.TryGetValue(a.asset,out var unit13)||unit13.kind is "order" or "countermeasure"))throw new InvalidDataException("请选择转换后的单位");
   int argIndex=-1;
   string exprTitle=null;
   KismetExpression amount=Int(a.n);
   if(!string.IsNullOrEmpty(a.amount)){
    if(!catalog.amounts.Contains(a.op))throw new InvalidDataException("该动作不支持动态数值");
    if(a.amount=="expr14")(amount,exprTitle)=Amount14(a.num14,mark+"skip");else amount=Metric(a.amount);
   }
   EX_LocalVariable V(string type)=>c.Variable("Block"+(++i),type,fn);
   EX_LocalVariable Single13(bool obj){
    var values=V(obj?"Array:Object":"Array:Int");var inserted=V("Int");
    flow.Add(c.Array("Array_Clear",values),c.Set(inserted,c.Array("Array_Add",values,obj?target:c.ValueOn(target,"cardID"))));
    return values;
   }
   KismetExpression Arg(string token){
    argIndex++;
    if(o.unit&&argIndex==0&&token=="id")return c.ValueOn(target,"cardID");
    return token switch{
    "source"=>actor,"id"=>id,"n"=>amount,"neg"=>string.IsNullOrEmpty(a.amount)?Int(-a.n):c.Math("Subtract_IntInt",Int(0),amount),
    "ids"=>Single13(false),"objects"=>Single13(true),"asset"=>c.OfficialKey(a.asset),"outIds"=>V("Array:Int"),
    "tag15"=>Text(o.tag),"four"=>c.Byte(4),"const0"=>Int(0),"two"=>c.Byte(2),"minus1"=>Int(-1),"targetId"=>c.ValueOn(target,"cardID"),
    "ownSide"=>side,"targetSide"=>c.ValueOn(target,"side"),"originalSide"=>c.ValueOn(target,"originalSide"),"self"=>target,"side" or "enemy"=>team,"hq"=>HQ(team),
    "no"=>Flag(false),"yes"=>Flag(true),"one"=>c.Byte(1),"zero"=>c.Byte(0),
    "int"=>V("Int"),"byte"=>V("Byte"),"bool"=>V("Bool"),_=>throw new InvalidDataException(token)};}
   // The editor has no campaign title. Use the same board-placement call as
   // BP_CardFunctions.SpawnCardonBattlefield without a temporary FText.
   EX_LocalVariable resultId=null;
   EX_Context SpawnUnit(){
    resultId=V("Int");
    KismetExpression location=c.Byte(7);
    if(a.op=="spawn"){
     var support=V("Byte");
     flow.Add(c.CardFunctions("GetSupportLineLocationBySide",team,support));
     location=support;
    }
    return c.CardFunctions("SpawnCardToBoard",c.Key(plans[a.n].name),team,location,
      Int(-1),Int(0),c.Member("isGoldCard"),Flag(false),id,c.Byte(0),Flag(false),Flag(false),resultId);
   }
   if(a.op=="fightSpawn"){
    if(spawned==null||a.target is not ("event" or "picked" or "other" or "self"))throw new InvalidDataException("战斗需要刚召唤的单位以及另一名单位");
    flow.Unless(c.Valid(spawned),mark+"skip");
    flow.Unless(c.Math("NotEqual_IntInt",c.ValueOn(spawned,"cardID"),c.ValueOn(target,"cardID")),mark+"skip");
    flow.Unless(c.Math("NotEqual_ByteByte",c.ValueOn(spawned,"side"),c.ValueOn(target,"side")),mark+"skip");
   }
   if(a.op is "swapAtkOp" or "swapAtkHp"){
    var oldAtk=V("Int");var oldOther=V("Int");
    flow.Add(c.NativeOn(target,"getTotalAttack",oldAtk),c.NativeOn(target,a.op=="swapAtkOp"?"getTotalOperationCost":"getTotalDefense",oldOther),
     c.CardFunctions("ChangeAttack",target,id,oldOther,c.Byte(2),Flag(false),V("Bool")),
     a.op=="swapAtkOp"?c.CardFunctions("ChangeOperationCost",target,id,oldAtk,c.Byte(2),Flag(false),Flag(false),Flag(false)):c.CardFunctions("ChangeDefense",target,id,oldAtk,c.Byte(2),Flag(false),V("Bool")));
   }else{
   var call=a.op switch{
    "bestow"=>c.CardFunctions("CustomAbilityAdd",Text(GiftKey(a)),c.ValueOn(target,"cardID"),id,Flag(true),Flag(false),Flag(true),V("Bool")),
    "fightSpawn"=>c.CardFunctions(o.fn,spawned,target,id,V("Int")),
    "draw" or "enemyDraw"=>c.CardFunctions(o.fn,id,team,amount,Flag(false),Flag(false),V("Array:Int"),new EX_FloatConst{Value=0.4f}),
    "hand"=>c.CardFunctions(o.fn,team,c.Key(plans[a.n].name),id,Flag(true),Flag(false),Flag(false),Text(""),c.Member("campaignName"),c.Byte(0),V("Int")),
    "shuffle"=>c.CardFunctions(o.fn,team,c.Key(plans[a.n].name),id,Int(1),c.Byte(0),Flag(false),Flag(false),Flag(true),Flag(false),Flag(false),V("Array:Int")),
    "spawn" or "spawnFront"=>SpawnUnit(),
    "slot" when a.n==1=>c.CardFunctions("GainKreditSlot",actor,team),
    _=>c.CardFunctions(o.fn,o.args.Select(Arg).ToArray())};
   bool skipZero=a.op=="hitUnit"&&a.amount is "calc" or "expr14";
   if(skipZero)flow.Unless(c.Math("Greater_IntInt",amount,Int(0)),mark+"zero");
   flow.Add(call);
   if(skipZero)flow.Label(mark+"zero",new EX_Nothing());
   if(resultId!=null){
    spawned=V("Object");flow.Add(c.SetObject(spawned,new EX_NoObject()));
    flow.Unless(c.Math("Greater_IntInt",resultId,Int(0)),mark+"none");
    flow.Add(c.CardFunctions("GetCardFromID",resultId,spawned));
    flow.Label(mark+"none",new EX_Nothing());
   }
   }
   if(a.op is "repeatDeploy" or "takeControl"||!string.IsNullOrEmpty(o.where)||a.op=="fightSpawn"||o.unit&&a.target is "first" or "second" or "spawned" or "event" or "other" or "picked" or "randomAlly" or "randomEnemy" or "anyAlly14" or "anyEnemy14"||at!=null||a.amount=="expr14")flow.Label(mark+"skip",new EX_Nothing());
   if(at!=null){flow.Add(c.Set(at,c.Math("Add_IntInt",at,Int(1))));flow.Jump(mark+"loop");flow.Label(mark+"end",new EX_Nothing());}
   phrases.Add(Describe(a).Replace("〔算式〕",exprTitle??""));
  }
  return string.Join("，",phrases);
 }
 string Describe(Block a){
  string SideName(string t)=>t=="enemy"?"敌方":t=="ally"?"友方":"双方";
  string Zone(string z)=>z=="support"?"支援阵线":z=="front"?"前线":z=="deck"?"牌库":z=="hand"?"手牌":z=="both"?"手牌及牌库":"战场";
  if(a.op.StartsWith("batch"))return SideName(a.left)+Zone(a.zone)+FilterText(a)+" · "+catalog.ops[a.op].text.Replace("#",a.n.ToString())+(a.op=="batchConvert"?"为「"+officialRefs[a.asset].title+"」":"");
  if(a.op=="pickedConvert13")return "将选中牌转换为「"+officialRefs[a.asset].title+"」";
  if(a.op=="aim13")return "限定"+SideName(a.left)+FilterText(a)+(a.right=="damaged"?"且已受伤":a.right=="pinned"?"且已压制":a.right=="ground"?"且为陆军":a.right=="tankInf"?"且为坦克或步兵":a.right=="death"?"且有亡计":"");
  if(a.op=="repeat13")return "重复 "+a.n+" 次";
  if(a.op=="chance13")return "有 "+a.n+"% 概率执行";
  if(a.op=="roll13")return "随机取 "+a.threshold+" 至 "+a.n+" 的整数";
  if(a.op=="convert13")return library.targets[a.target]+"转换为「"+officialRefs[a.asset].title+"」";
  if(a.op=="ref")return "将「"+officialRefs[a.asset].title+"」加入"+SideName(a.left)+Zone(a.zone);
  if(a.op=="twice")return "先开发"+SideName(a.left)+"牌库，再开发"+SideName(a.right)+"牌库";
  if(a.op=="later")return a.trigger=="OnEndOfTurn"?$"第{Math.Max(1,a.n)}次回合结束时":$"第{Math.Max(1,a.n)}次回合开始时";
  if(a.op=="phase")return a.left=="base"?"普通形态":"老兵形态";
  if(a.op=="bind")return "记录"+library.targets[a.target];
  if(a.op=="calc"&&a.left.Contains("."))return "计算"+library.targets[a.left.Split('.')[0]]+AttrName14(a.left.Split('.')[1])+(a.relation=="+"&&a.n==0?"":a.relation=="rev"?"（用"+a.n+"减去此值）":a.relation+a.n);
  if(a.op=="calc")return "计算"+(a.relation=="rev"?a.n+"−"+ValueText(a.left):ValueText(a.left)+a.relation+a.n);
  if(a.op=="scan")return "逐张检查"+SideName(a.left)+Zone(a.zone)+(a.zone=="hand"&&FilterText(a)=="牌"?"":FilterText(a));
  if(a.op=="bestow")return library.targets[a.target]+"获得【"+catalog.bestow[a.trigger]+"，"+string.Join("，",a.children.Select(Describe))+"】";
  string s=(a.op.StartsWith("mem")?"本牌记忆 "+a.slot+" ":"")+catalog.ops[a.op].text;
  if(a.target is "enemySide" or "allySide"){
   var prefix=a.target=="enemySide"?"敌方":"我方";
   s=s.StartsWith("敌方")||s.StartsWith("我方")?prefix+s[2..]:prefix+s;
  }else if(!string.IsNullOrEmpty(a.target)&&a.target!="self"){
   var who13=library.targets[a.target];
   s=s.Contains("自身")?s.Replace("自身",who13):s.Contains("指定手牌")?s.Replace("指定手牌",who13):who13+s;
  }
  return s.Contains('@')?s.Replace("@","「"+plans[a.n].title+"」"):s.Replace("#",string.IsNullOrEmpty(a.amount)?a.n.ToString():"【"+(a.amount=="expr14"?"〔算式〕":a.amount=="calc"?"计算结果":catalog.metrics[a.amount].text)+"】");
 }
 if(rules.Length>0||death&&grants.Count>0||gifts.Any(x=>x.trigger==callback)){
  // Keep old discard callbacks byte-identical when no rule needs the discarder.
  bool needSource3=callback!="OnSuccesfulDiscard"||JsonSerializer.Serialize(rules).Contains(":\"event\"");
  if(needSource3&&!string.IsNullOrEmpty(ev.obj)){
   if(ev.obj.EndsWith("ID")){
    var obj=c.Variable("EventSubject","Object",fn);
    flow.Add(c.CardFunctions("GetCardFromID",c.Local(fn,ev.obj),obj));subject=obj;
   }else subject=c.Local(fn,ev.obj);
  }
  if(!string.IsNullOrEmpty(ev.other))other=c.Local(fn,ev.other);
  if(callback is "OnOtherCardDestroyed" or "OnBeforeOtherCardDestroyed" or "OnBeforeDestroyed" or "OnAfterDestroyed")flow.Unless(c.Math("Not_PreBool",c.Local(fn,"TriggerNotDestroyed")),"return");
  if(ev.unit&&!rules.Any(r=>r.@event.StartsWith("hq")&&r.@event.EndsWith("16"))){
   flow.Unless(c.Valid(subject),"return");
   flow.Unless(c.UnitType(subject),"return");
  }
 }
 foreach(var gift in gifts.Where(x=>x.trigger==callback)){
  string end="GiftDone"+(++i);
  var holder=subject??throw new InvalidDataException("授予事件缺少对象");
  var has=c.Variable("Granted"+i,"Bool",fn);
  flow.Unless(c.Valid(holder),end);
  flow.Add(c.NativeOn(holder,"HasCustomAbilityFromCard",Text(GiftKey(gift)),id,has));
  flow.Unless(has,end);
  var original=id;var originalSide=side;var originalActor=actor;
  actor=holder;id=c.ValueOn(holder,"cardID");side=c.ValueOn(holder,"side");gifted=true;
  Sequence(gift.children,true);
  gifted=false;actor=originalActor;id=original;side=originalSide;
  flow.Label(end,new EX_Nothing());
 }
 foreach(var delay in delays.Where(x=>x.trigger==callback)){
  var key=DelayKey(delay);var done=key+"End";
  var found=c.Variable(key+"Found","Bool",fn);var value=c.Variable(key+"Value","Int",fn);var turn=c.Variable(key+"Turn","Int",fn);
  flow.Add(c.CardFunctions("JSON_GetInt",actor,Text(key),value,found));flow.Unless(found,done);
  flow.Add(c.CardFunctions("GetTurnNumber",turn));
  var due=c.Math("Add_IntInt",value,Int(Math.Max(1,delay.n)-(callback=="OnEndOfTurn"?1:0)));
  flow.Unless(c.Math("GreaterEqual_IntInt",turn,due),done);
  flow.Add(c.CardFunctions("JSON_Clear",actor,Text(key),found),c.CardFunctions("PersistCustomFields",id,Flag(false)));
  if(delay.target!="none"){
   var obj=c.Variable(key+"Obj","Object",fn);
   flow.Add(c.CardFunctions("JSON_GetInt",actor,Text(key+"ID"),value,found));flow.Unless(found,done);
   flow.Unless(c.Math("Greater_IntInt",value,Int(0)),done);flow.Add(c.CardFunctions("GetCardFromID",value,obj));
   flow.Unless(c.Valid(obj),done);flow.Add(c.NativeOn(obj,"IsLocatedOnBoard",found));flow.Unless(found,done);saved=obj;
  }
  Sequence(delay.children,true);saved=null;flow.Label(done,new EX_Nothing());
 }
 foreach(var rule in rules){
 var label="R"+(++i);
 var event16=rule.@event;
 var stop16=label+"done";
 if(callback=="OnAfterExtraKreditSlotGain"){
  KismetExpression negative25=c.Local(fn,"isNegativeGain");
  flow.Unless(event16=="loseSlot25"?negative25:c.Math("Not_PreBool",negative25),stop16);
 }else if(event16!=callback){
  var active=c.Variable("IsWitness"+i,"Bool",fn);
  if(unit){flow.Add(c.Native("IsLocatedOnBoard",active));flow.Unless(active,stop16);}
  flow.Unless(c.Valid(subject),stop16);
  if(event16.StartsWith("hq")){
   var isHQ=c.Variable("WitnessHQ"+i,"Bool",fn);flow.Add(c.NativeOn(subject,"IsLocation",isHQ));flow.Unless(isHQ,stop16);
   if(event16=="hqGain16")flow.Unless(c.Math("Greater_IntInt",c.Local(fn,"defenseGained"),Int(0)),stop16);
  }else if(event16.StartsWith("enter16_"))flow.Unless(c.Math("EqualEqual_ByteByte",c.Local(fn,"method"),c.Byte(byte.Parse(event16[8..]))),stop16);
  else if(event16 is "leftPlay16" or "rightPlay16" or "edgePlay16"){
   var l=c.Variable("PlayedLeft"+i,"Bool",fn);var r=c.Variable("PlayedRight"+i,"Bool",fn);
   flow.Add(c.CardFunctions("WasLeftMostCardWhenPlayedFromHand",subject,l),c.CardFunctions("WasRightMostCardWhenPlayedFromHand",subject,r));
   flow.Unless(event16=="leftPlay16"?l:event16=="rightPlay16"?r:c.Math("BooleanOR",l,r),stop16);
  }else flow.Unless(c.Local(fn,event16 switch{"combatDeath16"=>"destroyedInCombat","fightDeath16"=>"destroyedInFight","combatDeal16"=>"isCombatDamage","attackHit16"=>"fromAttack",_=>throw new InvalidDataException("未知事件")}),stop16);
 }else if(ev.unit&&rules.Any(r=>r.@event.StartsWith("hq")&&r.@event.EndsWith("16"))){
  flow.Unless(c.Valid(subject),stop16);flow.Unless(c.UnitType(subject),stop16);
 }

 if(callback=="OnOtherCardBecomingVeteran"&&unit){
  var onBoard=c.Variable("Witness"+i,"Bool",fn);flow.Add(c.Native("IsLocatedOnBoard",onBoard));flow.Unless(onBoard,label+"done");
 }
 var cond=rule.test;var seq=rule.actions;var alt=rule.otherwise;
 if(rule.team is "ally" or "enemy"){
  KismetExpression actual;
  if(ev.cat=="回合"){
   var turnSide=c.Variable("ActiveSide","Byte",fn);
   flow.Add(c.CardFunctions("GetPlayingSide",turnSide));actual=turnSide;
  }else if(!string.IsNullOrEmpty(ev.side))actual=c.Local(fn,ev.side);
  else{flow.Unless(c.Valid(subject),label+"done");actual=c.ValueOn(subject,"side");}
  flow.Unless(c.Math("EqualEqual_ByteByte",actual,Side(rule.team=="enemy")),label+"done");
 }
 string text="";
 if(cond!=null){
  onceTurn=null;onceKey="Factory8_Once_"+Array.IndexOf(spec.rules,rule);checkExit13=label+"done";
  var test=Test(cond);
  flow.Unless(test.code,label+"else");
  if(cond.kind=="pay")flow.Add(c.CardFunctions("ChangeKreditsBySide",side,Int(-cond.n),id));
  if(onceTurn!=null)flow.Add(c.CardFunctions("JSON_SetInt",c.Self(),Text(onceKey),onceTurn,c.Variable("OnceResult"+(++i),"Bool",fn)),c.CardFunctions("PersistCustomFields",id,Flag(false)));
  text="若"+test.words+"，"+Sequence(seq);
  flow.Jump(label+"done");flow.Label(label+"else",new EX_Nothing());
  if(alt.Length>0)text+="。否则，"+Sequence(alt);

 }else text=Sequence(seq);
 flow.Label(label+"done",new EX_Nothing());
 if(text!="")texts.Add((rule.team=="ally"?"友方":rule.team=="enemy"?"敌方":"")+(order&&event16=="OnPlayedFromHand"?"打出时":library.events[event16].text)+"："+text+"。");
 }
 if(death)foreach(var grant in grants){
  var mark="after"+grant.field;
  if(nativeMark)flow.Unless(c.Math("EqualEqual_NameName",c.Member("customName2"),c.Key("FactoryDeathActive")),mark);
  else{
  var enabled=c.Variable(grant.field,"Bool",fn);
  flow.Add(c.CardFunctions("JSON_GetBool",c.Self(),Text(grant.field),enabled,c.Variable(mark,"Bool",fn)));
  flow.Unless(enabled,mark);
  }
  Sequence(grant.actions);flow.Label(mark,new EX_Nothing());
 }

 if(callback=="OnHandTargetSelected"){
  if(pick.op=="twice"){
   var found=c.Variable("Already","Bool",fn);var val=c.Variable("Phase","Bool",fn);
   flow.Add(c.CardFunctions("JSON_GetBool",actor,Text("TenChosen"),val,found));
   flow.Unless(c.Math("Not_PreBool",found),"return");
   flow.Add(c.CardFunctions("JSON_SetBool",actor,Text("TenChosen"),Flag(true),found),c.CardFunctions("PersistCustomFields",id,Flag(false)),c.CardFunctions("AddToTriggerQueue",actor));
  }else{
  var chosen=c.Variable("Chosen","Object",fn);
  flow.Add(c.CardFunctions("GetCardFromID",c.Local(fn,"handTargetCardID"),chosen));
  flow.Unless(c.Valid(chosen),"return");subject=chosen;
  Sequence(pick.children,true);}
 }
 flow.Finish();c.ReplaceFunction(fn,flow);
 return string.Concat(texts);
}
string ValueText(string t)=>t switch{"saved.op"=>"记录对象行动费","saved.atk"=>"记录对象攻击","saved.hp"=>"记录对象防御","saved.cost"=>"记录对象费用","item.op"=>"当前行动费","item.atk"=>"当前攻击","item.hp"=>"当前防御","item.cost"=>"当前费用",_=>catalog.metrics.ContainsKey(t)?catalog.metrics[t].text:t};
string FilterText(Block b)=>(b.nation switch{"any"=>"","Soviet"=>"苏联","Japan"=>"日本","Britain"=>"英国","Germany"=>"德国","USA"=>"美国","France"=>"法国","Italy"=>"意大利","Finland"=>"芬兰","Poland"=>"波兰","Anzac"=>"澳新",_=>b.nation})+(b.filter switch{"all"=>"牌","unit"=>"单位","infantry"=>"步兵","tank"=>"坦克","fighter"=>"战斗机","bomber"=>"轰炸机","artillery"=>"火炮","air"=>"空军","order"=>"指令","weather"=>"天气牌",_=>""})+(b.threshold<99?"（费用≤"+b.threshold+"）":"");
if(gate15!=null){Emit("CanPlayFromHand");c.RegisterScriptImports("CanPlayFromHand");}
if(light15!=null){Emit("ShouldHighlightInHand");c.RegisterScriptImports("ShouldHighlightInHand");}
var description=string.Concat(callbacks.Select(Emit));
if(price!=null)description+="友方"+(price.zone=="both"?"手牌和牌库":price.zone=="deck"?"牌库":"手牌")+"中的"+FilterText(price)+"费用"+price.n.ToString("+0;-0")+"。";
if(adjust3!=null)description+="结算伤害增减。";
if(limit!=null)description+="友方"+FilterText(limit)+"受到的对战伤害最多为"+limit.n+"。";
if(modifier14!=null)description+=modifierText14;
if(power!=null)description+="指挥点槽不超过"+power.threshold+"时，自身造成"+power.n+"倍伤害。";
if(aura!=null){
 string group=aura.target switch{"self"=>"自身","allies"=>"友方","friends"=>"其他友方","enemies"=>"敌方",_=>"双方"};
 string kind=aura.filter switch{"infantry"=>"步兵","tank"=>"坦克","fighter"=>"战斗机","bomber"=>"轰炸机","artillery"=>"火炮","air"=>"空军",_=>"单位"};
 description="光环："+auraWords17+group+(aura.threshold>0?"防御≥"+aura.threshold+"的":"")+kind+(aura.atk!=0?" 攻击"+aura.atk.ToString("+0;-0"):"")+(aura.opcost!=0?" 行动费"+aura.opcost.ToString("+0;-0"):"")+"。"+description;
}
if(pick?.op=="selectHand"&&pick.test!=null){Emit("IsValidHandTarget");c.RegisterScriptImports("IsValidHandTarget");}
if(pick!=null){Emit("OnHandTargetSelected");c.RegisterScriptImports("OnHandTargetSelected");}
if(order)description=description.Replace("部署指定单位","指定单位");
if(!string.IsNullOrWhiteSpace(spec.intro))description=spec.intro;
if(counter&&string.IsNullOrWhiteSpace(spec.intro))description="反制："+description;
var raw=asset.Exports.OfType<RawExport>().Single(x=>x.ObjectName.ToString().StartsWith("Default__"));
byte[] ReplaceText(byte[] data,string key,string s){
 var marker=Encoding.ASCII.GetBytes("card_unit_mod_kamikaze_06_card."+key+"\0");
 var pos=data.AsSpan().IndexOf(marker);if(pos<0)throw new InvalidDataException(key);
 pos+=marker.Length; int n=-BitConverter.ToInt32(data,pos);
 if(n<=0||n>128||BitConverter.ToInt16(data,pos+4+2*n-2)!=0)throw new InvalidDataException("FString");
 return [..data[..pos],..BitConverter.GetBytes(-1-s.Length),..Encoding.Unicode.GetBytes(s+"\0"),..data[(pos+4+n*2)..]];
}
foreach(var (pos,num) in new[]{(121,spec.atk),(125,spec.hp),(134,spec.cost)}){
 if(BitConverter.ToInt32(raw.Data,pos)!=4 || num<(pos==125?1:0) || num>99)throw new InvalidDataException("stat");
 BitConverter.GetBytes(num).CopyTo(raw.Data,pos);
}
raw.Data[120]=type;raw.Data[133]=faction;
BitConverter.GetBytes(spec.operation).CopyTo(raw.Data,295);
BitConverter.GetBytes(spec.kind is "artillery" or "bomber" or "fighter"?2:1).CopyTo(raw.Data,129);
raw.Data=c.Defaults(raw.Data,registered,unit?spec.traits:spec.traits.Where(t=>t.StartsWith("hasIntel")||CardPatch.Subtypes17.Contains(t)).ToArray(),unit&&spec.rules.Any(r=>r.@event=="OnPlayedFromHand"),grants.Count>0||spec.rules.Any(r=>r.@event=="OnDestroyed"),unit?spec.armor:0,manual||pincer15,pair!=null,unit,counter&&spec.rules[0].@event=="OnOtherCardPlayedFromHand",weather18>0||pick?.op=="forecast"?"ability.forecast":pick?.op is "develop" or "directed" or "discover15" or "fixed16" or "twice"?"ability.develop":null,labels);
raw.Data=ReplaceText(ReplaceText(raw.Data,"title",spec.title),"Text",description);
var rawName=Encoding.ASCII.GetBytes(old);
for(int i=0;i<=raw.Data.Length-rawName.Length;i++)
 if(raw.Data.AsSpan(i,rawName.Length).SequenceEqual(rawName))Encoding.ASCII.GetBytes(fresh).CopyTo(raw.Data,i);
for(int i=0;i<asset.GetNameMapIndexList().Count;i++){
 var orig=asset.GetNameReference(i).ToString();
 if(!orig.Contains(old))continue;
 var changed=orig.Contains("t_"+old+"_56c21821044d")?(orig.StartsWith("/")?artPath:art):orig.Replace(old,fresh);
 asset.SetNameReference(i,new FString(changed));
}
// The common template stores attack as a soft class path and destruction as a
// Niagara import. Keep both pairs of FName indices stable for the cooked CDO.
if(unit && spec.kind!="infantry"){
 var (attack,explosion)=spec.kind switch{
  "tank"=>("Tanks/BP_AttackTank","Armour"),
  "artillery"=>("BP_AttackArtillery","Armour"),
  "fighter"=>("BP_AttackFighter","Aircraft"),
  "bomber"=>("BP_AttackBomber","Aircraft"),
  _=>throw new InvalidDataException("未知单位动画类型")
 };
 void ReplaceVisualName(string from,string to){
  var names=asset.GetNameMapIndexList();
  int index=Enumerable.Range(0,names.Count).Single(i=>names[i].ToString()==from);
  asset.SetNameReference(index,new FString(to));
 }
 ReplaceVisualName("/Game/Blueprints/Effects/Infantry/BP_AttackInfantry","/Game/Blueprints/Effects/"+attack);
 ReplaceVisualName("BP_AttackInfantry_C",attack.Split('/').Last()+"_C");
 ReplaceVisualName("/Game/Effects/Niagara/NS_ExplosionInfantryM","/Game/Effects/Niagara/NS_Explosion"+explosion+"M");
 ReplaceVisualName("NS_ExplosionInfantryM","NS_Explosion"+explosion+"M");
}
asset.FolderName=new FString("/Game/Blueprints/Cards/Japan/CovertOp/units/"+fresh);
c.RegisterScriptImports(callbacks);
c.Validate();
Directory.CreateDirectory(Path.GetDirectoryName(dest));
asset.Write(dest);
var check=new CardPatch(Read(dest));check.Validate();
if(!check.Asset.Exports.OfType<RawExport>().Single(x=>x.ObjectName.ToString().StartsWith("Default__")).Data.SequenceEqual(raw.Data))throw new InvalidDataException("卡面回读不一致");
Console.WriteLine(spec.title+" "+description.Replace("\r"," ").Replace("\n"," "));
foreach(string fn in (pick==null?callbacks.AsEnumerable():callbacks.Append("OnHandTargetSelected")).Concat(pick?.op=="selectHand"&&pick.test!=null?new[]{"IsValidHandTarget"}:System.Array.Empty<string>()).Concat(pair==null?System.Array.Empty<string>():DualFns)){
 var f=check.Function(fn);
 var calls=new List<string>();
 uint offset=0;
 foreach(var e in f.ScriptBytecode)e.Visit(check.Asset,ref offset,(v,_)=>{
 if(v is EX_JumpIfNot j)calls.Add("IF_FALSE @"+j.CodeOffset);
 if(v is EX_LocalVirtualFunction call)calls.Add(call.VirtualFunctionName.ToString()+"("+string.Join(",",call.Parameters.OfType<EX_IntConst>().Select(x=>x.Value))+")");
 if(v is EX_FinalFunction direct)calls.Add(check.Asset.Imports[-direct.StackNode.Index-1].ObjectName.ToString());
 });
 Console.WriteLine(fn+" = "+string.Join(" -> ",calls));
}
}
foreach(var table in new[]{"DT_CardImages","deckCodeIDsTable2"}){
 string rel="kards/Content/Structs/"+table+".uasset";
 var a=Read("inputs/"+rel);
 var rows=a.Exports.OfType<DataTableExport>().Single().Table.Data;
 var donor=rows.Single(x=>x.Name.ToString()==old);
foreach(var spec in plans){
 var fresh=spec.name;
bool order=spec.kind=="order",counter=spec.kind=="gotcha",unit=!order&&!counter;
byte type=spec.kind switch{"infantry"=>6,"tank"=>3,"fighter"=>4,"bomber"=>5,"artillery"=>7,"order"=>2,"gotcha"=>11,_=>throw new InvalidDataException("类型")};
byte faction=spec.nation switch{"Germany"=>1,"Britain"=>2,"Japan"=>3,"Soviet"=>4,"USA"=>5,"France"=>6,"Italy"=>7,"Poland"=>8,"Finland"=>9,"Anzac"=>10,"Neutral"=>12,_=>throw new InvalidDataException("阵营")};
if(spec.operation is <0 or >9||spec.intro.Length>240)throw new InvalidDataException("卡牌属性超限");
if(order&&(!spec.rules.Any(r=>r.@event=="OnPlayedFromHand")||spec.rules.Any(r=>r.@event is not ("OnFrontlineOwnershipChange" or "OnOtherCardOperationKreditsSpent" or "OnAfterOtherCardChangeAttack" or "OnPlayedFromHand" or "hqHit16" or "hqGain16" or "hqSet16" or "OnAfterOtherCardDefenseIsSet" or "OnCardSpawnedInHand" or "OnCounterMeasureTriggered" or "OnIntelTriggered" or "enter16_1" or "enter16_6" or "OnCardDrawnFromDeck" or "OnOtherCardPlayedFromHand" or "OnOtherCardEnterPlay" or "OnOtherCardAttacks" or "OnAfterOtherCardAttacks" or "OnOtherCardDestroyed" or "OnOtherCardSuppressed" or "OnOtherUnitUnpinned" or "OnOtherCardLoseSmokescreen" or "OnOtherCardLeaveBoardOrOwner" or "OnOtherCardReceiveDamage" or "OnOtherCardDealDamage" or "OnEndOfTurn" or "OnStartOfTurn" or "OnOtherCardDrawnFromDeck" or "OnOtherCardSpawnedInHand" or "OnOtherCardDiscarded" or "OnOtherCardSurvivedCombat" or "OnOtherCovertCardPlayedFromHand" or "OnOtherCovertCardSpawned" or "OnSuccesfulDiscard" or "OnOtherCardMoveToFrontline" or "OnAfterOtherCardLeaveBoardOrOwner" or "OnOtherCardLocationMoved" or "OnCardReset" or "OnBeforeStartOfTurn" or "OnOtherCardAbilitiesChanged" or "OnAfterOtherCardGainDefense" or "OnOtherCardFullyRepaired"))))throw new InvalidDataException("指令需要打出时效果，附加时机请使用指令可用的事件");
if(counter&&(spec.rules.Length!=1||spec.rules[0].@event is not ("OnOtherCardPlayedFromHand" or "OnAfterOtherCardAttacks" or "OnEndOfTurn" or "OnOtherCardMoveToFrontline" or "OnOtherCardAttacks" or "OnBeforeOtherCardDeploymentTrigger" or "OnOtherCardDrawnFromDeck" or "OnFrontlineOwnershipChange" or "OnOtherCardDestroyed" or "hqHit16")||spec.rules[0].team!=(spec.rules[0].@event is "OnOtherCardDestroyed" or "hqHit16"?"ally":"enemy")))throw new InvalidDataException("反制需一个支持的触发时机，消灭或总部受伤事件选友方，其他选敌方");var art="t_"+fresh;var artPath="/Game/Assets/Textures/DIY/Images/Japan/"+art;
 if(rows.Any(x=>x.Name.ToString()==fresh))throw new Exception("collision");
 var row=a.DeserializeJsonObject<StructPropertyData>(a.SerializeJsonObject(donor));
 row.Name=new FName(a,fresh);
 if(table=="DT_CardImages"){
   foreach(var field in row.Value.OfType<SoftObjectPropertyData>()){
    var prev=field.Value;
    bool pic=field.Name.ToString()=="CardImage";
    field.Value=new FSoftObjectPath(new FTopLevelAssetPath(new FName(a,pic?artPath:prev.AssetPath.PackageName.ToString()),new FName(a,pic?art:prev.AssetPath.AssetName.ToString())),prev.SubPathString);
   }
 }else{
   foreach(var prop in row.Value.OfType<StrPropertyData>()){
    if(prop.Name.ToString()=="deck_code_id")prop.Value=new FString(spec.code);
    if(prop.Name.ToString()=="card")prop.Value=new FString(fresh);
   }
   row.Value.OfType<IntPropertyData>().Single(x=>x.Name.ToString().ToLowerInvariant()=="id").Value=spec.id;
 }
 rows.Add(row);
 }
 string file=Path.Combine(args[1],rel);
 Directory.CreateDirectory(Path.GetDirectoryName(file));
 a.Write(file);
 var again=Read(file);
 var all=again.Exports.OfType<DataTableExport>().Single().Table.Data;
 if(all.Count!=rows.Count || plans.Any(z=>all.Count(x=>x.Name.ToString()==z.name)!=1))throw new Exception("row");
 foreach(var x in rows)if(a.SerializeJsonObject(x)!=again.SerializeJsonObject(all[rows.IndexOf(x)]))throw new Exception("row diff "+x.Name);
 Console.WriteLine(table+" rows verified "+all.Count);
}
record Pool(string text,string[] names,string tag,bool @fixed);
record Catalog(Dictionary<string,Predicate13> predicates13,Dictionary<string,string> bestow,Dictionary<string,Pool> pools,string[] amounts,Dictionary<string,Op> ops, Dictionary<string,MetricDef> metrics);
record Op(string text,string fn,string[] args,bool unit,bool enemy,string where,string tag);
record Predicate13(string fn,string text,string tag);
record MetricDef(string text,string fn,string kind,bool enemy);
record Block(Condition test,string op,int n,Block[] children,string target,Block[] alternate,int[] pool,bool random,string slot,string preset,string amount,string[] subset,string left,string right,string relation,string trigger,string filter,int threshold,int atk,int opcost,string zone,string nation,string asset,Num14 num14);
record Num14(string kind,int n,string role,string slot,string metric,string attr,Num14 x,Num14 y,Condition filter);
record Condition(string left,string op,int n,string right,string kind,Condition a,Condition b,string slot,string attr,Num14 x,Num14 y);
record Plan(string name,int id,string code,int cost,int atk,int hp,string title,Rule[] rules,string[] traits,int armor,string kind,string nation,string intro,int operation);
record Rule(string @event,string team,Condition test,Block[] actions,Block[] otherwise);
record EventDef(string text,string obj,string reg,string side,string other,string cat,bool unit,string source);
record Library(Dictionary<string,EventDef> events,Dictionary<string,string> traits,Dictionary<string,string> targets);
