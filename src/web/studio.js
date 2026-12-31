'use strict';
const $=id=>document.getElementById(id), B=Blockly, clone=structuredClone;
const sides={any:'任意单位',ally:'友军',enemy:'敌军'},relations={any:'不限阵营',same:'同阵营',opposite:'不同阵营'},scopes={self:'仅自身',friends:'其他友方',allies:'友方',enemies:'敌方',everyone:'双方'},filters={all:'全部单位',air:'空军',infantry:'步兵',tank:'坦克',fighter:'战斗机',bomber:'轰炸机',artillery:'火炮'};
let bestow,pools,amounts,ws,idx=22,deck,defaults,layouts,ops,metrics,ev,traits,targets,functions,loaded=false,dirty=false,busy=false,category='事件',view,issue='',timer;
let lookup13={};
const colors={'变量':'#af4b16','循环':'#9a5a00','对象':'#246a86','限制':'#b25136','能力':'#704bb6','限定':'#8852ac','列表':'#0c7782','算式':'#245fbe','筛选':'#086e9f','本期新增':'#0b7665','群体':'#6350a8','新增时机':'#d78518','战场':'#b44c42','数值':'#186bbc','牌区':'#7954ab','蓝图':'#3355b4','战术':'#116b67','选择':'#086e9f','选中后':'#147f83','记忆':'#7341bd','事件':'#e99b12','条件':'#ec8121','手牌':'#4278e5','临时属性':'#8851c4','单位':'#596cd9','总部':'#de5168','资源':'#16a582','授予词条':'#8657db','移除词条':'#b54eb6','造牌':'#168eb3','触发':'#dc547f'};
const team={ally:'我方',enemy:'敌方',any:'任意一方'};
const values=o=>Object.entries(o).map(([k,v])=>[v.text||v,k]);
const dd=o=>new B.FieldDropdown(values(o));
const field=(b,k)=>b.getFieldValue(k);
const put=(b,k,v)=>{if(b.getField(k)&&v!=null)b.setFieldValue(v,k)};
const kinds=[];
const cardTypes={infantry:'步兵',tank:'坦克',fighter:'战斗机',bomber:'轰炸机',artillery:'火炮',order:'指令',gotcha:'反制'};
const nations={Japan:'日本',USA:'美国',Britain:'英国',Germany:'德国',Soviet:'苏联',France:'法国',Italy:'意大利',Poland:'波兰',Finland:'芬兰',Anzac:'澳新'};
const cardNations24={...nations,Neutral:'中立（衍生牌）'};
const counterEvents=['hqHit16','OnOtherCardAttacks','OnBeforeOtherCardDeploymentTrigger','OnOtherCardDrawnFromDeck','OnFrontlineOwnershipChange','OnOtherCardDestroyed','OnOtherCardPlayedFromHand','OnAfterOtherCardAttacks','OnOtherCardMoveToFrontline','OnEndOfTurn'];
const group=k=>['order','gotcha'].includes(k)?k:'unit';
const mode=()=>group(preview12?.kind||deck[idx].kind);
const orderEvents23=new Set(["OnFrontlineOwnershipChange", "OnOtherCardOperationKreditsSpent", "OnAfterOtherCardChangeAttack", "OnPlayedFromHand", "hqHit16", "hqGain16", "hqSet16", "OnAfterOtherCardDefenseIsSet", "OnCardSpawnedInHand", "OnCounterMeasureTriggered", "OnIntelTriggered", "enter16_1", "enter16_6", "OnCardDrawnFromDeck", "OnOtherCardPlayedFromHand", "OnOtherCardEnterPlay", "OnOtherCardAttacks", "OnAfterOtherCardAttacks", "OnOtherCardDestroyed", "OnOtherCardSuppressed", "OnOtherUnitUnpinned", "OnOtherCardLoseSmokescreen", "OnOtherCardLeaveBoardOrOwner", "OnOtherCardReceiveDamage", "OnOtherCardDealDamage", "OnEndOfTurn", "OnStartOfTurn", "OnOtherCardDrawnFromDeck", "OnOtherCardSpawnedInHand", "OnOtherCardDiscarded", "OnOtherCardSurvivedCombat", "OnOtherCovertCardPlayedFromHand", "OnOtherCovertCardSpawned", "OnSuccesfulDiscard", "OnOtherCardMoveToFrontline", "OnAfterOtherCardLeaveBoardOrOwner", "OnOtherCardLocationMoved", "OnCardReset", "OnBeforeStartOfTurn", "OnOtherCardAbilitiesChanged", "OnAfterOtherCardGainDefense", "OnOtherCardFullyRepaired"]),orderSelf23=new Set(["topDeck", "discard13", "showCard", "minusCost", "setCost", "cost", "lower15_Cost", "lend15_Cost", "revoke15_Cost", "countdown", "decrement"]);
function produces23(x){return ['spawn','spawnFront','muster16','spawn16','copyHand15','copyBoard15','deploy17'].includes(x.op)||x.op==='ref'&&['board','hand'].includes(x.zone)}
function allowed(k){
 return mode()==='unit'||(mode()==='order'?orderEvents23.has(k):counterEvents.includes(k))
}
const slotTitle=(c,i)=>/^\d{2}·/.test(c.title)?c.title:String(i).padStart(2,'0')+' · '+c.title;
function setupIdentity(){
 for(const [id,opts] of [['kind',cardTypes],['nation',cardNations24]])for(let [k,v] of Object.entries(opts))$(id).add(new Option(v,k));
 $('kind').onchange=()=>{
  const c=deck[idx],old=mode(),next=group($('kind').value);
  if(old!==next&&!commit()){$('kind').value=c.kind;return}
  if(old===next){c.kind=$('kind').value;dirty=true;refresh();return}
  if(old!==next){
   c.variants??={};c.variants[old]={rules:clone(c.rules),layout:layouts[idx],intro:c.intro};
   const previous=c.variants[next];c.intro=previous?.intro||'';
   if(previous){c.rules=clone(previous.rules);layouts[idx]=previous.layout}
   else{
    delete layouts[idx];
    c.rules=next==='unit'?[]:[{event:next==='order'?'OnPlayedFromHand':'OnAfterOtherCardAttacks',team:next==='order'?'':'enemy',test:null,actions:[{op:'draw',target:'allySide',n:1}],otherwise:[]}];
   }
   category='事件';$('query').value='';
   notice('已切换类型。切回原类型可恢复原积木和手写介绍。');
  }
  c.kind=$('kind').value;dirty=true;load(idx)
 };
 for(let k of ['nation','intro'])$(k).oninput=()=>{deck[idx][k]=$(k).value;dirty=true;refresh()};
 $('auto').onclick=()=>{$('intro').value='';deck[idx].intro='';dirty=true;refresh()};
}
function acceptTrait15(k){
 const c=deck[idx];if(c.traits.includes(k))return;
 if(k.startsWith('hasIntel'))c.traits=c.traits.filter(x=>!x.startsWith('hasIntel'));
 c.traits.push(k)
}
function syncTraits15(){for(const b of $('traits').children)b.classList.toggle('on',deck[idx].traits.includes(b.dataset.k))}
const rare15={'0':'任意稀有度','1':'普通','2':'限定','3':'特殊','4':'精英'};
function identity(c){
 for(let k of ['kind','nation','intro'])$(k).value=c[k];
 const unit=mode()==='unit';
 for(let el of document.querySelectorAll('#stats label:not(:first-child)'))el.hidden=!unit;
 for(const b of $('traits').children)b.hidden=!unit&&!b.dataset.k.startsWith('hasIntel')&&!b.dataset.k.startsWith('subtype.');
 $('stats').classList.toggle('single',!unit);
 $('stats').classList.toggle('unit',unit);
}
const flags16=['ks3_combat','ks3_death','p17_extraDraw','p17_startDraw','p16_combat','p16_counter','p16_redirect','p16_attack','p16_fallen','p16_fight','p16_together'];
function verifyFlag16(t,key){
 if(flags16.includes(t.kind)&&!(t.kind==="p16_redirect"&&key==="OnCardDealDamage")&&lookup13[t.kind].fn!==(ev[key]?.fn||key))fail('请在对应事件内读取「'+predNames[t.kind]+'」。')
}
const pairTypes16={unit:'单位',ground:'陆军',air:'空军',infantry:'步兵',tank:'坦克',artillery:'火炮',fighter:'战斗机',bomber:'轰炸机'};
const who12={item:'遍历中的当前牌',saved:'记录对象',picked:'指定单位',self:'自身',event:'事件对象',other:'关联对象'},pred12={onBoard:'在场上',inHand:'在手中',inDeck:'在牌库',isUnit:'是单位',friendly:'属于我方'};
const predNames={...pred12,pay:'能支付并扣除',once:'每回合首次触发本规则',leftEdge:'打出时在手牌最左',rightEdge:'打出时在手牌最右',front:'控制前线',turn:'当前回合',fallen:'本回合有单位被消灭',and:'且',or:'或',not:'非'};
function defineTests(){
 for(let [k,v] of Object.entries(predNames)){
  register('p_'+k,'条件',v+' '+k,function(){
   this.setColour('#119d78');this.setOutput(true,'Boolean');
   if(k==='and'||k==='or'){this.appendValueInput('A').setCheck('Boolean');this.appendValueInput('B').setCheck('Boolean').appendField(v)}
   else if(k==='not')this.appendValueInput('A').setCheck('Boolean').appendField('非');
   else if(k.startsWith('p16_')||flags16.includes(k)){
    if(flags16.includes(k)){this.appendDummyInput().appendField(v);return}
    const area=['p16_full','p16_room'].includes(k);
    this.appendDummyInput().appendField(dd(area?teams10:who12),'SIDE').appendField(v);
    put(this,'SIDE',area?'ally':['p16_isA','p16_isB','p16_neither'].includes(k)?'item':'event')
   }
   else if(k.startsWith('p15_'))condition15(this,k,v);
   else if(k.includes('14_'))condition14(this,k,v);
   else if(k.startsWith('p17_')){this.appendDummyInput().appendField(dd(who12),'SIDE').appendField(v);put(this,'SIDE','item')}
   else if(pred12[k]){this.appendDummyInput().appendField(dd(who12),'SIDE').appendField(v);put(this,'SIDE','self')}
   else if(k==='pay')this.appendDummyInput().appendField(v).appendField(new B.FieldNumber(1,1,99,1),'N').appendField('指挥点');
   else if(['leftEdge','rightEdge','fallen','once'].includes(k))this.appendDummyInput().appendField(v);
   else this.appendDummyInput().appendField(dd({ally:'我方',enemy:'敌方'}),'SIDE').appendField(k==='turn'?'的回合':'控制前线');
  })
 }
}
function createTest(t){
 let v=make(t.kind&&t.kind!=='compare'?'p_'+t.kind:'compare');
 if(t.kind==='p14_math'){put(v,'OP',t.op);for(const n of ['x','y'])v.getInput(n.toUpperCase()).connection.connect(numberBlock14(t[n]).outputConnection);return v}
 if(t.kind&&t.kind!=='compare'){
  put(v,'SIDE',t.left);put(v,'RIGHT',t.right);put(v,'OP',t.op);put(v,'ATTR',t.attr);put(v,'SLOT',t.slot);put(v,'N',t.n);
  if(t.a)v.getInput('A').connection.connect(createTest(t.a).outputConnection);
  if(t.b)v.getInput('B').connection.connect(createTest(t.b).outputConnection)
 }else{
  put(v,'LEFT',t.left);put(v,'OP',t.op);put(v,'N',t.n);put(v,'RIGHT',t.right||'num')
 }
 return v
}
function readTest(b,depth=0){
 if(!b)fail('请把绿色条件积木插入空缺。');
 if(depth>12)fail('条件嵌套最多 12 层。');
 if(b.type==='compare')return {left:field(b,'LEFT'),op:field(b,'OP'),n:+field(b,'N'),right:field(b,'RIGHT')==='num'?'':field(b,'RIGHT')};
 const obj={kind:concrete20(b).slice(2),left:field(b,'SIDE')||''};
 if(['pay','once'].includes(obj.kind)&&(depth||mode()==='gotcha'))fail('支付和每回合首次只能直接放进非反制的「如果」条件。');
 if(obj.kind==='once'&&mode()!=='unit')fail('每回合首次需要单位作为记忆载体。');
 if(obj.kind==='p14_math')return {kind:obj.kind,op:field(b,'OP'),x:readNumber14(b.getInputTargetBlock('X')),y:readNumber14(b.getInputTargetBlock('Y'))};
 if(obj.kind.includes('14_')||obj.kind.startsWith('p15_'))for(const k of ['RIGHT','OP','ATTR','SLOT','N'])if(b.getField(k))obj[k.toLowerCase()]=k==='N'?+field(b,k):field(b,k);
 if(obj.kind==='pay')obj.n=+field(b,'N');
 for(let name of ['A','B'])if(b.getInput(name)&&(!['p15_exists','p15_none'].includes(obj.kind)||b.getInputTargetBlock(name)))obj[name.toLowerCase()]=readTest(b.getInputTargetBlock(name),depth+1);
 return obj
}
function predicate(t){
 if(t.kind==='p14_math')return numberText14(t.x)+cmp14[t.op]+numberText14(t.y);
 if(['p15_exists','p15_none'].includes(t.kind))return (t.kind==='p15_exists'?'存在':'不存在')+team[t.left]+zones15[t.right]+'的牌'+(t.a?'满足'+predicate(t.a):'');
 if(flags16.includes(t.kind))return predNames[t.kind];
 if(t.kind?.startsWith('p16_'))return (who12[t.left]||team[t.left]||'')+predNames[t.kind];
 if(t.kind?.startsWith('p15_'))return (who12[t.left]||'')+predNames[t.kind]+(t.slot||'');
 if(t.kind?.includes('14_'))return describe14(t);
 if(t.kind==='pay')return '能支付并扣除 '+t.n+' 指挥点';
 if(t.kind==='compare')return predicate({...t,kind:null});
 if(!t.kind)return metrics[t.left].text+' '+t.op+' '+(t.right?metrics[t.right].text:t.n);
 if(t.a)return t.b?'（'+predicate(t.a)+predNames[t.kind]+predicate(t.b)+'）':'非（'+predicate(t.a)+'）';
 return (team[t.left]||who12[t.left]||'')+predNames[t.kind]
}

