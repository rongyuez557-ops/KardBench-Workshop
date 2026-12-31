'use strict';
// KardScript 1–3. Parse a closed grammar into the same rules used by importCard.
const KardScript=(()=>{
 const aliases={Played:'OnPlayedFromHand',Death:'OnDestroyed',Enter:'OnOtherCardEnterPlay',Advance:'OnOtherCardMoveToFrontline',Start:'OnStartOfTurn',End:'OnEndOfTurn',Destroyed:'OnOtherCardDestroyed',Attack:'OnOtherCardAttacks'};
 const binary={'+':'plus14','-':'minus14','*':'times14','/':'div14','%':'mod14'};
 const ops1={attack:'attack',defense:'defense',damage:'hitUnit',setAttack:'setAtk',setDefense:'setHp',loseAttack:'minusAtk',loseDefense:'minusHp'};
 const simple={unGuard:'RemoveGuard',shock:'GiveShock',returnHand:'return',promote:'veteran',kill:'kill',pin:'pin',suppress:'suppress',retreat:'retreat',keyword:'GiveRandomCombatKeyword',guard:'GiveGuard',blitz:'GiveBlitz'};
 const bySide={draw:'draw',hqDamage:'damageSelf',heal:'heal',credit:'credit'};
 const own=(o,k)=>Object.hasOwn(o,k);
 function parse(src,{events,refs,metrics}){
  if(src.length>16000)throw Error('脚本超过 16000 字符');
  const tokens=[];
  for(const [i,line] of src.split('\n').entries()){
   const re=/\s+|\/\/.*|#[^\n]*|"[^"\n]*"|[A-Za-z_]\w*|\d+|==|!=|>=|<=|&&|\|\||\+=|./gu;
   for(const m of line.matchAll(re)){
    if(/^(\s|\/\/|#)/.test(m[0]))continue;
    tokens.push({s:m[0],line:i+1,col:m.index+1});
   }
  }
  if(tokens.length>1800)throw Error('脚本过长，请拆分规则');
  let pos=0,vars,depth=0,actions=0,scope,evt,hasPick;
  const peek=()=>tokens[pos]?.s??'';
  function error(msg,t=tokens[pos]||tokens.at(-1)){throw Error('第 '+(t?.line||1)+' 行，第 '+(t?.col||1)+' 列 · '+msg)}
  function next(){if(!peek())error('脚本意外结束');return tokens[pos++].s}
  function eat(s){if(peek()===s){pos++;return true}return false}
  function need(s){if(!eat(s))error('需要 '+s+'，读到 '+(peek()||'末尾'))}
  function one(a){if(!a.includes(peek()))error('请选择 '+a.join(' / '));return next()}
  function num(max=999,min=0){if(!/^\d+$/.test(peek())||+peek()>max||+peek()<min)error('需要 '+min+' 到 '+max+' 的整数');return +next()}
  const slot=()=>one([...'ABCDEFGH']),side=()=>one(['ally','enemy']),comma=()=>need(',');
  function asset(){
   if(!peek().startsWith('"'))error('需要双引号中的牌名或资产编号');
   const name=next().slice(1,-1),keys=Object.keys(refs).filter(k=>k===name||refs[k].title===name);
   if(keys.length!==1)error('牌名不存在或重名，请使用唯一资产编号 '+name,tokens[pos-1]);
   return keys[0]
  }
  function role(){
   const r=one(['self','event','other','picked','item','saved']);
   if(r==='event'&&!events[evt].obj||r==='other'&&!events[evt].other||r==='picked'&&!hasPick||['item','saved'].includes(r)&&!scope.has(r))error('当前范围不能引用 '+r,tokens[pos-1]);
   return r
  }
  function expr(min=0){
   let x;
   if(eat('(')){x=expr();need(')')}
   else if(/^\d+$/.test(peek()))x={kind:'literal14',n:num()};
   else if(vars.has(peek()))x={kind:'n19_var',slot:vars.get(next())};
   else if(eat('size')){need('(');x={kind:'n15_size',slot:slot()};need(')')}
   else if(eat('memory')){need('(');x={kind:'mem14',role:'self',slot:slot()};need(')')}
   else if(eat('stat')){need('(');const r=role();comma();x={kind:'stat14',role:r,attr:one(['atk','hp','cost','op'])};need(')')}
   else if(eat('metric')){need('(');if(!own(metrics,peek()))error('未知数值指标');x={kind:'metric14',metric:next()};need(')')}
   else if(eat('armor')){need('(');x={kind:'ks3_armor',role:role()};need(')')}
   else if(eat('spent'))x={kind:'ks3_spent'};
   else if(eat('dealt'))x={kind:evt==='Modify14'?'eventDamage14':'n16_damage'};
   else if(eat('result'))x={kind:'result14'};
   else error('需要数字、算式或已声明的变量，读到 '+peek());
   while(own(binary,peek())){
    const p=['+','-'].includes(peek())?1:2;if(p<min)break;
    const op=next(),y=expr(p+1);
    if(['/','%'].includes(op)&&y.n===0)error('除数不能为零');
    x={kind:binary[op],x,y}
   }
   return x
  }
  function isGroup(){
   let level=0;
   for(let j=pos;j<tokens.length;j++){
    const s=tokens[j].s;
    if(s==='(')level++;
    if(s===')'&&!--level)return !['+','-','*','/','%','==','!=','>','<','>=','<='].includes(tokens[j+1]?.s)
   }
   return true
  }
  function condition(min=0){
   let a;
   if(eat('!'))a={kind:'not',a:condition(3)};
   else if(peek()==='('&&isGroup()){next();a=condition();need(')')}
   else if(eat('alsoDestroyed'))a={kind:'ks3_death',left:''};
   else if(eat('combatHit'))a={kind:'ks3_combat',left:''};
   else if(eat('ourTurn'))a={kind:'turn',left:'ally'};
   else if(eat('redirected'))a={kind:'p16_redirect'};
   else if(eat('combat'))a={kind:'p14_fromAttack'};
   else if(eat('defending'))a={kind:'p14_retaliation'};
   else if(eat('flag')){need('(');a={kind:'p14_mark',left:'self',slot:slot()};need(')')}
   else if(['inHand','isUnit','friendly'].includes(peek())){const kind=next();need('(');a={kind,left:role()};need(')')}
   else if(eat('onBoard')){need('(');a={kind:'onBoard',left:role()};need(')')}
   else if(eat('is')){
    need('(');const left=role();comma();
    if(peek().startsWith('"')){
     const name=next().slice(1,-1),keys=Object.keys(refs).filter(k=>k===name||refs[k].title===name);
     if(keys.length!==1)error('牌名不存在或重名，请使用唯一资产编号 '+name,tokens[pos-1]);
     a={kind:'p14_name',left,right:keys[0]}
    }else if(['targets','bond','mobilized','salvaged','elite','suppressed','seen'].includes(peek()))a={kind:'ks3_'+next(),left};
    else if(['rain','storm'].includes(peek()))a={kind:'tag14_'+next(),left};
    else a={kind:'is13_'+one(['ambush','noRetreat','counter','hq','veteran','promote','tank','infantry','arty','air','ground','fighter','bomber','damaged','pinned','guard','blitz','order']),left};
    need(')')
   }else if(['same','sameSide','sameName'].includes(peek())){
    const kind='p14_'+next();need('(');const left=role();comma();a={kind,left,right:role()};need(')')
   }else{
    const x=expr(),op=one(['==','!=','>','<','>=','<=']);
    a={kind:'p14_math',op:op==='=='?'=':op,x,y:expr()}
   }
   while(['&&','||'].includes(peek())){
    const p=peek()==='&&'?2:1;if(p<min)break;
    next();a={kind:p===2?'and':'or',a,b:condition(p+1)}
   }
   return a
  }
  function body(extra){
   need('{');if(++depth>6)error('最多嵌套五层');
   const old=scope,prior=vars;scope=new Set(scope);vars=new Map(vars);if(extra)scope.add(extra);
   const list=[];
   while(!eat('}')){
    if(!peek())error('缺少右花括号 }');
    if(++actions>100)error('最多 100 条语句');
    list.push(statement());eat(';')
   }
   if(!list.length)error('事件或分支不能为空');
   scope=old;vars=prior;depth--;return list
  }
  function amount(op,target){
   const x=expr();
   return x.kind==='literal14'&&x.n<=99?{op,target,n:x.n}:{op,target,n:1,amount:'expr14',num14:x}
  }
  function statement(){
   const t=tokens[pos],k=next();
   if(k==='let'||vars.has(k)){
    const name=k==='let'?next():k;
    if(k==='let'&&(!/^[a-z]\w*$/.test(name)||vars.has(name)||own(ops1,name)||own(simple,name)||own(bySide,name)||['turnHistory','combat','ourTurn','combatHit','alsoDestroyed','redirected','defending','armor','echo','block','spawn','randomDamage','inHand','isUnit','friendly','roll','discover','copyHand','copyBoard','hitAll','blockDraw','interrupt','cancelOrder','gainSlot','loseSlot','spent','dealt','addHand','scanHand','randomHand','while','until','size','clear','push','unique','remove','list','onBoard','history','select','after','each','random','sample','destroyAll','store','resolve','mark','remember','increase','if','let','repeat','else','result','stat','metric','memory','is','flag','same','sameSide','sameName'].includes(name)||vars.size>=8))error('变量名需小写字母开头且唯一，最多 8 个',t);
    const op=k!=='let'&&eat('+=')?'add19':'set19';if(op==='set19')need('=');
    const num14=expr();if(k==='let')vars.set(name,'ABCDEFGH'[vars.size]);
    return {op,slot:vars.get(name),num14}
   }
   if(k==='if'){const test=condition(),children=body();return {op:'if13',test,children,alternate:eat('else')?body():[]}}
   if(k==='repeat'){const n=expr();if(n.n>12)error('重复上限为 12 次',t);return n.kind==='literal14'&&n.n>0&&n.n<=12?{op:'repeat13',n:n.n,children:body()}:{op:'repeatBy14',num14:n,children:body()}}
   if(k==='while'||k==='until'){
    need('(');const test=condition();comma();const n=num(32,1);need(')');
    return {op:k+'19',test,num14:{kind:'literal14',n},children:body()}
   }
   if(k==='turnHistory')return {op:'thisTurn15',children:body('item')};
   if(k==='history')return {op:'battle15',children:body('item')};
   need('(');let a,extra,block=false;
   if(k==='randomDamage'){const target=side()==='ally'?'anyAlly14':'anyEnemy14';comma();a=amount('hitUnit',target)}
   else if(k==='echo'||k==='block')a={op:k+'3'};
   else if(k==='spawn'){const left=side();comma();a={op:'spawn16',left,asset:asset(),zone:'board',right:'plain'}}
   else if(own(ops1,k)){const r=role();comma();a=amount(ops1[k],r)}
   else if(own(simple,k))a={op:simple[k],target:role()};
   else if(own(bySide,k)){const s=side();comma();a=amount(bySide[k],s+'Side')}
   else if(k==='select'){
    if(evt!=='OnPlayedFromHand'||depth!==1||hasPick)error('选择目标只能在打出时外层使用一次',t);
    a={op:'gate15',left:one(['ally','enemy','any']),right:'unit'};hasPick=true;
    if(peek()===','&&tokens[pos+1]?.s==='either'){comma();next();a.right='either'}
    if(eat(','))a.test=condition()
   }else if(k==='remember'||k==='increase'){
    const s=slot();comma();a={op:k==='remember'?'replace15':'inc15',target:'self',slot:s,num14:expr()}
   }else if(k==='mark'){const s=slot();comma();a={op:'flag14',target:'self',slot:s,right:one(['on','off'])}}
   else if(k==='clear')a={op:'clear15',slot:slot()};
   else if(k==='list'){a={op:'loop15',slot:slot()};extra='item';block=true}
   else if(['push','unique','remove'].includes(k)){const s=slot();comma();a={op:k+'15',slot:s,target:role()}}
   else if(k==='roll'){a={op:'roll13',threshold:num(99)};comma();a.n=num(99);block=true}
   else if(k==='interrupt'||k==='cancelOrder')a={op:k==='interrupt'?'interrupt3':'cancel3'};
   else if(k==='blockDraw'){a={op:'lock15_0',left:side()};comma();a.n=num(99,1)}
   else if(k==='gainSlot'||k==='loseSlot')a={op:k==='gainSlot'?'slot':'loseOne',target:side()+'Side',n:1};
   else if(k==='addHand'){const left=side();comma();a={op:'ref',asset:asset(),left,zone:'hand'}}
   else if(k==='copyHand'||k==='copyBoard'){const target=role();comma();a={op:k==='copyHand'?'copyHand15':'copyBoard15',target,left:side()}}
   else if(k==='hitAll'){const left=side();comma();a={op:'area15_hit',left,zone:'both',right:'all',n:num(99,1)}}
   else if(k==='discover'){
    const subset=[asset()];comma();subset.push(asset());comma();subset.push(asset());
    a={op:'fixed16',subset,children:[]}
   }
   else if(['scanHand','randomHand'].includes(k)){
    a={op:k==='scanHand'?'each14':'random14',left:side(),zone:'hand',filter:'all',nation:'any',threshold:99};
    block=true;extra='item';
    if(eat(',')){const old=scope;scope=new Set(scope);scope.add('item');a.test=condition();scope=old}
   }
   else if(k==='store'){const s=slot();comma();a={op:'store19',target:'self',slot:s,left:role()}}
   else if(k==='resolve'){a={op:'resolve19',target:'self',slot:slot()};block=true;extra='saved'}
   else if(k==='after'){
    const trigger=one(['Start','End']);comma();const n=num(99,1);comma();
    const target=peek()==='none'?next():role();
    if(!['none','event','picked','self'].includes(target))error('延迟只能追踪自身、指定单位或事件对象',t);
    a={op:'later',trigger:aliases[trigger],target,n};block=true;if(target!=='none')extra='saved'
   }else if(['each','random','sample'].includes(k)){
    a={op:k+'14',left:side(),zone:'board',nation:'any',filter:'unit',threshold:99};
    if(k==='sample'){comma();a.n=num(99,1)}
    if(eat(','))a.filter=one(['unit','tank','infantry','air','fighter','bomber','artillery']);
    block=true;extra='item'
   }else if(k==='destroyAll'){a={op:'area15_countKill17',left:side(),zone:'board',right:'all'};block=true}
   else error('未知指令 '+k,t);
   need(')');if(k==='after'){
    const old=vars,oldScope=scope,oldPick=hasPick,oldEvent=evt;
    vars=new Map();scope=new Set();hasPick=false;evt=a.trigger;
    a.children=body(extra);
    vars=old;scope=oldScope;hasPick=oldPick;evt=oldEvent
   }else if(block)a.children=body(extra);
   return a
  }
  const rules=[];
  while(peek()){
   if(['adjust','modify','redirectAdjust'].includes(peek())){
    const action=next(),direct=action==='modify',post=action==='redirectAdjust';evt=direct?'Modify14':post?'OnOtherCardDealDamageAddDamageAfterCalc':'OnOtherCardDealDamageAddDamage';
    if(rules.some(r=>r.event===evt))error('同一伤害阶段请合并为一段');
    vars=new Map();scope=new Set();hasPick=false;
    const right=eat('late')?'late':'normal';
    if((direct||post)&&right==='late')error('自身伤害不支持末尾复算');
    need('if');const test=condition();need('{');const num14=expr();need('}');
    const a={op:direct?'damageFormula14':post?'afterAdjust3':'adjust3',test,num14};if(!direct&&!post)a.right=right;
    rules.push({event:evt,team:'',test:null,actions:[a],otherwise:[]});continue
   }
   need('on');const name=next();evt=own(aliases,name)?aliases[name]:name;
   if(!own(events,evt)||['OnOtherCardDealDamageAddDamageAfterCalc','OnOtherCardDealDamageAddDamage','Aura','Power','Price','Modify14','Limit'].includes(evt))error('没有可用事件 '+name,tokens[pos-1]);
   if(rules.some(r=>r.event===evt))error('同一事件请合并为一段');
   const def=events[evt],s=peek()==='{'?'':side();
   if(s&&(!(def.reg||def.side==='sideGaining')||evt==='OnStartOfGame'))error('这个事件不能指定阵营');
   vars=new Map();scope=new Set();hasPick=false;
   const list=body(),r={event:evt,team:s,test:null,actions:list,otherwise:[]};
   if(list.length===1&&list[0].op==='if13'){r.test=list[0].test;r.actions=list[0].children;r.otherwise=list[0].alternate}
   rules.push(r)
  }
  if(!rules.length)error('请先写 on Played { ... }');
  return rules
 }
 return {parse,aliases}
})();
if(typeof module!=='undefined')module.exports=KardScript;
