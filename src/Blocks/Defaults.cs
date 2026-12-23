using UAssetAPI.UnrealTypes;
using UAssetAPI.ExportTypes;
internal sealed partial class CardPatch {
 internal static readonly HashSet<string> Subtypes17=new(){"subtype.navy","subtype.rain","subtype.sunny","subtype.storm","subtype.spitfire","subtype.sherman","subtype.t34","subtype.commando","subtype.heavyWeather","subtype.mediumWeather","subtype.lightWeather","subtype.retribution","subtype.research"};
 internal byte[] Defaults(byte[] src,string[] listeners,string[] traits,bool deploy,bool death,int armor,bool manual,bool dual,bool unit,bool afterPlay,string ability,List<string> labels) {
  // UE5.6 Windows template only. Fragment indices include UberGraphFrame.
  var keywords=new Dictionary<string,int>{{"hasBlitz",41},{"hasAmbush",42},{"hasSmokescreen",45},{"hasMobilize",46},{"hasAlpine",47},{"hasFury",48},{"hasGuard",49},{"hasShock",50},{"hasSalvage",59},{"hasPincer",55},{"hasCovert",51}};
  var indices=new List<int>();int cursor=0,offset=0;
  while(true){
   var word=BitConverter.ToUInt16(src,offset);offset+=2;
   if((word&128)!=0)throw new InvalidDataException("Unexpected mask");
   cursor+=word&127;
   for(int j=0;j<(word>>9);j++)indices.Add(cursor++);
   if((word&256)!=0)break;
  }
  if(offset!=34||src[317]!=1||src[318]!=1||src[319]!=0||src[322]!=0)throw new InvalidDataException("CDO version");
  indices.RemoveAll(x=>x>=39&&x<=51);
  indices.Remove(52);
  if(!unit)indices.RemoveAll(x=>x is 5 or 7 or 8 or 15);
  if(manual)indices.Add(21);if(dual)indices.Add(22);
  var special=new List<byte>();
  var native25=traits.Where(t=>t is "cantBePinned" or "cantBeTargetedByEnemyOrder" or "cantAttack:location" or "CanMoveAndAttackInTheSameTurn" or "isAlsoTank" or "AlwaysSelectedAsRandom" or "cantAttack").ToArray();
  if(native25.Length!=0&&!unit)throw new InvalidDataException("单位特性不能用于指令或反制");
  if(afterPlay||native25.Length!=0){
   indices.Add(120);
   var name=Name(afterPlay?"gotchaAfterPlayFromHand":string.Join(";",native25));
   special.AddRange(BitConverter.GetBytes(Asset.GetNameMapIndexList().ToList().FindIndex(x=>x.ToString()==name.ToString())));special.AddRange(new byte[4]);
  }
  var flags=new SortedDictionary<int,byte[]>();
  if(deploy)flags[39]=[1];
  if(death)flags[40]=[1];
  if(armor>0)flags[43]=BitConverter.GetBytes(armor);
  if(traits.Distinct().Count()!=traits.Length||traits.Count(x=>x.StartsWith("hasIntel"))>1)throw new InvalidDataException("请去掉重复词条，情报只能选一个等级");
  foreach(var t in traits){
   if(native25.Contains(t)||t=="hasBond"||Subtypes17.Contains(t))continue;
   if(t is "hasIntel1" or "hasIntel2" or "hasIntel3")flags[56]=BitConverter.GetBytes(t[^1]-'0');
   else if(keywords.TryGetValue(t,out var n))flags[n]=[1];
   else throw new InvalidDataException("未知自带词条 "+t);
  }
  indices.AddRange(flags.Keys);
  var triggerBytes=new List<byte>();
  if(listeners.Length>0){
   indices.Add(32);triggerBytes.AddRange(BitConverter.GetBytes(listeners.Length));
   foreach(var n in listeners){
    var entry=Name("ERegisteredCardFunction::"+n);
    triggerBytes.AddRange(BitConverter.GetBytes(Asset.GetNameMapIndexList().ToList().FindIndex(x=>x.ToString()==entry.ToString())));triggerBytes.AddRange(new byte[4]);
   }
  }

  var tags=new List<byte>();
  var abilities=new List<string>();
  if(ability!=null)abilities.Add(ability);
  if(traits.Contains("hasBond"))abilities.Add("ability.bond");
  abilities.AddRange(traits.Where(Subtypes17.Contains));
  if(abilities.Count>0){
   indices.Add(1);tags.AddRange(BitConverter.GetBytes(abilities.Count));
   foreach(var text in abilities){
    var tag=Name(text);
    var index=Asset.GetNameMapIndexList().ToList().FindIndex(x=>x.ToString()==tag.ToString());
    if(index<0)throw new InvalidDataException("能力名缺失 "+text);
    tags.AddRange(BitConverter.GetBytes(index));tags.AddRange(new byte[4]);
   }
  }
  var options=new List<byte>();
  if(labels.Count>0){
   indices.Add(31);
   options.AddRange(BitConverter.GetBytes(labels.Count));
   foreach(var label in labels){
    var key=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(label)))[..32];
    options.AddRange(new byte[]{128,7,6,0,0,0,0,0,1,0,0,0,0,33,0,0,0});
    options.AddRange(System.Text.Encoding.ASCII.GetBytes(key+"\0"));
    options.AddRange(BitConverter.GetBytes(-label.Length-1));
    options.AddRange(System.Text.Encoding.Unicode.GetBytes(label+"\0"));
   }
  }
  var header=new List<byte>();cursor=0;
  foreach(int n in indices.Order()){
   if(n<cursor||n-cursor>127)throw new InvalidDataException("Fragment");
   header.AddRange(BitConverter.GetBytes((ushort)(512+n-cursor)));cursor=n+1;
  }
  header[^1]|=1;
  return [..header,..src[offset..36],..tags,..src[36..121],..(unit?src[121..133]:System.Array.Empty<byte>()),..src[133..295],..(unit?src[295..299]:System.Array.Empty<byte>()),src[299],..(manual?new byte[]{1}:System.Array.Empty<byte>()),..(dual?new byte[]{1}:System.Array.Empty<byte>()),..src[300..301],..options,..triggerBytes,..src[301..317],..flags.Values.SelectMany(x=>x),..src[347..396],..special,..src[396..]];
 }
}