function eventSpec24(key){return key==='OnHandTargetSelected'?{obj:'handTargetCardID'}:ev[key]}
function opts(k,key){
 const o=ops[k],e=eventSpec24(key);
 if(k==='grant'||k==='endTurn')return {};
 if(!o.unit)return {allySide:'我方',enemySide:'敌方'};
 const r={...targets,spawned:'刚生成的牌'};if(k!=='hitUnit'){delete r.anyAlly14;delete r.anyEnemy14}delete r.allySide;delete r.enemySide;
 if(key==='gift'){r.self='持有者';for(const t of ['picked','adjacent','event','other'])delete r[t]}
 else if(mode()!=='unit'&&key){if(mode()==='order'&&orderSelf23.has(k))r.self='本指令';else delete r.self}
 if(key&&key!=='OnPlayedFromHand'){delete r.first;delete r.second}
 if(e){
  if(key==='OnDestroyed')delete r.self;
  if(key!=='OnPlayedFromHand'){delete r.picked;delete r.adjacent;}else if(mode()==='order')r.picked='指定单位';
  const names={handTargetCardID:'刚选中的牌',cardPlayed:'打出或进场的牌',cardOperated:'行动单位',drawnCardID:'抽到的牌',spawnedCardID:'生成的牌',cardMoved:'移动单位',killer:'消灭者',cardDestroyed:'被消灭单位',toCard:'受伤目标',defenderCard:'防守方',attackerCard:'攻击者',cardDealingDamage:'伤害来源',fromCard:'伤害来源',cardCombated:'交战单位',survivor:'存活单位',discardedCard:'弃掉的牌'};
  for(const [t,f] of [['event','obj'],['other','other']]){if(!e[f])delete r[t];else if(names[e[f]])r[t]=names[e[f]]}
 }
 if(k==='fightSpawn'){
  for(const x of Object.keys(r))if(!['event','other','picked','self'].includes(x))delete r[x];
  if(!Object.keys(r).length)r.picked='指定单位'
 }
 return r;
}
function context(b){
 const root=b?.getRootBlock();
 for(let parent=b?.getSurroundParent();parent;parent=parent.getSurroundParent()){
  if(ops[concrete20(parent).slice(2)]?.cat==='选择'&&parent.type!=='a_choose')return 'OnHandTargetSelected';
  if(parent.type==='a_bestow')return 'gift';
  if(parent.type==='a_grant')return 'OnDestroyed';
 }
 if(root?.type.startsWith('e_'))return concrete20(root).slice(2)
}
function register(type,cat,search,init){
 const info=lookup13[type.slice(2)];if(info?.group15&&type.startsWith('p_'))search+= ' '+info.group15;if(info)search+=' '+info.fn+' '+(info.cards||[]).join(' ')+(info.phase19?' 十九期 '+info.group15:info.count17?' 十七期':info.count16?' 十六期':info.count15?' 十五期':info.count14?' 十四期':' 十三期')+(type==='a_fireDeath'?' 触发亡计 亡记':'')+(type==='a_repeatDeploy'?' 触发部署':'');
 kinds.push({type,cat,fresh:!!info?.phase19,search:(cat+' '+search+' '+type).toLowerCase()});
 B.Blocks[type]={init(){this.setColour(colors[cat]);init.call(this);if(info)this.setTooltip((type.startsWith('a_')?info.text.replace('自身','所选目标'):info.text)+'\n'+info.fn+(info.phase19?' · 十九期':info.count16||info.count15||info.count14?' · 参考调用涉及 '+(info.count16||info.count15||info.count14)+' 张参考牌':'')+(info.variant?' · 组合扩展':'')+(info.cards?.length?'\n参考调用 · '+info.cards.slice(0,6).join('、'):''));this.setInputsInline(!['a_while19','a_until19','a_reverse19','a_index19','a_store19','a_resolve19'].includes(type)&&cat!=='蓝图'&&!['a_develop','a_dual','a_bestow','e_Aura'].includes(type));decorate20(this)}};
}
function define(){
 build10();defineNumbers14();
 register('e_Aura','战术','持续光环 攻击 行动费 防御 空军 步兵 坦克',function(){
  this.hat='cap';
  this.appendDummyInput().appendField('光环').appendField(dd(scopes),'SCOPE').appendField(dd(filters),'FILTER');
  this.appendDummyInput().appendField('防御 ≥').appendField(new B.FieldNumber(0,0,99,1),'THRESHOLD');
  this.appendDummyInput().appendField('攻击').appendField(new B.FieldNumber(1,-9,9,1),'ATK').appendField('行动费').appendField(new B.FieldNumber(0,-9,9,1),'OPCOST');
  this.appendValueInput('TEST').setCheck('Boolean').appendField('自身或当前牌满足（可空）');
  this.setTooltip('可判断自身或当前牌的位置、国家、词条、类别与防御。来源被压制或离场时撤销。')
 });
 for(const [k,e] of Object.entries(ev)){
  if(k==='Aura'||roots10[k]||internal10.includes(k))continue;
  register('e_'+k,e.cards?'新增时机':'事件',(k==='OnPlayedFromHand'?'指令 打出 ':'')+e.text+' '+e.cat+(e.reg?' 我方 友方 对方 敌方':''),function(){
   let row=this.appendDummyInput().appendField('当');
   if((e.reg||e.side==='sideGaining')&&k!=='OnStartOfGame')row.appendField(dd(mode()==='gotcha'?(['OnOtherCardDestroyed','hqHit16'].includes(k)?{ally:'友方'}:{enemy:'敌方'}):team),'TEAM');
   row.appendField(mode()==='order'&&k==='OnPlayedFromHand'?'指令打出时':e.text);this.setNextStatement(true,['action','condition']);this.hat='cap';this.setTooltip(k);
  })
 }
 register('branch','条件','如果 否则 判断 比较 大于 小于 等于 手牌 回合',function(){
  this.appendValueInput('TEST').setCheck('Boolean').appendField('如果');
  this.appendDummyInput().appendField('那么');
  this.appendStatementInput('DO').setCheck('action');
  this.appendStatementInput('ELSE').setCheck('action').appendField('否则');
  this.setPreviousStatement(true,'condition');
 });
 register('compare','条件','手牌 数值 大于 小于 回合 比较 等于 指挥点 '+values(metrics).flat().join(' '),function(){
  this.setColour('#119d78');this.setOutput(true,'Boolean');
  this.appendDummyInput().appendField(dd(metrics),'LEFT')
   .appendField(new B.FieldDropdown([['<','<'],['≤','<='],['=','='],['≠','!='],['≥','>='],['>','>']]),'OP')
   .appendField(dd({num:'数字',...metrics}),'RIGHT').appendField(new B.FieldNumber(5,0,999,1),'N');
  put(this,'LEFT','hand');
  this.getField('RIGHT').setValidator(v=>{this.getField('N').setVisible(v==='num');if(this.rendered)this.queueRender();return v});
 });
 defineTests();
 for(const [k,o] of Object.entries(ops).sort(([k],[j])=>['directed','forecast'].includes(j)-['directed','forecast'].includes(k))){
  if(k==='aura'||o.cat==='蓝图')continue;
  register('a_'+k,o.cat,(k==='bestow'?'授予事件 亡计 '+Object.values(bestow).join(' '):k==='dual'?'双目标 ':'')+o.text+' '+o.fn+(k==='directed'?' '+Object.values(pools).map(x=>'开发'+x.text).join(' ')+' 开发天气 天气开发 惩戒开发':o.unit?' 相邻 邻居 刚召唤':''),function(){
   this.setPreviousStatement(true,'action');this.setNextStatement(true,'action');this.setTooltip(o.fn||o.text);
   const row=this.appendDummyInput();
   if(k==='dual'){
    row.appendField('双指向  A').appendField(dd(sides),'LEFT').appendField(dd(pairTypes16),'FILTER').appendField('B').appendField(dd(sides),'RIGHT').appendField(dd(pairTypes16),'ZONE');
    this.appendDummyInput().appendField('不同单位').appendField(dd(relations),'REL');return
   }
   if(k==='duel'){row.appendField('使').appendField(dd({first:'目标 A',...who12}),'LEFT').appendField('与').appendField(dd({second:'目标 B',...who12}),'RIGHT').appendField('战斗');return}
   if(o.cat==='选择'){
    row.appendField(o.text);
    if(k==='payOrSelect16')row.appendField('支付量').appendField(new B.FieldNumber(1,1,99,1),'N');
    if(k==='fixed16'){
     ['card_unit_a5m4_claude','card_unit_ki_51_sonia','card_event_air_superiority'].forEach((key,i)=>this.appendDummyInput().appendField('候选 '+(i+1)).appendField(new Asset13(key),'OPT'+i).appendField('⌕'))
    }
    if(k==='discover15'){
     row.appendField(dd({any:'任意国家',...nations}),'NATION').appendField('或').appendField(dd({any:'不追加',...nations}),'RIGHT');
     this.appendDummyInput().appendField(dd({...filter10,gotcha:'反制'}),'FILTER').appendField(dd(rare15),'LEFT');
     this.appendDummyInput().appendField('费用').appendField(new B.FieldNumber(0,0,99,1),'N').appendField('至').appendField(new B.FieldNumber(99,0,99,1),'THRESHOLD')
    }
    if(k==='directed'){
     row.appendField(dd(pools),'PRESET');
     const subset=new B.FieldTextInput('');
     row.appendField(subset,'SUBSET');subset.setVisible(false);
     this.getField('PRESET').setValidator(value=>{if(field(this,'PRESET')!==value)put(this,'SUBSET','');return value});
     this.setTooltip(()=>poolInfo(field(this,'PRESET')))
    }
    if(k==='forecast')this.setTooltip('原生预报。固定提供蓝天、薄雾和狂风，使用预报触发类型。');
    if(k==='develop'){
     row.appendField(dd({fixed:'固定三张',random:'五抽三'}),'MODE');
     for(let i=1;i<=5;i++){
      const field=new B.FieldDropdown(()=>deck.slice(1).map((x,j)=>[x.title||'未命名 '+(j+1),String(j+1)]));
      this.appendDummyInput('ROW'+i).appendField('候选 '+i).appendField(field,'P'+i);
      put(this,'P'+i,String(i));if(i>3)this.getInput('ROW'+i).setVisible(false)
     }
     this.getField('MODE').setValidator(v=>{for(let i of [4,5])this.getInput('ROW'+i).setVisible(v==='random');if(this.rendered)this.queueRender();return v});
    }
    if(k==='selectHand')this.appendValueInput('TEST').setCheck('Boolean').appendField('当前牌满足（可空）');
    this.appendStatementInput('CHILD').setCheck('action').appendField(k==='choose'?'方案一':'选中后');
    if(k==='choose')this.appendStatementInput('ALT').setCheck('action').appendField('方案二');
    return
   }
   if(k==='pickedConvert13'){row.appendField(o.text).appendField(new Asset13('card_unit_yak_9'),'ASSET').appendField('⌕');return}
   if(o.cat==='记忆'||o.cat==='选中后'){
    if(o.cat==='记忆')row.appendField('本牌记忆').appendField(dd({A:'A',B:'B',C:'C'}),'SLOT');
    row.appendField(o.text.replace('#','').trim());
    if(o.text.includes('#'))row.appendField(new B.FieldNumber(1,0,99,1),'N');
    return
   }
   if(k==='endTurn'){row.appendField(o.text);return}
   if(k==='grant'){row.appendField('获得亡计');this.appendStatementInput('CHILD').setCheck('action');return}
   let menu=new B.FieldDropdown(function(){
    const b=this.getSourceBlock(),choices=opts(k,context(b)),cur=this.getValue();
    if(cur&&!choices[cur]&&targets[cur])choices[cur]='⚠ '+targets[cur];
    return values(choices)
   });
   const split13=o.cards&&/自身|指定手牌/.test(o.text)?o.text.split(/自身|指定手牌/):null;
   if(split13?.[0])row.appendField(split13[0]);
   row.appendField(menu,'TARGET');
   if(k==='convert13'){
    row.appendField('转换为').appendField(new Asset13('card_unit_yak_9'),'ASSET').appendField('⌕');put(this,'TARGET','picked');return
   }
   if(['repeatDeploy','fireDeath','consumeDeath','stealConsume','stealDeath','suppress','takeControl','retreat','removeBoard','returnDeck','stealDeck','salvageUnit','swapAtkOp','swapAtkHp'].includes(k))put(this,'TARGET','picked');
   if(['mill','millQuiet','arrangeDeck','directPlay','directFront','discard13','forceDiscard'].includes(k))put(this,'TARGET','item');
   if(k==='bestow'){
    put(this,'TARGET','picked');row.appendField('获得事件');
    this.appendDummyInput().appendField(dd(bestow),'TRIGGER');
    this.appendStatementInput('CHILD').setCheck('action').appendField('执行');
    this.setTooltip('下方动作以获得事件的单位为自身，以它的阵营为我方。');return
   }
   if(o.enemy)put(this,'TARGET','enemySide');
   for(let s of (split13?split13[1]:o.text.replace(/^(我方|敌方|自身)/,'').replaceAll('自身','')).split(/([#@])/)){
    if(s==='#'){
     if(amounts.includes(k))row.appendField(dd({constant:'固定值',expr14:'插入算式',calc:'计算结果',...metrics}),'AMOUNT');
     row.appendField(new B.FieldNumber(k.startsWith('revoke15_')?0:1,0,99,1),'N');
     if(amounts.includes(k))this.getField('AMOUNT').setValidator(v=>fieldsMath14(this,v));
    }
    else if(s==='@')row.appendField(new B.FieldDropdown(()=>deck.slice(1).map((x,i)=>[x.title||'未命名 '+(i+1),''+(i+1)])),'CARD');
    else if(s.trim())row.appendField(s.trim());
   }
  })
 }
}
function poolInfo(key){
 const p=pools[key];if(!p)return '';
 return p.text+' · '+p.names.length+' 个候选。'+(p.fixed?'固定顺序。':'由游戏随机展示至多三张。')+' '+(p.hint||'')
}
// 二十期。原始 type 保持可读，只有同一行内、插口和参数一致的类型能互换。
const sections20={
 '事件':'#d6890b','条件':'#119d78','流程循环':'#be621e','目标筛选':'#08779a',
 '单位属性':'#5163bc','战斗伤害':'#bd4645','范围光环':'#6151ac','词条能力':'#8543b4',
 '手牌牌库':'#376ccb','生成开发':'#087e86','总部资源':'#148065',
 '算式':'#245fbe','变量记忆':'#9b5025','列表':'#0c7782'
};
const routes20=new Map(),families20=new Map(),redirect20={
 a_enemyDraw:'a_draw',a_enemyDiscard:'a_discard',a_enemyCredit:'a_credit',a_enemyLoss:'a_loss',
 a_enemyLoseSlot:'a_loseSlot',a_damageEnemy:'a_damageSelf',
 a_scan:'a_each14',a_recall14:'a_resolve19',a_save14:'a_store19'
};
function organize20(){
 // 每行一个可拖出的入口，斜线分隔同一小节的不同入口。
 function row(cat,group,prefix,lines){
  for(const line of lines.split('/')){
   const types=line.trim().split(/\s+/).map(x=>prefix+x);
   for(const type of types){
    if(routes20.has(type))throw Error('重复分类 '+type);
    routes20.set(type,{cat,group});
    if(types.length>1)families20.set(type,types)
   }
  }
 }
 const event=(group,lines)=>row('事件',group,'e_',lines);
 event('部署、亡计与回合','OnPlayedFromHand/OnDestroyed/OnStartOfTurn OnBeforeStartOfTurn/OnEndOfTurn/OnStartOfGame');
 event('自身战斗与进退','OnAfterAttack OnBeforeAttack OnAttackStopped/OnCardDealDamage OnReceiveDamage OnSurvivedCombat/OnEnterPlay OnLeaveBoardOrOwner OnAfterLeaveBoard OnBeforeDestroyed OnAfterDestroyed/OnMoveToFrontline OnMoveFromFrontline OnCardLocationMoved OnOperationKreditsSpent');
 event('自身状态与手牌','OnAfterChangeAttack OnAfterGainDefense OnAfterDefenseIsSet OnFullyRepaired/OnSuppressed OnBecomingVeteran OnGainMobilize OnLoseMobilize OnCardReset/OnPincerEffectApplied OnPincerEffectReceived OnPincerEffectRemoved/OnCardDrawnFromDeck OnCardSpawnedInHand OnAfterCardMovedToDeckFromHand OnSuccesfulDiscard OnCardRevealed');
 event('双方单位与前线','OnBeforeUnitsFight OnOtherCardConverted OnDestructionEffectTriggered OnOtherCardRetreat BlockCardFromBeingPlayedFromHand/OnOtherCardEnterPlay enter16_1 enter16_2 enter16_3 enter16_4 enter16_5 enter16_6/OnBeforeOtherCardDeploymentTrigger/OnOtherCardDestroyed/OnBeforeOtherCardDestroyed combatDeath16 fightDeath16 OnOtherCardLeaveBoardOrOwner OnAfterOtherCardLeaveBoardOrOwner/OnFrontlineOwnershipChange/OnOtherCardMoveToFrontline/OnOtherCardMoveFromFrontline OnOtherCardLocationMoved OnOtherCardOperationKreditsSpent');
 event('攻击、伤害与总部','OnAfterExtraKreditSlotGain loseSlot25/OnOtherCardAttacks/OnAfterOtherCardAttacks/OnBeforeOtherCardAttacks OnOtherCardSurvivedCombat/OnOtherCardReceiveDamage OnOtherCardDealDamage combatDeal16 attackHit16/hqHit16/hqGain16 hqSet16');
 event('属性与状态','OnAfterOtherCardChangeAttack OnAfterOtherCardGainDefense OnAfterOtherCardDefenseIsSet OnOtherCardFullyRepaired/OnOtherUnitPinned OnOtherUnitUnpinned OnOtherCardSuppressed OnAfterOtherCardSuppressed/OnOtherCardAbilitiesChanged OnOtherCardBecomingVeteran OnOtherCardLoseSmokescreen OnOtherCardRevealed');
 event('抽牌、出牌与特殊触发','OnOtherCardDrawnFromDeck/OnOtherCardPlayedFromHand/OnBeforeOtherCardPlayedFromHand edgePlay16 leftPlay16 rightPlay16/OnOtherCardDiscarded OnOtherCardSpawnedInHand OnAfterOtherCardMovedFromHandToDeck/OnDeckShuffled OnAfterDeckChanged/OnOtherCardDeveloped OnOtherCardForecasted OnOtherCovertCardPlayedFromHand OnOtherCovertCardSpawned/OnCounterMeasureTriggered OnIntelTriggered');
 const pred=(group,lines)=>row('条件',group,'p_',lines);
 row('条件','如果与比较','','branch/a_if13/compare/p_p14_math/p_and/p_or/p_not');
 pred('回合与资源','turn/front/pay/once/fallen');
 pred('对象与位置','onBoard inHand inDeck/p15_front p15_support/friendly p14_allyUnit p14_enemyUnit/p14_valid p18_self p18_other/p14_same p14_sameSide p14_sameNation p14_sameName/p16_isA p16_isB p16_neither/p16_full p16_room/p15_exists p15_none');
 pred('类型与身份','isUnit is13_ground is13_air is13_tank is13_infantry is13_arty is13_fighter is13_bomber is13_order is13_counter is13_hq/p14_faction/p14_name/p17_original p17_outside p17_even p17_odd/is13_exile is13_weather is13_covert p14_reserve/p14_topNavy');
 pred('属性与状态','ks3_targets ks3_death ks3_combat/ks3_mobilized ks3_seen ks3_suppressed ks3_salvaged ks3_elite ks3_bond/p14_atk p14_hp p14_cost p14_op/is13_damaged is13_pinned is13_veteran is13_promote p14_buff/is13_guard is13_blitz is13_ambush is13_smoke is13_shock is13_alpine is13_death/is13_noPin is13_noSuppress is13_noRetreat/'+Object.keys(predNames).filter(k=>k.startsWith('tag14_')).join(' ')+'/p15_tag0 p15_tag3 p15_tag5 p15_tag6 p15_tag7 p15_tag8 p15_tag9/from14_trigger from14_destruction from14_passive from14_targetAbility');
 pred('手牌位置与抽牌','leftEdge rightEdge/p16_edge p16_left p16_right/p18_edge p18_left p18_right p18_only p18_middle/p17_extraDraw p17_startDraw');
 pred('伤害与消灭','p16_combat p16_counter p16_redirect p16_attack/p16_fallen p16_fight p16_together/p14_retaliation p14_fromAttack p14_fromFight/p14_damage/p14_result');
 const act=(cat,group,lines)=>row(cat,group,'a_',lines);
 act('流程循环','执行顺序','chance13/roll13/later/endTurn/log15 logSelf15');
 act('流程循环','重复与退出','repeat13/repeatBy14/while19 until19/break15 skip15');
 act('目标筛选','指定目标','aim13/gate15/dual/pair16');
 act('目标筛选','遍历与抽样','each14/adj14/random14 first14/min14 max14/sample14/sampleKill14/count14/sum14');
 act('单位属性','永久调整','attack defense/minusAtk minusHp minusCost/setAtk setHp setCost setOp/armor/cost opcost/reduceOp/tax untax/swapAtkOp swapAtkHp');
 act('单位属性','临时调整','temp/lend15_Atk lend15_Cost lend15_Op lend15_Armor/lower15_Atk lower15_Cost lower15_Op lower15_Armor/revoke15_Atk revoke15_Cost revoke15_Op revoke15_Armor');
 act('单位属性','形态与状态','veteran/tank/convert13/upgrade/phase/intel/countdown/decrement/ready');
 act('战斗伤害','伤害与交战','hitUnit/kill/full/lethal16/hitHQ16/duel/fightSpawn');
 act('战斗伤害','控制与移动','pin/unpin/extendPin/suppress/front/retreat/removeBoard/salvageUnit/takeControl/swap16_location swap16_all swap16_atk swap16_hp swap16_op swap16_cost');
 act('战斗伤害','阻止与反制','echo3 block3/interrupt3 cancel3/stopAttack17/cancelDeploy17/fallenAttack17');
 act('范围光环','范围效果 · 可插条件','area15_hit/area15_kill area15_suppress area15_retreat area15_remove area15_salvage/area15_hp area15_loss/area15_convert/area15_countKill17/splash16/split16/fall16');
 row('范围光环','持续规则 · 单独放置','','e_Aura/e_Price/e_Limit/e_Power/e_Modify14/e_OnOtherCardDealDamageAddDamage/e_OnOtherCardDealDamageAddDamageAfterCalc');
 act('范围光环','按国家、类型和费用筛选','batchHit batchHp batchMinusHp/batchKill batchSuppress batchRetreat batchSalvage batchRemove/batchConvert');
 const keys=re=>Object.keys(ops).filter(k=>re.test(k)).join(' ');
 act('词条能力','战斗词条',keys(/^Give(?!Random)/)+'/GiveRandomCombatKeyword/'+keys(/^Remove/)+'/silent15_ambush/addTag17 dropTag17');
 act('词条能力','部署、亡计与获得事件','repeatDeploy/fireDeath consumeDeath stealDeath stealConsume/grant/bestow');
 act('词条能力','能力与标记',[keys(/^flagAdd/),keys(/^flagRemove/),keys(/^mark15/),keys(/^strip15/)].join('/'));
 act('手牌牌库','抽牌与弃牌','draw/discard/drawList15/pull15/discard13 forceDiscard/return/handLeft18/directPlay directFront/showCard/reveal13/light15');
 act('手牌牌库','查找与遍历','hand14/deck14/peek15/tutor17_random tutor17_top tutor17_bottom tutor17_min tutor17_max/seek17_top seek17_bottom seek17_random/take/remove17 discard17 deploy17');
 act('手牌牌库','放回与移除','shuffleDeck/returnDeck stealDeck/topDeck/arrangeDeck/mill millQuiet');
 act('生成开发','召唤与复制','ref/spawn16 muster16/copies14/copyHand15 copyDeck15 copyBottom15 copyBoard15/hand shuffle spawn spawnFront');
 act('生成开发','选择与开发','choose/selectHand/develop/directed/discover15/fixed16/twice/payOrSelect16/forecast/forecast18');
 act('生成开发','放在「选中后」内','pickedDiscount pickedSet13 pickedAttack pickedDefense/pickedBlitz pickedReveal13 pickedCopy13/pickedLeft pickedTop pickedDiscard13 pickedPlay13 pickedFront13 pickedShuffle13/pickedConvert13');
 act('总部资源','总部防御','damageSelf/heal/enemyHeal/setHQ16/minusHQ16');
 act('总部资源','指挥点与槽位','credit/loss/spend16/slot/enemySlot/loseSlot/loseOne');
 act('总部资源','回合限制',keys(/^lock15_/)+'/unlock15');
 row('算式','数值与运算','n_','literal14/plus14 minus14 times14 div14 mod14 low14 high14/metric14/stat14/baseCost14/n17_keywords/n15_count/result14');
 act('算式','计算并执行','math14/calc');
 row('算式','事件与双目标','n_','eventDamage14 ks3_spent/ks3_armor n16_damage n16_delta n16_gained/n16_A/n16_B');
 row('变量记忆','临时变量 · 当前事件','','a_set19 a_add19/n_n19_var');
 row('变量记忆','跨事件数字与标记','','a_write14 a_add14/a_replace15 a_inc15/a_read14/n_mem14/p_p14_memory/p_p15_set/a_flag14/a_toggle15/n_n19_flag/p_p14_mark/p_p15_marked');
 row('变量记忆','对象与清除','','a_bind/a_store19/a_resolve19/n_n19_id/p_p15_recorded/p_p15_isSaved/a_forget14/a_erase15/a_reset19');
 act('变量记忆','本牌记忆 · 独立 A 至 C','memSet memAdd memSub/memReset');
 act('列表','收集与管理','push15 unique15 remove15/area15_collect/clear15/copy19');
 act('列表','取出与遍历','loop15/reverse19/index15/index19/pick15');
 row('列表','判断与计数','','n_n15_size/n_n15_index/p_p15_has/p_p15_any p_p15_empty/p_p15_first p_p15_last');
 act('列表','对局历史','thisTurn15 lastTurn15 battle15/deadTurn15 deadBattle15');
}

// 选择值沿用旧 ID。初始选项跟随载入的类型，旧布局无需迁移。
function concrete20(b){return field(b,'VARIANT20')||b.type}
function decorate20(b){
 const ids=families20.get(b.type);
 if(!ids)return;
 const label=id=>{
  const k=id.slice(2),s=blockName17(id);
  if(id.startsWith('n_'))return numDefs14[k].symbol||s;
  if(k==='p15_exists'||k==='p15_none')return k==='p15_exists'?'存在':'不存在';
  if(!id.startsWith('a_')||k==='logSelf15')return s;
  if(['hand','shuffle','spawn','spawnFront'].includes(k))return {hand:'加入手牌',shuffle:'洗入牌库',spawn:'召唤至支援阵线',spawnFront:'召唤至前线'}[k];
  if(['spawn16','muster16'].includes(k))return k==='spawn16'?'生成':'召集';
  return s.replace(/自身|指定手牌|#|（参数 ）/g,'').trim()
 };
 const menu=new B.FieldDropdown(ids.map(id=>[label(id),id]));
 const k=b.type.slice(2),o=ops[k];
 if(b.type.startsWith('a_')&&o.cat!=='蓝图'){
  const r=b.inputList[0];
  // 保留所有有名字段（目标、数值、算式与卡槽），替换固定动作文字。
  for(const f of [...r.fieldRow])if(!f.name&&f.getText()!=='本牌记忆'){
   f.name='TEXT20';r.removeField('TEXT20')
  }
  const pos=r.fieldRow.findIndex(f=>['CARD','AMOUNT','N'].includes(f.name));
  r.insertFieldAt(pos<0?r.fieldRow.length:pos,menu,'VARIANT20');
 }else{
  const input=b.inputList.find(r=>r.fieldRow.some(f=>!f.name&&f.getText().trim()===label(b.type)));
  if(!input)throw Error('未匹配选项 '+b.type);
  const pos=input.fieldRow.findIndex(f=>!f.name&&f.getText().trim()===label(b.type));
  input.fieldRow[pos].name='TEXT20';input.removeField('TEXT20');
  input.insertFieldAt(pos,menu,'VARIANT20')
 }
 put(b,'VARIANT20',b.type);
 b.setTooltip(()=>{
  const id=concrete20(b),info=lookup13[id.slice(2)];
  return [blockName17(id),info?.fn||id,info?.cards?.slice(0,6).join('、')].filter(Boolean).join('\n')
 })
}
function normalize20(s){
 return s.toLowerCase().replace(/每当|^当(?=敌方|我方|友方|对方)/g,'').replace(/对方|敌人/g,'敌方').replace(/友方/g,'我方').replace(/亡记|亡语/g,'亡计').replace(/抽牌|抽卡/g,'抽').replace(/扣血/g,'伤害').replace(/[\s#@「」]/g,'')
}
const index20=new Map();
function buildIndex20(){
 const all=new Map(kinds.map(x=>[x.type,x]));
 for(const [type,route] of routes20){
  const x=all.get(type);
  if(!x)throw Error('找不到积木 '+type);
  const leader=families20.get(type)?.[0]||type;
  if(!index20.has(leader))index20.set(leader,{...route,leader,items:[]});
  index20.get(leader).items.push(x)
 }
 for(const x of kinds)if(!routes20.has(x.type)){
  const target=index20.get(redirect20[x.type]);
  if(!target)throw Error('未分类 '+x.type);
  target.items.push(x)
 }
}
function available20(x){
 if(x.type.startsWith('e_'))return allowed(x.type.slice(2));
 if(mode()==='unit')return true;
 if(['a_upgrade','a_phase','a_grant'].includes(x.type))return false;
 if(mode()!=='gotcha')return true;
 if(response17.includes(x.type.slice(2)))return true;
 if(x.cat==='战术')return false;
 return x.cat!=='蓝图'||['a_spawn16','a_muster16','a_if13','a_each14','a_random14','a_area15_hit','a_tutor17_random','a_tutor17_top'].includes(x.type)
}
function choices20(query,free=true){
 const terms=query.trim().split(/\s+/).map(normalize20).filter(Boolean);
 const side=/敌方|对方|敌人/.test(query)?'enemy':/我方|友方/.test(query)?'ally':'';
 const result=[];
 for(const entry of index20.values()){
  const {cat,group,leader,items}=entry;
  let best=null,score=-1;
  for(const x of items){
   if(free&&!available20(x))continue;
   const name=blockName17(x.type),s=normalize20(x.search+' '+cat+' '+group+' '+name+(x.fresh?' 本期新增':''));
   const sided=/^a_(draw|discard|credit|loss|slot|loseSlot|heal|damageSelf|setHQ16|minusHQ16|loseOne)$/.test(x.type)||x.type.startsWith('e_')&&ev[x.type.slice(2)].reg;
   const matches=terms.every(w=>{
    if(sided)w=w.replace(/^(敌方|我方)/,'');
    return s.includes(w)||w.length>1&&w.endsWith('时')&&s.includes(w.slice(0,-1))
   });
   if(!matches)continue;
   const rank=terms.length?terms.reduce((n,w)=>n+(normalize20(x.type)===w||normalize20(name)===w?10:normalize20(name).includes(w)?4:0),0):0;
   if(rank>score){score=rank;best=x}
  }
  if(!best)continue;
  const type=redirect20[best.type]||best.type,fields={};
  if(best.type!==type&&/^a_(enemy|damageEnemy)/.test(best.type))fields.TARGET='enemySide';
  if(side&&/^a_(draw|discard|credit|loss|slot|loseSlot|heal|damageSelf|setHQ16|minusHQ16|loseOne)$/.test(type))fields.TARGET=side+'Side';
  if(type==='a_store19'&&best.type==='a_save14')fields.LEFT='self';
  if(type==='a_directed'&&query){
   const key=Object.keys(pools).sort((a,b)=>pools[b].text.split(' · ')[0].length-pools[a].text.split(' · ')[0].length).find(k=>query.includes(pools[k].text.split(' · ')[0]));
   if(key)fields.PRESET=key
  }
  if(side&&type.startsWith('e_')&&type!=='e_OnStartOfGame'&&ev[type.slice(2)].reg&&mode()!=='gotcha')fields.TEAM=side;
  result.push({cat,group,leader,type,fields,score})
 }
 return result.sort((a,b)=>b.score-a.score)
}
function palette(){
 const q=$('query').value.trim(),all=choices20(q);
 if(!q&&!all.some(x=>x.cat===category))category='事件';
 const contents=[];
 let last='';
 for(const x of all){
  if(!q&&x.cat!==category)continue;
  const title=q?x.cat:x.group;
  if(title!==last){contents.push({kind:'label',text:title,gap:9});last=title}
  contents.push({kind:'block',type:x.type,fields:x.fields,gap:12})
 }
 if(!contents.length)contents.push({kind:'label',text:'没有匹配项，试试卡名或旧积木名'});
 for(const el of $('nav').children){
  const count=all.filter(x=>x.cat===el.dataset.cat).length;
  el.classList.toggle('active',!q&&el.dataset.cat===category);
  el.dataset.count=count;el.hidden=!q&&!count;
  el.title=q?'清除搜索，打开'+el.dataset.cat:el.dataset.cat+' · '+count+' 个入口'
 }
 return {kind:'flyoutToolbox',contents}
}
function toolbox(){
 for(const [cat,color] of Object.entries(sections20)){
  const el=document.createElement('button');el.textContent=cat;el.dataset.cat=cat;el.style.setProperty('--tone',color);
  el.onclick=()=>{clearTimeout(timer);category=cat;$('query').value='';ws.updateToolbox(palette())};$('nav').append(el)
 }
 $('query').oninput=()=>{clearTimeout(timer);timer=setTimeout(()=>ws.updateToolbox(palette()),140)}
}
function make(type){const b=ws.newBlock(type);b.initSvg();return b}
function chain(socket,arr){
 for(let a of arr){
  const b=make('a_'+a.op);
  put(b,'N',a.n);put(b,'CARD',String(a.n));socket.connect(b.previousConnection);
  put(b,'TARGET',a.target||null);if(a.op==='dual'){put(b,'FILTER',a.filter||'unit');put(b,'ZONE',a.zone||'unit')}
  if(ops[a.op].cat==='蓝图'||a.op==='convert13'||a.op==='pickedConvert13')fill10(b,a);
  put(b,'LEFT',a.left);put(b,'RIGHT',a.right);put(b,'REL',a.relation);put(b,'TRIGGER',a.trigger);
  if(a.preset)put(b,'PRESET',a.preset);if(a.op==='fixed16')a.subset.forEach((k,i)=>put(b,'OPT'+i,k));else if(a.subset)put(b,'SUBSET',a.subset.join(','));
  if(a.amount)put(b,'AMOUNT',a.amount);if(a.num14)loadMath14(b,a.num14);
  if(a.slot)put(b,'SLOT',a.slot);
  if(a.op==='discover15')for(const k of ['nation','filter','threshold'])put(b,k.toUpperCase(),a[k]);
  if(a.op==='develop'){put(b,'MODE',a.random?'random':'fixed');a.pool.forEach((v,i)=>put(b,'P'+(i+1),String(v)))}
  if(a.test)b.getInput('TEST').connection.connect(createTest(a.test).outputConnection);
  if(a.alternate)chain(b.getInput('ALT').connection,a.alternate);
  if(a.children)chain(b.getInput('CHILD').connection,a.children);
  socket=b.nextConnection;
 }
}
function importCard(c,y=30){
 for(let r of c.rules){
  let top=make('e_'+r.event);put(top,'TEAM',r.team||'any');
  if(roots10[r.event])fill10(top,r.actions[0]);
  else if(r.event==='Aura'){
   const a=r.actions[0];put(top,'SCOPE',a.target);if(a.test)top.getInput('TEST').connection.connect(createTest(a.test).outputConnection);for(const k of ['filter','threshold','atk','opcost'])put(top,k.toUpperCase(),a[k])
  }else if(!r.test)chain(top.nextConnection,r.actions);
  else{
   let b=make('branch'),v=createTest(r.test);
   top.nextConnection.connect(b.previousConnection);b.getInput('TEST').connection.connect(v.outputConnection);
   chain(b.getInput('DO').connection,r.actions);chain(b.getInput('ELSE').connection,r.otherwise);
  }
  top.moveBy(28,y);
  for(let b of top.getDescendants(false).reverse())b.render();
  const count=a=>a.reduce((n,b)=>n+1+(b.children?1+count(b.children):0),0);
  y+=Math.max(top.getHeightWidth().height+45,105+54*(count(r.actions)+(r.test?count(r.otherwise)+3:0)));
 }
}
function fail(msg){throw Error(msg)}
function readChain(b,key,depth=0){
 const result=[];
 while(b){
  if(!b.type.startsWith('a_'))fail('「如果」需要直接连接事件。');
  let op=concrete20(b).slice(2),t=field(b,'TARGET'),o=ops[op],n=Number(field(b,'N')??field(b,'CARD')??1),a={op,n};
  if(op==='convert13'||op==='pickedConvert13'){a.asset=field(b,'ASSET');if(!official[a.asset]||['order','countermeasure'].includes(official[a.asset].kind))fail('转换请选择一张单位牌。')}
  if(field(b,'AMOUNT')&&field(b,'AMOUNT')!=='constant')a.amount=field(b,'AMOUNT');
  if(a.amount==='expr14')a.num14=readNumber14(b.getInputTargetBlock('NUM14'));
  if(o.cat==='蓝图')a=read10(b,op,key,depth);
  else if(op==='dual'){
   if(depth||key!=='OnPlayedFromHand'||result.length)fail('双指向需直接接在部署或打出下面。');
   a.left=field(b,'LEFT');a.right=field(b,'RIGHT');a.relation=field(b,'REL');a.filter=field(b,'FILTER');a.zone=field(b,'ZONE');
   if(a.relation!=='any'&&a.left!=='any'&&a.right!=='any'&&((a.left===a.right)!==(a.relation==='same')))fail('A、B 的阵营和关系冲突。')
  }else if(op==='bestow'){
   if(depth||mode()==='gotcha'||!opts(op,key)[t])fail('请检查授予事件的位置和目标。');
   if(t==='spawned'&&!result.some(x=>produces23(x)))fail('需要先召唤单位。');
   a.target=t;a.trigger=field(b,'TRIGGER');a.children=readChain(b.getInputTargetBlock('CHILD'),'gift',1);
   if(!a.children.length)fail('请给授予的事件加上动作。');
   const loops={OnOtherCardReceiveDamage:'hitUnit',OnAfterOtherCardGainDefense:'defense',OnOtherUnitPinned:'pin'};
   if(a.children.some(x=>a.trigger==='OnOtherCardDealDamage'&&ops[x.op].fn==='DamageCard'||loops[a.trigger]===x.op&&['self','allies','randomAlly','front'].includes(x.target)))fail('该动作可能使持有者重复触发同一事件，请更换动作或目标。')
  }else if(op==='duel'){
   const left=field(b,'LEFT'),right=field(b,'RIGHT');
   if(left!=='first'||right!=='second'){
    if(left==='first'||right==='second'||left===right)fail('请同时使用 A 和 B，或改选两个不同单位。');
    Object.assign(a,{left,right})
   }
  }else if(op==='endTurn'){}
  else if(o.cat==='记忆')a.slot=field(b,'SLOT');
  else if(o.cat==='选中后'){
   if(key!=='OnHandTargetSelected')fail('把「'+o.text.replace('#',n)+'」放入开发或选择手牌的选中后区域。')
  }else if(o.cat==='选择'){
   if(depth||key!=='OnPlayedFromHand'&&!(op==='selectHand'&&key==='OnStartOfTurn')||b.getNextBlock())fail('选择须放在部署或打出末尾，手牌选择也可放在回合开始末尾。后续动作请放在选择积木内部。');
   if(op==='fixed16'){
    a.subset=[0,1,2].map(i=>field(b,'OPT'+i));
    if(a.subset.some(k=>!official[k])||new Set(a.subset).size!==3)fail('固定开发需要三张不同的官方牌。')
   }
   if(op==='discover15'){
    for(const k of ['nation','filter','left','right'])a[k]=field(b,k.toUpperCase());
    a.threshold=+field(b,'THRESHOLD');
    if(n>a.threshold)fail('筛选开发的最低费用不能超过最高费用。');
    if(a.nation==='any'&&a.right!=='any')fail('请从左侧开始选国家。')
   }
   if(op==='directed'){
    a.preset=field(b,'PRESET');
    if(field(b,'SUBSET')){
     a.subset=field(b,'SUBSET').split(',');
     if(a.subset.length<3||a.subset.some(n=>!pools[a.preset].names.includes(n))||new Set(a.subset).size!==a.subset.length)fail('候选失效，请重新选择。')
    }
   }
   if(op==='develop'){
    a.random=field(b,'MODE')==='random';
    a.pool=Array.from({length:a.random?5:3},(_,i)=>+field(b,'P'+(i+1)));
    if(new Set(a.pool).size!==a.pool.length)fail('开发候选不能重复。')
   }
   if(op==='selectHand'&&b.getInputTargetBlock('TEST'))a.test=readTest(b.getInputTargetBlock('TEST'));
   a.children=readChain(b.getInputTargetBlock('CHILD'),op==='choose'?key:'OnHandTargetSelected',1);
   if(op==='choose'){
    a.alternate=readChain(b.getInputTargetBlock('ALT'),key,1);
    if(!a.children.length||!a.alternate.length)fail('二选一的两边都需要动作。')
   }
   if(['selectHand','payOrSelect16'].includes(op)&&!a.children.length)fail('请为选中的手牌加一个动作。')
  }else if(op==='grant'){
   if(depth||key==='OnDestroyed')fail('获得亡计不能放在亡计内部。');
   a.children=readChain(b.getInputTargetBlock('CHILD'),'OnDestroyed',1);
   if(!a.children.length)fail('请在「获得亡计」里放入动作。');
  }else{
   if(!opts(op,key)[t])fail(o.text+' 的目标不可用，请换一个目标。');
   if((t==='spawned'||op==='fightSpawn')&&!result.some(x=>produces23(x)))fail('先在同一段生成手牌或单位，再引用刚生成的牌。');
   if(t==='adjacent'&&key!=='OnPlayedFromHand')fail('相邻目标需要打出时指定一个单位。');
   a.target=t;
  }
  result.push(a);if(result.length>12)fail('每段最多 12 个动作。');
  b=b.getNextBlock()
 }
 return result
}
function extract(){
 const rules=[],top=ws.getTopBlocks(false).sort((a,b)=>a.getRelativeToSurfaceXY().y-b.getRelativeToSurfaceXY().y||a.getRelativeToSurfaceXY().x-b.getRelativeToSurfaceXY().x);
 for(let h of top){
  if(preview12&&h.type==='base12')continue;
  if(!h.type.startsWith('e_'))fail('有积木没有连到事件。请拼好，或拖回左侧移除。');
  const event=concrete20(h).slice(2),team=field(h,'TEAM')==='any'?'':field(h,'TEAM')||'',r={event,team,test:null,actions:[],otherwise:[]};
  if(!allowed(event))fail('这个触发时机不适用于当前卡牌类型。');
  if(roots10[event]){
   if(['Power','Modify14'].includes(event)&&rules.some(x=>['Power','Modify14'].includes(x.event)))fail('只可选一种自身伤害改写。');
   if(rules.some(x=>x.event===event))fail('每张牌只能放一个相同类型的持续规则。');
   r.actions.push(read10(h,roots10[event],event,0));rules.push(r);continue
  }
  if(event==='Aura'){
   const a={op:'aura',n:1,target:field(h,'SCOPE'),filter:field(h,'FILTER'),threshold:+field(h,'THRESHOLD'),atk:+field(h,'ATK'),opcost:+field(h,'OPCOST')};
   if(h.getInputTargetBlock('TEST')){
    a.test=readTest(h.getInputTargetBlock('TEST'),1);
    const check=t=>{if(['and','or','not'].includes(t.kind)){check(t.a);if(t.kind!=='not')check(t.b);return}
     if(!['item','self'].includes(t.left)||!(['p15_front','p15_support','p14_faction','p14_name','p14_hp','isUnit','p17_original','p17_outside'].includes(t.kind)||/^(is13_|tag14_)/.test(t.kind)))fail('光环条件仅可判断自身或当前牌的位置、类型、身份、防御和词条。')
    };check(a.test)
   }
   if(!a.atk&&!a.opcost)fail('光环的攻击和行动费不能同时为零。');
   if(rules.some(x=>x.event==='Aura'))fail('每张单位牌限一个光环。');
   r.actions.push(a);rules.push(r);continue
  }
  let b=h.getNextBlock();
  if(b?.type==='branch'){
   let v=b.getInputTargetBlock('TEST');if(!v)fail('请插入绿色比较条件。');
   r.test=readTest(v);
   r.actions=readChain(b.getInputTargetBlock('DO'),event);r.otherwise=readChain(b.getInputTargetBlock('ELSE'),event)
  }else r.actions=readChain(b,event);
  if(!r.actions.length)fail('请给「'+ev[event].text+'」接上动作。');
  for(const a of [...r.actions,...r.otherwise]){
   if(event==='OnDeckShuffled'&&a.op==='shuffleDeck'||event==='OnAfterDeckChanged'&&['draw','enemyDraw','shuffle','mill','millQuiet','take','returnDeck','stealDeck'].includes(a.op)||event==='OnReceiveDamage'&&a.op==='hitUnit'&&a.target==='self')fail('这个动作可能重复触发同一事件。');
   if((event==='OnOtherCardDrawnFromDeck'&&/^(draw|enemyDraw)$/.test(a.op)||event==='OnOtherCardDiscarded'&&/^(discard|enemyDiscard)$/.test(a.op)||event==='OnOtherCardSpawnedInHand'&&a.op==='hand')&&(!team||a.target===team+'Side'))fail('该动作会再次触发同一个事件，请换目标阵营。')
  }
  const checkTarget=t=>{if(!t)return;verifyFlag16(t,event);if(['p15_exists','p15_none'].includes(t.kind))return;checkNumber14(t.x,event);checkNumber14(t.y,event);if(t.kind==='p14_result'||t.kind==='p14_damage'&&event!=='OnCardDealDamage')fail('请检查计算结果或伤害事件的作用范围。');if(who12[t.right])checkTarget({left:t.right});
   if(['item','saved'].includes(t.left))fail('当前牌和记录对象请放在遍历或记录内的嵌套如果中。');
   if(t.left==='picked'&&event!=='OnPlayedFromHand')fail('指定单位条件请放在部署或打出时。');
   if(t.left==='event'&&!ev[event].obj||t.left==='other'&&!ev[event].other)fail('这个触发时机没有所选的条件对象。');
   checkTarget(t.a);checkTarget(t.b)
  };checkTarget(r.test);
  if(event!=='OnPlayedFromHand'&&/leftEdge|rightEdge/.test(JSON.stringify(r.test)))fail('请在打出事件下判断手牌左右位置。');
  rules.push(r);
 }
 if(mode()==='gotcha'&&rules.length!==1)fail('反制需要一个支持的触发事件。');
 if(mode()==='order'&&!rules.some(r=>r.event==='OnPlayedFromHand'))fail('指令需要接入打出时效果。');
 if(rules.some(r=>r.event==='Aura')&&rules.some(r=>r.event==='Price'))fail('同一来源只能放一个持续光环。');
 const gates13=[...ws.getBlocksByType('a_aim13',false),...ws.getBlocksByType('a_gate15',false)];
 if(gates13.length&&(gates13.length!==1||gates13[0].getParent()?.type!=='e_OnPlayedFromHand'||!ws.getAllBlocks(false).some(b=>field(b,'TARGET')==='picked'||field(b,'SIDE')==='picked'||field(b,'RIGHT')==='picked'||field(b,'LEFT')==='picked'||field(b,'LEFT')?.startsWith('picked.'))))fail('限定目标需要紧接部署或打出，并使用指定单位。');
 for(const r of rules){validate10(r.actions,r.event);validate10(r.otherwise,r.event)}
 const blocks=ws.getAllBlocks(false), choices=blocks.filter(b=>b.type==='a_twice'||ops[b.type.slice(2)]?.cat==='选择');
 const weather18=blocks.filter(b=>b.type==='a_forecast18');
 if(weather18.length>1||weather18.length&&choices.length||weather18.some(b=>context(b)==='OnOtherCardForecasted'))fail('直接预报限一次，不可与选择混用，也不能在其他牌预报时再次预报。');
 const pairs=blocks.filter(b=>b.type==='a_dual');
 if(!pairs.length&&blocks.some(b=>b.type==='n_n16_A'||b.type==='n_n16_B'))fail('读取 A、B 的属性需要双指向。');
 if(pairs.length>1||pairs.length&&(pairs[0].getParent()?.type!=='e_OnPlayedFromHand'||choices.length||blocks.some(b=>['picked','adjacent'].includes(field(b,'TARGET')))))fail('双指向只能直接连接一次部署或打出，不能混用单指向或选择。');
 for(const b of blocks)if((b.type==='a_duel'&&field(b,'LEFT')==='first'||b.type==='a_pair16'||b.type.startsWith('a_swap16_')||['p_p16_isA','p_p16_isB','p_p16_neither'].includes(b.type)||['first','second'].includes(field(b,'TARGET')))&&(!pairs.length||context(b)!=='OnPlayedFromHand'))fail('使用目标 A 或 B 前，请先接上双指向。');
 if(choices.length>1||choices.length&&blocks.some(b=>['picked','adjacent'].includes(field(b,'TARGET'))))fail('每张牌只能有一个选择，且不能同时指定场上目标。');
 if(rules.some(r=>r.test&&[...r.actions,...r.otherwise].some(a=>a.op==='choose')))fail('二选一不能放在如果里，请直接连接打出事件。');
 return rules;
}
function sentence(a,key){
 if(ops[a.op]?.cat==='蓝图')return words10(a,key);
 if(a.op==='convert13')return targets[a.target]+'转换为「'+official[a.asset]?.title+'」';
 if(a.op==='dual')return '指定两个不同单位 A（'+sides[a.left]+(pairTypes16[a.filter]||'单位')+'）和 B（'+sides[a.right]+(pairTypes16[a.zone]||'单位')+'），'+relations[a.relation];
 if(a.op==='duel')return a.left?'使'+who12[a.left]+'与'+who12[a.right]+'战斗':ops.duel.text;
 if(a.op==='bestow')return opts(a.op,key)[a.target]+'获得【'+bestow[a.trigger]+'，'+a.children.map(x=>sentence(x,'gift')).join('，')+'】';
 if(a.op==='aura'){
  const delta=n=>n>0?'+'+n:String(n);
  return (a.test?'当'+predicate(a.test)+'时，':'')+scopes[a.target]+filters[a.filter]+(a.threshold?'防御 ≥ '+a.threshold+' 时':'')+(a.atk?' 攻击'+delta(a.atk):'')+(a.opcost?' 行动费'+delta(a.opcost):'')
 }
 if(a.slot)return '本牌记忆 '+a.slot+' '+ops[a.op].text.replace('#',a.n);
 if(a.op==='pickedConvert13')return '将选中牌转换为「'+official[a.asset]?.title+'」';
 if(a.op.startsWith('picked'))return ops[a.op].text.replace('#',a.n);
 const words=list=>list.map(x=>sentence(x,key)).join('，');
 if(a.op==='payOrSelect16')return '若可能，花费 '+a.n+' 指挥点，否则选择手牌【'+words(a.children)+'】';
 if(a.op==='fixed16')return '开发【'+a.subset.map(k=>official[k].title).join('、')+'】'+(a.children.length?'，选中后【'+words(a.children)+'】':'');
 if(a.op==='discover15')return '开发'+(nations[a.nation]||'')+(a.right==='any'?'':'或'+nations[a.right])+(a.left==='0'?'':rare15[a.left])+(a.filter==='gotcha'?'反制':filter10[a.filter])+(a.n===0&&a.threshold===99?'':'（费用 '+a.n+' 到 '+a.threshold+'）')+(a.children.length?'，选中后【'+words(a.children)+'】':'');
 if(a.op==='directed'||a.op==='forecast')return (a.op==='directed'?'开发【'+pools[a.preset].text+(a.subset?' · 自选'+a.subset.length+'张':'')+'】':'预报天气')+(a.children.length?'，选中后【'+words(a.children)+'】':'');
 if(a.op==='choose')return '二选一【'+words(a.children)+'】或【'+words(a.alternate)+'】';
 if(a.op==='develop'||a.op==='selectHand')return (a.op==='develop'?(a.random?'随机开发':'开发')+'【'+a.pool.map(i=>deck[i].title).join('、')+'】':'选择一张手牌'+(a.test?'（'+predicate(a.test)+'）':''))+(a.children.length?'，选中后【'+words(a.children)+'】':'');
 if(a.op==='grant')return '获得亡计【'+a.children.map(x=>sentence(x,'OnDestroyed')).join('，')+'】';
 let o=ops[a.op],target13=opts(a.op,key)[a.target]||'';
 return (target13&&/自身|指定手牌/.test(o.text)?o.text.replace(/自身|指定手牌/,target13):target13+o.text.replace(/^(自身|敌方|我方)/,'').replaceAll('自身','')).replace('#',a.amount?'【'+(a.amount==='expr14'?numberText14(a.num14):a.amount==='calc'?'计算结果':metrics[a.amount].text)+'】':a.n).replace('@','「'+deck[a.n]?.title+'」')
}
function textRule(r){
 let t=r.test;
 return (t?'若'+predicate(t)+'，':'')+r.actions.map(a=>sentence(a,r.event)).join('，')+(r.otherwise.length?'；否则，'+r.otherwise.map(a=>sentence(a,r.event)).join('，'):'')+'。'
}
let draftTimer;
const draftKey='local25-draft';
function keepDraft(){
 if(!loaded||!dirty)return;
 try{
  const data={deck,layouts,idx,workspace:B.serialization.workspaces.save(ws)};
  localStorage.setItem(draftKey,JSON.stringify(data));
 }catch(e){notice('草稿暂存失败，请手动保存。',true)}
}
function recover(){
 try{
  const raw=localStorage.getItem(draftKey);
  if(!raw)return;
  const d=JSON.parse(raw);
  if(d.deck.length!==deck.length||!d.deck.every((c,i)=>c.name===deck[i].name))return;
  if(!confirm('上次关闭时还有未保存的积木。恢复这份本机草稿吗？取消将放弃草稿。')){
   localStorage.removeItem(draftKey);return;
  }
  deck=d.deck;layouts=d.layouts;layouts[d.idx]={rules:clone(deck[d.idx].rules),workspace:d.workspace};
  deck.forEach((c,i)=>$('cards').options[i].textContent=slotTitle(c,i));
  dirty=true;load(d.idx);
 }catch(e){notice('草稿未能恢复，已读取上次保存的卡牌。',true)}
}
function refresh(){
 if(dirty&&loaded){clearTimeout(draftTimer);draftTimer=setTimeout(keepDraft,550)}

 const c=deck[idx];issue='';
 try{c.rules=extract()}catch(e){issue=e.message}
 if(!c.title.trim())issue='请填写卡名。';
 $('intro').placeholder=c.rules.map(r=>(mode()==='order'&&r.event==='OnPlayedFromHand'?'打出时':(r.team?team[r.team]:'')+ev[r.event].text)+'：'+textRule(r)).join(' ')||'留空自动生成，手写只改卡面文字。';
 $('warning').textContent=issue?issue+' 预览保留上次有效组合。':'';
 $('summary').textContent=(dirty?'● 未保存　':'')+c.rules.length+' 条规则';
 $('fee').textContent=c.cost+'K';$('name').textContent=c.title;$('stat').textContent=mode()==='unit'?c.atk+' / '+c.hp:cardTypes[c.kind];
 $('rules').replaceChildren();
 let flags=c.traits.map(k=>traits[k]);if(c.armor)flags.push('重甲 '+c.armor);
 if(mode()!=='unit')flags=c.traits.filter(t=>t.startsWith('hasIntel')||t.startsWith('subtype.')).map(t=>traits[t]);
 flags.unshift(cardNations24[c.nation]+' · '+cardTypes[c.kind]+(mode()==='unit'?' · 行动 '+c.operation+'K':''));
 if(flags.length){let el=document.createElement('div');el.textContent=flags.join(' · ');$('rules').append(el)}
 if(c.intro.trim()){const el=document.createElement('div');el.textContent=c.intro;$('rules').append(el)}
 else for(const r of c.rules){
  let el=document.createElement('div'),strong=document.createElement('b');
  strong.textContent=(mode()==='order'&&r.event==='OnPlayedFromHand'?'打出时':(mode()==='gotcha'?'反制 · ':'')+(r.team?team[r.team]:'')+ev[r.event].text)+'　';
  el.append(strong,textRule(r));$('rules').append(el)
 }
 const pick=c.rules.flatMap(r=>[...r.actions,...r.otherwise]).find(a=>a.op==='directed'||a.op==='forecast');
 $('poolHint').hidden=!pick;
 if(pick)$('poolHint').textContent=pick.op==='directed'?poolInfo(pick.preset):'预报 · 蓝天、薄雾、狂风。使用预报触发类型。';
 $('poolEdit').hidden=pick?.op!=='directed';
 if(pick?.subset)$('poolHint').textContent+=' 当前选用 '+pick.subset.length+' 张。';
 $('cards').options[idx].textContent=slotTitle(c,idx);window.previewCardVisual?.()
}
function commit(){
 refresh();
 if(issue){notice(issue,true);return false}
 layouts[idx]={rules:clone(deck[idx].rules),workspace:B.serialization.workspaces.save(ws)};
 return true
}
function load(i){
 loaded=false;idx=i;let c=deck[i];$('cards').value=i;$('title').value=c.title;
 identity(c);ws.updateToolbox(palette());
 for(let k of ['cost','atk','hp','armor','operation'])$(k).value=c[k];
 for(let btn of $('traits').children)btn.classList.toggle('on',c.traits.includes(btn.dataset.k));
 B.Events.disable();
 try{
  ws.clear();
  let l=layouts[i];
  if(l&&JSON.stringify(l.rules)===JSON.stringify(c.rules)){
   try{B.serialization.workspaces.load(l.workspace,ws)}catch(e){ws.clear();importCard(c)}
  }else importCard(c);
  ws.clearUndo();ws.scroll(0,0);
 }finally{B.Events.enable();loaded=true}
 refresh();
}
function selectCard(i){
 if(i===idx)return;
 if(!commit()){$('cards').value=idx;return}
 load(i)
}
function restore(){
 if(confirm('还原当前样卡并替换画布？')){deck[idx]=clone(defaults[idx]);delete layouts[idx];dirty=true;load(idx)}
}
function editPool(){
 const blocks=ws.getBlocksByType('a_directed',false);
 if(blocks.length!==1){notice('请先连接一块定向开发。',true);return}
 const b=blocks[0],key=field(b,'PRESET'),pool=pools[key];
 const active=new Set(field(b,'SUBSET')?field(b,'SUBSET').split(','):pool.names);
 const root=$('candidates');root.replaceChildren();
 $('poolTitle').textContent=pool.text;
 $('poolFilter').value='';
 const rows=[];
 function update(){
  $('poolCount').textContent='已选 '+active.size+' / '+pool.names.length+'　至少保留 3 张';
  $('applyPool').disabled=active.size<3;
  for(const row of rows)row.box.checked=active.has(row.name);
 }
 for(const name of pool.names){
  const [title,cost,text]=pool.cards[name],label=document.createElement('label'),box=document.createElement('input'),info=document.createElement('span'),head=document.createElement('b'),desc=document.createElement('small');
  box.type='checkbox';box.onchange=()=>{if(box.checked)active.add(name);else active.delete(name);update()};
  head.textContent=cost+'K　'+title;
  desc.textContent=text||'无额外效果说明';
  info.append(head,desc);label.append(box,info);label.title=name;root.append(label);
  rows.push({name,label,box})
 }
 $('poolFilter').oninput=()=>{const q=$('poolFilter').value.trim().toLowerCase();for(const r of rows)r.label.hidden=!(r.label.textContent+' '+r.name).toLowerCase().includes(q)};
 $('pickAll').onclick=()=>{pool.names.forEach(n=>active.add(n));update()};
 $('pickNone').onclick=()=>{active.clear();update()};
 $('applyPool').onclick=()=>{
  if(active.size<3)return;
  put(b,'SUBSET',active.size===pool.names.length?'':pool.names.filter(n=>active.has(n)).join(','));
  dirty=true;refresh();$('poolPanel').close()
 };
 update();$('poolPanel').showModal()
}
function controls(){
 $('poolEdit').onclick=editPool;
 deck.forEach((c,i)=>$('cards').add(new Option(slotTitle(c,i),i)));$('cards').onchange=e=>selectCard(+e.target.value);
 $('title').oninput=e=>{deck[idx].title=e.target.value;dirty=true;refresh()};
 for(let [k,label] of Object.entries({cost:'费用',atk:'攻击',hp:'防御',armor:'重甲',operation:'行动'})){
  let el=document.createElement('label'),v=document.createElement('input');v.type='number';v.id=k;v.min=k==='hp'?1:0;v.max=['armor','operation'].includes(k)?9:99;
  v.oninput=()=>{if(v.value!==''&&v.validity.valid){deck[idx][k]=+v.value;dirty=true;refresh()}};
  v.onblur=()=>v.value=deck[idx][k];el.append(label,v);$('stats').append(el)
 }
 for(let [k,v] of Object.entries(traits)){
  const el=document.createElement('button');el.dataset.k=k;el.textContent=v;el.onclick=()=>{
   const c=deck[idx];if(c.traits.includes(k))c.traits=c.traits.filter(x=>x!==k);else acceptTrait15(k);syncTraits15();dirty=true;refresh()
  };$('traits').append(el)
 }
}
function notice(s,err=false){$('notice').textContent=s;$('notice').classList.toggle('error',err)}
function updateStatus(data){
 busy=data.busy;
 document.querySelectorAll('.task').forEach(el=>el.disabled=busy);
 if(data.message && data.message!==updateStatus.previous)notice(data.message,data.error);updateStatus.previous=data.message
}
async function submitCards(mode){
 if(busy||!commit())return;
 updateStatus({busy:true,message:'正在保存…'});
 try{
  let body=JSON.stringify({cards:deck,layout:layouts});
  let r=await fetch('/'+mode,{method:'POST',headers:{'X-Factory':'17','Content-Type':'application/json','X-Target':mode==='build'?encodeURIComponent(window.installPath||''):''},body});
  let data=await r.json();if(!r.ok)throw Error(data.message);
  if(JSON.stringify({cards:deck,layout:layouts})===body){dirty=false;try{localStorage.removeItem(draftKey)}catch{}}
  refresh();updateStatus(data)
 }catch(e){updateStatus({busy:false,error:true,message:e.message})}
}
let pcIndex,research;
async function library(){
 if(!research)research=await (await fetch('/research.json')).json();
 if(!pcIndex)pcIndex=await (await fetch("/cards-index.json")).json();
 $('refs').showModal();$('filter').focus();$('filter').oninput=()=>{
  $('results').replaceChildren();
  const refs=research[$('source').value];
  if(refs){
   const q=$('filter').value.trim().toLowerCase().split(/\s+/);
   for(const row of refs){
    if(!q.every(k=>row.join(' ').toLowerCase().includes(k)))continue;
    const div=document.createElement('div'),link=document.createElement('a'),info=document.createElement('small'),fn=document.createElement('small');
    link.textContent=row[0]+' ↗';link.href='/'+row[3];link.target='_blank';link.rel='noopener';link.style.color='#006b66';
    info.textContent=row[1];fn.textContent=row[2];div.append(link,info,fn);$('results').append(div)
   }
   if(!$('results').childElementCount)$('results').textContent='没有匹配到蓝图，试试其他关键词。';
   return
  }
  if($('source').value==='cards'){
   for(let [k,v] of Object.entries(pcIndex)){
    const name=(v.counter?'反制 · ':'')+k;
    let tags=v.callbacks.map(cb=>(ev[cb]?.text||'')+' '+cb).join(' / ');
    if(!(name+' '+tags).toLowerCase().includes($('filter').value.toLowerCase()))continue;
    let el=document.createElement('div'),sub=document.createElement('small');sub.textContent=tags||'未列出回调';el.append(name,sub);$('results').append(el);
    if($('results').childElementCount>=120)break;
   }
   return
  }
  for(let [k,v] of Object.entries(functions)){
   let s=[...Object.values(ops),...Object.values(metrics)].filter(x=>x.fn===k).map(x=>x.text).join(' / ');
   if(!(s+k).toLowerCase().includes($('filter').value.toLowerCase()))continue;
   let el=document.createElement('div'),sub=document.createElement('small');
   sub.textContent=v.join('   ');el.append(k+'　'+(s||'仅供查阅'),sub);$('results').append(el)
  }
 };$('source').onchange=$('filter').oninput;$('filter').oninput()
}
async function main(){
 const data=await (await fetch('/state')).json();
({cards:deck,defaults,layout:layouts,functions}=data);({ops,metrics,pools,amounts,bestow}=data.catalog);({events:ev,traits,targets}=data.lib);
 numDefs14=data.catalog.numbers14;
 lookup13={...numDefs14,...Object.fromEntries(Object.entries(ev).filter(([,v])=>v.cards)),...Object.fromEntries(Object.entries(ops).filter(([,o])=>o.cards)),...data.catalog.predicates13};
 for(const [k,v] of Object.entries(data.catalog.predicates13))pred12[k]=predNames[k]=v.text;
 originals=data.originals;official=data.official;organize20();define();buildIndex20();toolbox();controls();setupIdentity();
 ws=B.inject('space',{renderer:'zelos',media:'/media/',sounds:false,toolbox:palette(),trashcan:true,move:{scrollbars:true,drag:true,wheel:true},zoom:{controls:true,wheel:false,startScale:.82,maxScale:1.6,minScale:.38,scaleSpeed:1.16},grid:{spacing:22,length:2,colour:'#c5d2e3',snap:false}});
 window.ws=ws;
 new ResizeObserver(()=>B.svgResize(ws)).observe($('space'));
 ws.addChangeListener(e=>{if(!loaded||e.isUiEvent||e.type===B.Events.FINISHED_LOADING)return;dirty=true;refresh()});
 load(15);recover();samples19(data.catalog.samples19);
 const incoming=new URLSearchParams(location.search).get('open');
 if(incoming)open12(incoming);
 notice('本地造卡 · 保存全部会写入「作品」文件夹，导出 PAK 会自动保存并生成新文件。');
 window.addEventListener('beforeunload',e=>{if(dirty){keepDraft();e.preventDefault();e.returnValue=''}});
 document.addEventListener('keydown',e=>{
  if($('visualDialog')?.open){if(e.ctrlKey&&e.key.toLowerCase()==='s'){e.preventDefault();$('vapply').click()}return}
  if($('mix12')?.open){if(e.ctrlKey&&e.key.toLowerCase()==='s'){e.preventDefault();save12(true)}return}
  if(e.ctrlKey&&e.key.toLowerCase()==='s'){e.preventDefault();submitCards('save')}
  if(e.key==='/'&&!['INPUT','TEXTAREA'].includes(e.target.tagName)){e.preventDefault();$('query').focus()}
 });
 setInterval(async()=>{try{updateStatus(await (await fetch('/status',{cache:'no-store'})).json())}catch(e){notice('本地工坊已退出，请双击积木工坊重新打开。',true)}},2500)
}
main().catch(e=>{notice(e.message,true);console.error(e)});

// 使用常规 Blockly 工作区生成独立事件串，支持一次撤销。
function samples19(data){
 const opener=$('samples19');if(!opener||!data)return;
 const panel=document.createElement('dialog');
 panel.id='examples19';panel.style.cssText='width:min(630px,92vw);max-height:85vh;overflow:auto;border:0;border-radius:14px;padding:22px;color:#243a51';
 panel.innerHTML='<button style="float:right" type="button">关闭</button><h2 style="margin:0 0 8px">十九期 · 拆解示例</h2><p>点选示例，在当前单位画布下方追加一组可拆积木。原有事件保留，点击撤销可整组移除。示例会像其他积木一样参与编译。</p><p>临时变量只在本次事件内使用。数字、开关、对象和列表分别保存，跨事件读取时选择相同持有者与槽位。列表序号从 1 开始，越界时跳过。条件循环每轮开始前判断，每个循环最多 32 轮，同一事件合计最多检查 256 轮。</p>';
 document.body.append(panel);panel.querySelector('button').onclick=()=>panel.close();
 opener.onclick=()=>{if(mode()!=='unit'){notice('示例使用单位事件，请先切换到单位卡槽。',true);return}panel.showModal()};
 for(const [name,example] of Object.entries(data)){
  const btn=document.createElement('button');btn.style.cssText='width:100%;height:auto;text-align:left;white-space:normal;display:block;padding:10px 14px;margin:7px 0;background:#edf7f4;border:1px solid #b5d9cf;color:#155e52;border-radius:8px';
  const title=document.createElement('strong'),desc=document.createElement('span');title.textContent=name;desc.style.cssText='display:block;color:#415c72;font-size:12px;margin-top:4px';desc.textContent=example.desc;btn.append(title,desc);panel.append(btn);
  btn.onclick=()=>{
   if(mode()!=='unit'||busy)return;
   const before=new Set(ws.getAllBlocks(false)),y=ws.getTopBlocks(false).reduce((a,b)=>Math.max(a,b.getRelativeToSurfaceXY().y+b.getHeightWidth().height+55),30);
   panel.close();B.Events.setGroup(true);
   try{
    importCard({rules:clone(example.rules)},y);
    const first=ws.getTopBlocks(false).find(b=>!before.has(b));
    dirty=true;refresh();keepDraft();
    if(first){first.select();ws.scroll(0,Math.min(0,40-y*ws.scale))}
    if(!issue)notice('已追加「'+name+'」，可拆开接到其他事件。');
   }catch(err){for(const b of ws.getTopBlocks(false))if(!before.has(b))b.dispose(false);refresh();notice(err.message,true)}
   finally{B.Events.setGroup(false)}
  }
 }
}
