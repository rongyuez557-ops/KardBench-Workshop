let originals,official,Asset13;
const zoneNames={support:'支援阵线',front:'前线',board:'战场',hand:'手牌',deck:'牌库',both:'手牌和牌库'},teams10={ally:'友方',enemy:'敌方'},filter10={unit:'单位',air:'空军',infantry:'步兵',tank:'坦克',fighter:'战斗机',bomber:'轰炸机',artillery:'火炮',all:'全部卡牌',order:'指令',weather:'天气牌'},when10={OnEndOfTurn:'次回合结束',OnStartOfTurn:'次回合开始'};
const roots10={OnOtherCardDealDamageAddDamageAfterCalc:'afterAdjust3',OnOtherCardDealDamageAddDamage:'adjust3',Modify14:'damageFormula14',Price:'price',Limit:'limit',Power:'power'},internal10=['OnOtherCardDealDamageAddDamage','OnCardDealDamage_ModifyDamageDealt','OnOtherCardReset'];
const response17=['echo3','block3','interrupt3','cancel3','stopAttack17','cancelDeploy17','fallenAttack17'];
const seeks17=['seek17_random','seek17_top','seek17_bottom'],deckActs17=['remove17','discard17','deploy17'];
const tutors17=[...seeks17,'tutor17_random','tutor17_top','tutor17_bottom','tutor17_min','tutor17_max'];
const nested10=['resolve19','while19','until19','area15_countKill17',...tutors17,'lethal16','pair16','spend16',...loops15,...nest14,'if13','chance13','roll13','repeat13','scan','calc','bind','phase','upgrade','later'];
const items10={picked:'指定单位',spawned:'刚生成的牌',event:'事件对象',self:'自身',item:'当前牌'};
const val10={...Object.fromEntries(['self','event','picked','other'].flatMap((k,i)=>Object.entries(attrs14).map(([a,t])=>[k+'.'+a,['自身','事件对象','指定单位','关联对象'][i]+t]))),'item.op':'当前牌行动费','item.cost':'当前牌费用','item.atk':'当前牌攻击','item.hp':'当前牌防御','saved.op':'记录对象行动费','saved.cost':'记录对象费用','saved.atk':'记录对象攻击','saved.hp':'记录对象防御'};
const label10=k=>val10[k]||metrics[k]?.text;
function finder10(fieldRef){
 const dlg=$('originals'),query=$('find10'),box=$('matches10'),selecting=!!fieldRef;
 $('purpose10').textContent=selecting?'选择官方卡牌或衍生牌':'从官方蓝图展开';
 $('tip10').textContent=selecting?'点击卡名更换引用。可搜索牌组码、资产名和阵营。':'已识别 '+Object.keys(originals).length+' 张。展开到当前槽位，保存前可以撤回。另有 '+Object.keys(official).length+' 条卡牌引用可供搜索。';
 query.value='';
 query.oninput=()=>{
  box.replaceChildren();const q=query.value.trim().toLowerCase().split(/\s+/);
  const matches=Object.entries(selecting?official:originals).filter(([k,c])=>q.every(t=>[k,c.title,official[k].code,official[k].set,nations[c.nation],cardTypes[c.kind]].join(' ').toLowerCase().includes(t)));
  $('num10').textContent=matches.length+' 张';
  matches.sort((a,b)=>Number(b[1].title===query.value.trim())-Number(a[1].title===query.value.trim()));
  for(const [k,c] of matches.slice(0,100)){
   const b=document.createElement('button'),name=document.createElement('b'),desc=document.createElement('small');
   name.textContent=c.title+'　'+(nations[c.nation]||c.nation)+' · '+(cardTypes[c.kind]||'反制');
   desc.textContent=selecting?official[k].code+'　'+k:c.rules.map(r=>(r.team?team[r.team]:'')+(c.kind==='order'?'打出时':ev[r.event].text)+' · '+textRule(r)).join(' ');b.append(name,desc);box.append(b);
   b.onclick=async()=>{
    if(selecting){fieldRef.setValue(k);fieldRef.forceRerender();dlg.close();return}
    let decoded;
    try{
     const res=await fetch('/reverse/'+encodeURIComponent(k));
     decoded=await res.json();if(!res.ok)throw Error(decoded.message)
    }catch(e){$('tip10').textContent=e.message;return}
    if(!dlg.open)return;
    if(!commit()){$('tip10').textContent='请关闭窗口，先完成或移走未连接的积木。';return}
    last10={idx,card:clone(deck[idx]),layout:clone(layouts[idx])};
    $('undo10').hidden=false;
    const {id,code,name}=deck[idx];deck[idx]={...decoded,id,code,name};delete layouts[idx];
    dlg.close();load(idx);dirty=true;refresh();notice('已展开 '+c.title+' · '+k+'，可直接编辑积木。');
   }
  }
  if(!matches.length)box.textContent='没有匹配项。尚未识别的蓝图不会生成不完整配方。';
  if(matches.length>100)box.append('已显示前 100 项，请继续输入关键词。')
 };query.oninput();dlg.showModal();query.focus();
}
let last10;
function undo10(){
 if(!last10)return;
 if(idx!==last10.idx&&!commit())return;
 const i=last10.idx;deck[i]=last10.card;layouts[i]=last10.layout;last10=null;$('undo10').hidden=true;load(i);dirty=true;refresh()
}
function build10(){
 class Asset extends B.FieldTextInput{
  showEditor_(){finder10(this)}
  getText(){return official[this.getValue()]?.title||this.getValue()||'选择卡名'}
 }
 Asset13=Asset;
 const number=(n=1,lo=0,hi=99)=>new B.FieldNumber(n,lo,hi,1);
 const row=b=>b.appendDummyInput();
 function filter(b){
  row(b).appendField(dd({any:'全部国家',...nations}),'NATION').appendField(dd(filter10),'FILTER');
  row(b).appendField('费用 ≤').appendField(number(99),'THRESHOLD');
 }
 for(const [e,k] of Object.entries(roots10))register('e_'+e,k==='damageFormula14'?'算式':'蓝图',ops[k].text+' 光环 伤害结算',function(){
  this.hat='cap';
  if(k==='afterAdjust3'){
   row(this).appendField('重定向后伤害调整 · 事件对象为来源，关联对象为目标');
   this.appendValueInput('TEST').setCheck('Boolean').appendField('如果（可空）');
   this.appendValueInput('NUM14').setCheck('Number').appendField('增加（可负）')
  }else if(k==='adjust3'){
   row(this).appendField('伤害增减 · 事件对象为来源，关联对象为目标').appendField(dd({normal:'常规',late:'末尾复算'}),'RIGHT');
   this.appendValueInput('TEST').setCheck('Boolean').appendField('如果（可空）');
   this.appendValueInput('NUM14').setCheck('Number').appendField('增加（可负）')
  }else if(k==='damageFormula14'){
   row(this).appendField('改写自身伤害 · 事件对象是受伤目标');
   this.appendValueInput('TEST').setCheck('Boolean').appendField('如果（可空）');
   this.appendValueInput('NUM14').setCheck('Number').appendField('伤害改为');
  }else if(k==='power'){
   row(this).appendField('指挥点槽 ≤').appendField(number(3),'THRESHOLD');
   row(this).appendField('自身造成').appendField(number(2,1,9),'N').appendField('倍伤害')
  }else{
   if(k==='price')row(this).appendField('费用光环 · 友方').appendField(dd({hand:'手牌',deck:'牌库',both:'手牌和牌库'}),'ZONE');
   else row(this).appendField('友方对战减伤');
   filter(this);
   if(k==='price')this.appendValueInput('TEST').setCheck('Boolean').appendField('当前牌满足（可空）');
   row(this).appendField(k==='limit'?'受伤上限':'费用调整').appendField(k==='price'?number(-1,-9,9):number(2,0,99),'N');
  }
 });
 for(const [k,o] of Object.entries(ops))if(o.cat==='蓝图'&&!Object.values(roots10).includes(k)){
  register('a_'+k,o.group15||(['copies14','repeatBy14','math14'].includes(k)?'算式':['hand14','deck14'].includes(k)?'筛选':k.endsWith('14')?(areas14.includes(k)||k==='adj14'?'筛选':'记忆'):k.startsWith('batch')?'群体':'蓝图'),o.text+' '+({scan:'遍历 集合 逐个 所有 筛选',ref:'召唤 衍生 生成 官服 爆破 洗入',calc:'行动费 攻击 防御 费用 加减乘',bind:'对象变量 暂存',later:'到期 回合末 延迟',twice:'开发 牌库 多阶段',take:'定向抽牌',upgrade:'升为老兵'}[k]||''),function(){
   this.setPreviousStatement(true,'action');this.setNextStatement(true,'action');
   const r=row(this);
   if(o.phase19){
    r.appendField(o.text);
    if(['store19','resolve19','reset19'].includes(k)){r.appendField('持有者').appendField(dd(who12),'TARGET');put(this,'TARGET','self')}
    if(!['while19','until19'].includes(k))r.appendField(dd(slots14),'SLOT');
    if(k==='store19')r.appendField('指向').appendField(dd(who12),'LEFT');
    if(k==='copy19')r.appendField('覆盖到').appendField(dd(slots14),'RIGHT');
    if(['while19','until19','index19','reverse19'].includes(k))this.appendValueInput('TEST').setCheck('Boolean').appendField(loops15.includes(k)?'当前牌满足（可空）':'每轮开始前判断');
    if(params15.includes(k))this.appendValueInput('NUM14').setCheck('Number').appendField(k==='index19'?'序号（从 1 开始）':k==='while19'||k==='until19'?'最多次数（上限 32）':'数值');
    if(nested10.includes(k))this.appendStatementInput('CHILD').setCheck('action').appendField(k==='resolve19'?'对记录对象':loops15.includes(k)?'对当前牌':'执行');
    return
   }
   if(k==='muster16'||k==='spawn16'){
    r.appendField(dd(teams10),'LEFT').appendField(k==='muster16'?'召集':'生成').appendField(new Asset('card_unit_panzer_token'),'ASSET').appendField('⌕');
    row(this).appendField('进入').appendField(dd({board:'支援阵线',near:'总部右侧',before:'总部左侧',front:'前线'}),'ZONE').appendField(dd({plain:'原有能力',blitz:'额外获得闪击'}),'RIGHT');return
   }
   if(k==='hitHQ16'||k==='lethal16'){
    r.appendField('对').appendField(dd(who12),'TARGET');put(this,'TARGET','picked');
    if(k==='hitHQ16')r.appendField('及').appendField(dd(teams10),'LEFT').appendField('总部同时');
    r.appendField('造成').appendField(new B.FieldNumber(1,1,99,1),'N').appendField('点伤害');
    if(k==='lethal16')this.appendStatementInput('CHILD').setCheck('action').appendField('若因此消灭');return
   }
   if(k==='split16'||k==='fall16'){
    r.appendField(k==='split16'?'逐点随机分配':'随机连击，从').appendField(new B.FieldNumber(3,1,99,1),'N').appendField(k==='split16'?'点伤害给':'点递减至 1，对').appendField(dd(teams10),'LEFT').appendField(dd({unit:'单位',either:'单位和总部'}),'RIGHT');put(this,'LEFT','enemy');return
   }
   if(k==='addTag17'||k==='dropTag17'){
    r.appendField('为').appendField(dd(who12),'TARGET').appendField(o.text).appendField(dd(Object.fromEntries(Object.entries(traits).filter(([t])=>t.startsWith('subtype.')))),'RIGHT');return
   }
   if(response17.includes(k)||deckActs17.includes(k)){r.appendField(o.text);return}
   if(tutors17.includes(k)){
    r.appendField(dd(teams10),'LEFT').appendField(o.text).appendField(new B.FieldNumber(1,1,99,1),'N').appendField('张');
    row(this).appendField(dd(filter10),'FILTER').appendField(dd({any:'不限国家',...nations}),'NATION').appendField('费用 ≤').appendField(new B.FieldNumber(99,0,99,1),'THRESHOLD');
    this.appendValueInput('TEST').setCheck('Boolean').appendField('当前牌满足（可空）');
    this.appendStatementInput('CHILD').setCheck('action').appendField(seeks17.includes(k)?'依次执行 · 计算结果为序号':'每张入手后（可空）');return
   }
   if(k==='spend16'){
    r.appendField('若可能，花费').appendField(new B.FieldNumber(1,1,99,1),'N').appendField('指挥点');
    this.appendStatementInput('CHILD').setCheck('action').appendField('支付后');
    this.appendStatementInput('ALT').setCheck('action').appendField('不足时');return
   }
   if(k==='splash16'){
    r.appendField('对').appendField(dd(who12),'TARGET').appendField('及相邻目标造成').appendField(new B.FieldNumber(1,1,99,1),'N').appendField('点伤害');put(this,'TARGET','picked');
    row(this).appendField(dd(team),'LEFT').appendField(dd({visible:'不含隐蔽',all:'含隐蔽'}),'RIGHT');
    this.appendValueInput('TEST').setCheck('Boolean').appendField('当前目标满足（可空）');return
   }
   if(k==='pair16'){r.appendField(o.text);this.appendStatementInput('CHILD').setCheck('action').appendField('对当前牌');return}
   if(k.startsWith('swap16_')){r.appendField(o.text);return}
   if(o.group15&&(!k.endsWith('15')||k==='unlock15'))return group15Block(this,r,k,o);
   if(k.endsWith('15'))return action15(this,r,k,o);
   if(k.endsWith('14'))return action14(this,r,k,o,filter);
   if(k.startsWith('batch')){
    r.appendField(o.text.replace('#','')).appendField(dd(team),'LEFT').appendField(dd({board:'战场',front:'前线',support:'支援阵线'}),'ZONE');
    if(o.text.includes('#'))r.appendField(number(1),'N');
    if(k==='batchConvert')row(this).appendField('转换为').appendField(new Asset('card_unit_yak_9'),'ASSET').appendField('⌕');
    row(this).appendField(dd({any:'不限国家',...nations}),'NATION').appendField(dd({unit:'单位',...Object.fromEntries(Object.entries(filters).filter(([k])=>k!=='all'))}),'FILTER');
    row(this).appendField('费用 ≤').appendField(number(99),'THRESHOLD');return
   }
   if(k==='if13'){
    this.appendValueInput('TEST').setCheck('Boolean').appendField('如果');
    this.appendStatementInput('CHILD').setCheck('action').appendField('那么');
    this.appendStatementInput('ALT').setCheck('action').appendField('否则');return
   }else if(k==='aim13'){
    r.appendField('限定目标').appendField(dd(sides),'LEFT').appendField(dd({unit:"单位",...Object.fromEntries(Object.entries(filters).filter(([k])=>k!=="all"))}),'FILTER');
    row(this).appendField(dd({any:'不限国家',...nations}),'NATION').appendField(dd({any:'不限状态',damaged:'已受伤',pinned:'被压制',ground:'陆军',tankInf:'坦克或步兵',death:'具有亡计'}),'RIGHT').appendField('费用 ≤').appendField(number(99),'THRESHOLD')
   }else if(k==='chance13')r.appendField('有').appendField(number(50,0,100),'N').appendField('% 概率');
   else if(k==='repeat13')r.appendField('重复').appendField(number(2,1,12),'N').appendField('次');
   else if(k==='roll13')r.appendField('随机整数').appendField(number(1),'THRESHOLD').appendField('至').appendField(number(6),'N').appendField('→ 计算结果');
   else if(k==='scan'){
    r.appendField('遍历').appendField(dd(team),'LEFT').appendField(dd(zoneNames),'ZONE');filter(this)
   }else if(k==='calc'){
    r.appendField('计算').appendField(dd({...val10,...metrics}),'LEFT');
    row(this).appendField(dd({'+':'+','-':'−','×':'×',rev:'用右边数字减去左边数值'}),'REL').appendField(number(0),'N').appendField('最低为 0');
    this.setTooltip('在内部动作的数值框选「计算结果」。')
   }else if(k==='bind')r.appendField('记录').appendField(dd(items10),'TARGET');
   else if(k==='later'){
    r.appendField('等到第').appendField(new B.FieldNumber(1,1,99,1),'N').appendField(dd(when10),'TRIGGER');
    row(this).appendField('追踪').appendField(dd({none:'无',spawned:'刚生成的牌',picked:'指定单位',self:'自身',event:'事件对象'}),'TARGET');
    this.setTooltip('同一积木再次安排会替换上次记录。追踪单位离场后跳过。')
   }else if(k==='phase')r.appendField('若处于').appendField(dd({vet:'老兵形态',base:'普通形态'}),'LEFT');
   else if(k==='ref'){
    r.appendField('生成').appendField(new Asset('card_event_blast'),'ASSET').appendField('⌕');
    row(this).appendField('加入').appendField(dd(teams10),'LEFT').appendField(dd({hand:'手牌',deck:'牌库',board:'支援阵线'}),'ZONE');
    this.setTooltip('点击卡名搜索官方卡牌，指令和反制不能上场。')
   }else if(k==='twice'){
    r.appendField('开发').appendField(dd({enemy:'敌方',ally:'友方'}),'LEFT').appendField('牌库');
    row(this).appendField('选完再开发').appendField(dd(teams10),'RIGHT').appendField('牌库');
   }else r.appendField(o.text);
   if(nested10.includes(k))this.appendStatementInput('CHILD').setCheck('action').appendField(k==='upgrade'?'首次切换时':'执行')
  })
 }
}
const props10={SLOT:"slot",N:'n',LEFT:'left',RIGHT:'right',REL:'relation',TARGET:'target',ZONE:'zone',ASSET:'asset',FILTER:'filter',NATION:'nation',THRESHOLD:'threshold',TRIGGER:'trigger'};
function fill10(b,a){if(a.op==='price'&&a.test)b.getInput('TEST').connection.connect(createTest(a.test).outputConnection);if(['adjust3','afterAdjust3'].includes(a.op)){if(a.test)b.getInput('TEST').connection.connect(createTest(a.test).outputConnection);loadMath14(b,a.num14)}if(a.op==='damageFormula14'){if(a.test)b.getInput('TEST').connection.connect(createTest(a.test).outputConnection);loadMath14(b,a.num14)}for(const [k,v] of Object.entries(props10))put(b,k,a[v])}
function read10(b,op,key,depth){
 let a={op,n:1};
 for(const [k,v] of Object.entries(props10))if(b.getField(k))a[v]=['N','THRESHOLD'].includes(k)?+field(b,k):field(b,k);
 if(op==='splash16')a.zone='adjacent';
 if(op==='random14'&&['pool24','elite24'].includes(a.zone)&&a.left!=='any')fail('可用牌池不属于某一方，请将阵营改成双方。');
 if(op.startsWith('area15_')){
  if(a.zone!=='adjacent')delete a.target;
  if(field(b,'AMOUNT')==='expr14'){a.amount='expr14';a.num14=readNumber14(b.getInputTargetBlock('NUM14'))}
 }
 if(op==='copies14'&&!official[a.asset])fail('请选择要洗入的官方卡牌。');
 if(op==='repeatBy14'&&depth)fail('动态重复只能放在事件外层。');
 if([...params15,'afterAdjust3','adjust3','damageFormula14','math14','copies14','repeatBy14'].includes(op))a.num14=readNumber14(b.getInputTargetBlock('NUM14'));
 if(nested10.includes(op)){
  if(depth>=5)fail('最多嵌套五层。');
  a.children=readChain(b.getInputTargetBlock('CHILD'),key,depth+1);
  if(op==='spend16')a.alternate=readChain(b.getInputTargetBlock('ALT'),key,depth+1);
  if((!tutors17.includes(op)||seeks17.includes(op))&&!a.children.length&&!a.alternate?.length)fail('请在「'+ops[op].text+'」中放入动作。')
 }
 if(['while19','until19'].includes(op)&&!b.getInputTargetBlock('TEST'))fail('请插入循环条件。');
 if(op==='store19'&&!a.left)fail('请指定对象引用来源。');
 if(op==='light15'&&!b.getInputTargetBlock('TEST'))fail('请给手牌高亮插入条件。');
 if(b.getInput('TEST')&&b.getInputTargetBlock('TEST'))a.test=readTest(b.getInputTargetBlock('TEST'),1);
 if(op==='afterAdjust3'||op==='adjust3'||op==='damageFormula14')validate10([a],key);
 if(op==='if13'){a.test=readTest(b.getInputTargetBlock('TEST'),1);a.alternate=readChain(b.getInputTargetBlock('ALT'),key,depth+1)}
 if(op==='roll13'&&a.threshold>a.n)fail('随机数下限不能大于上限。');
 if(op==='repeat13'&&depth)fail('重复执行请直接放在事件或如果下面。');
 if((op==='scan'||areas14.includes(op)||op.startsWith('batch'))&&['support','front'].includes(a.zone)&&a.left==='any')fail('请选择一方阵营');
 if(op==='twice'&&(depth||key!=='OnPlayedFromHand'||b.getNextBlock()))fail('两阶段开发须放在部署或打出末尾。');
 if(op==='later'&&depth)fail('延迟执行需要连接在事件外层。');
 if(op==='price'&&!a.n)fail('光环数值不能为零。');
 if(op==='batchConvert'&&(!official[a.asset]||['order','countermeasure'].includes(official[a.asset].kind)))fail('群体转换需要单位牌。');
 if(op==='muster16'||op==='spawn16'){
  if(!official[a.asset]||['order','countermeasure'].includes(official[a.asset].kind))fail('召集或生成请选一张单位牌。');
  if(key==='OnOtherCardEnterPlay'||key.startsWith('enter16_'))fail('进场时无法再次召集单位。')
 }
 if(op==='ref'&&(!official[a.asset]||a.zone==='board'&&['order','countermeasure'].includes(official[a.asset].kind)))fail('引用无效，只有单位能加入支援阵线。');
 return a
}
function validate10(stack,key,scope={}){
 let spawned=false;
 for(const a of stack){
  if(['pool24','elite24'].includes(scope.zone)&&(!['copyHand15','copyDeck15','copyBottom15','copyBoard15'].includes(a.op)||a.target!=='item'))fail('可用牌池里的牌只能用复制积木加入手牌、牌库或战场。');
  validate15(a,key,scope);
  if(a.op==='duel'&&a.left)for(const role of [a.left,a.right]){
   if(role==='item'&&!scope.zone||role==='saved'&&!scope.saved||role==='picked'&&key!=='OnPlayedFromHand'||role==='event'&&!eventSpec24(key)?.obj||role==='other'&&!ev[key]?.other||role==='self'&&mode()!=='unit')fail('请为战斗选择当前时机可用的单位。')
  }
  checkNumber14(a.num14,key,scope);
  if(a.test){
   const filtering=a.op==='price'||a.op==='selectHand'||a.op==='aura'||tutors17.includes(a.op)||a.op==='splash16'||a.op.startsWith('area15_')||loops15.includes(a.op)||areas14.includes(a.op)||a.op==='adj14';
   const check=t=>{if(!t)return;verifyFlag16(t,key);if(['p15_exists','p15_none'].includes(t.kind))return;const q14=filtering?{...scope,zone:'board',list15:loops15.includes(a.op)||scope.list15}:scope;checkNumber14(t.x,key,q14);checkNumber14(t.y,key,q14);
    if(t.kind==='p14_result'&&!scope.calc)fail('请在计算、统计、随机整数或读取数字中比较计算结果。');
    if(['p14_fromAttack','p14_fromFight','p14_retaliation'].includes(t.kind)&&key!=='Modify14'&&key!=='OnOtherCardDealDamageAddDamage')fail('伤害来源请放在改写自身伤害中。');
    if(t.kind==='p14_damage'&&key!=='OnCardDealDamage'&&key!=='Modify14')fail('请在自身造成伤害时比较本次伤害。');
    if(who12[t.right])check({left:t.right});
    if(t.left==='item'&&!filtering&&!scope.zone||t.left==='saved'&&!scope.saved)fail('请将此条件放入遍历或记录积木内。');
    if(t.left==='picked'&&key!=='OnPlayedFromHand'||t.left==='event'&&!eventSpec24(key)?.obj||t.left==='other'&&!ev[key]?.other)fail('这个时机没有对应的条件对象。');
    check(t.a);check(t.b)
   };check(a.test)
  }
  if(response17.includes(a.op)&&ops[a.op].fn!==key)fail('请把动作放到「'+ev[ops[a.op].fn].text+'」里。');
  if(deckActs17.includes(a.op)&&scope.zone!=='deck')fail('请将此动作放入牌库筛选积木。');
  if(a.op==='store19'){
   if(a.left==='item'&&!scope.zone||a.left==='saved'&&!scope.saved||a.left==='picked'&&key!=='OnPlayedFromHand'||a.left==='event'&&!eventSpec24(key)?.obj||a.left==='other'&&!ev[key]?.other)fail('引用来源在当前事件或容器内不可用。')
  }
  const target=a.target,required=ops[a.op].where;
  if(required&&target==='item'&&scope.zone!=='list'&&scope.zone!==required&&!(required==='board'&&['front','support'].includes(scope.zone)))fail('请把「'+ops[a.op].text+'」放在'+zoneNames[required]+'遍历里。');
  if(a.op==='repeatDeploy'&&key==='OnPlayedFromHand'&&target==='self')fail('部署不能再次触发自己的部署。');
  if(['discard13','forceDiscard'].includes(a.op)&&key==='OnOtherCardDiscarded')fail('请避免重复触发弃牌。');
  if(scope.zone&&!['board','front','support'].includes(scope.zone)&&target==='item'&&['kill','hitUnit','pin','front'].includes(a.op))fail('该动作需要战场单位。');
  if(key==='OnOtherCardSpawnedInHand'&&a.op==='ref'&&a.zone==='hand'||key==='OnOtherCardDrawnFromDeck'&&a.op==='take')fail('该动作会再次触发手牌事件。');
  if(a.op==='take'&&scope.zone!=='deck')fail('请把抽取放在牌库遍历内。');
  if((target==='item'||a.left?.startsWith('item.'))&&!scope.zone)fail('当前牌需要放在遍历内。');
  if((target==='saved'||a.left?.startsWith('saved.'))&&!scope.saved)fail('记录对象需要放在记录或带追踪的延迟积木内。');
  if((a.amount==='calc'||a.right==='calc')&&!scope.calc)fail('计算结果需要放在计算积木内。');
  if(target==='spawned'&&!spawned)fail('请先在同一段生成手牌或单位。');
  if(target==='picked'&&key!=='OnPlayedFromHand')fail('指定单位只能在打出时使用。');
  if(target==='event'&&(!eventSpec24(key)?.obj||scope.later))fail('此处没有事件对象，请使用记录对象。');
  if(['phase','upgrade'].includes(a.op)&&mode()!=='unit')fail('形态只适用于单位。');
  if(produces23(a))spawned=true;
  if(a.children)validate10(a.children,a.op==='later'?a.trigger:ops[a.op]?.cat==='选择'&&a.op!=='choose'?'OnHandTargetSelected':key,{...scope,list15:scope.list15||loops15.includes(a.op)||['while19','until19'].includes(a.op),zone:seeks17.includes(a.op)?'deck':tutors17.includes(a.op)?'hand':a.op==='pair16'?'board':a.op==='peek15'?'deck':a.op==='drawList15'?'hand':loops15.includes(a.op)?'list':a.op==='hand14'?'hand':a.op==='deck14'?'deck':a.op==='adj14'?'board':a.op==='scan'||areas14.includes(a.op)&&!['count14','sum14'].includes(a.op)?a.zone:scope.zone,saved:a.op==='resolve19'||a.op==='recall14'||a.op==='bind'||a.op==='later'&&target!=='none'||scope.saved,calc:a.op==='area15_countKill17'||seeks17.includes(a.op)||['sum14','hand14','deck14','repeatBy14','calc','math14','roll13','count14','read14'].includes(a.op)||scope.calc,later:a.op==='later'||scope.later});
  if(a.alternate)validate10(a.alternate,key,scope)
 }
}
function words10(a,key){
 if(['muster16','spawn16'].includes(a.op))return teams10[a.left]+(a.op==='muster16'?'召集':'生成')+'「'+official[a.asset].title+'」至'+({near:'总部右侧',before:'总部左侧'}[a.zone]||zoneNames[a.zone])+(a.right==='blitz'?'并获得闪击':'');
 if(a.op==='lethal16')return '对'+who12[a.target]+'造成 '+a.n+' 点伤害，若因此消灭【'+a.children.map(x=>sentence(x,key)).join('，')+'】';
 if(a.op==='hitHQ16')return '对'+who12[a.target]+'及'+teams10[a.left]+'总部同时造成 '+a.n+' 点伤害';
 if(a.op==='split16'||a.op==='fall16')return '对'+teams10[a.left]+(a.right==='unit'?'单位':'单位和总部')+(a.op==='split16'?'逐点随机分配 '+a.n+' 点伤害':'随机连击，伤害从 '+a.n+' 递减到 1');
 if(a.op==='addTag17'||a.op==='dropTag17')return '为'+who12[a.target]+ops[a.op].text+'「'+traits[a.right]+'」';
 if(response17.includes(a.op)||deckActs17.includes(a.op))return ops[a.op].text;
 if(tutors17.includes(a.op))return teams10[a.left]+ops[a.op].text+' ×'+a.n+' '+(nations[a.nation]||'')+filter10[a.filter]+(a.threshold<99?' 费用≤'+a.threshold:'')+(a.test?'，满足「'+predicate(a.test)+'」':'')+(a.children?.length?(seeks17.includes(a.op)?'，依次【':'，每张入手后【')+a.children.map(x=>sentence(x,key)).join('，')+'】':'');
 if(a.op==='spend16')return '若可能，花费 '+a.n+' 指挥点'+(a.children.length?'【'+a.children.map(x=>sentence(x,key)).join('，')+'】':'')+(a.alternate?.length?'，否则【'+a.alternate.map(x=>sentence(x,key)).join('，')+'】':'');
 if(a.op==='pair16')return '对 A、B 依次执行【'+a.children.map(x=>sentence(x,key)).join('，')+'】';
 if(a.op.startsWith('swap16_'))return ops[a.op].text;
 if(a.op==='splash16')return '对'+who12[a.target]+'及相邻目标中的'+team[a.left]+(a.test?'符合「'+predicate(a.test)+'」的':'')+'目标造成 '+a.n+' 点伤害';
 if(a.op==='area15_countKill17')return areaWords15(a)+'【'+a.children.map(x=>sentence(x,key)).join('，')+'】';
 if(ops[a.op].phase19){
  let s=ops[a.op].text+(who12[a.target]||'')+(a.slot||'');
  if(a.op==='store19')s+='指向'+who12[a.left];
  if(a.op==='copy19')s+='覆盖到'+a.right;
  if(a.test)s+='（'+predicate(a.test)+'）';
  if(a.num14)s+=(a.op==='index19'?'序号':a.op==='while19'||a.op==='until19'?'最多':' ')+numberText14(a.num14);
  return s+(a.children?'【'+a.children.map(x=>sentence(x,key)).join('，')+'】':'')
 }
 if(ops[a.op].group15&&(!a.op.endsWith('15')||a.op==='unlock15'))return areaWords15(a);
 if(a.op.endsWith('15'))return words15(a,key);
 if(a.op==='afterAdjust3')return (a.test?'若'+predicate(a.test)+'，':'')+'重定向后伤害增加 '+numberText14(a.num14);
 if(a.op==='adjust3')return (a.test?'若'+predicate(a.test)+'，':'')+'伤害增加 '+numberText14(a.num14)+(a.right==='late'?'（末尾复算）':'');
 if(a.op==='damageFormula14')return (a.test?'若'+predicate(a.test)+'，':'')+'改为'+numberText14(a.num14)+'点伤害';
 if(a.op.endsWith('14'))return words14(a,key);
 let t=ops[a.op].text;
 const group=(a.nation==='any'?'':nations[a.nation])+filter10[a.filter]+(a.threshold<99?'（费用≤'+a.threshold+'）':'');
 if(a.op==='scan'&&a.zone==='board'&&a.filter==='unit'&&a.nation==='any'&&a.threshold===99&&a.children.length===1){
  const v=a.children[0],h=v.children?.[0];
  if(v.op==='calc'&&v.left==='item.op'&&v.children.length===1&&h.op==='hitUnit'&&h.amount==='calc'&&h.target==='item'){
   const expr=v.relation==='+'&&v.n===0?'':v.relation+v.n;
   return '对'+(a.left==='any'?'双方':team[a.left])+'每个单位造成等于其行动费'+expr+'的伤害';
  }
 }
 if(a.op.startsWith('batch'))return (a.left==='any'?'双方':team[a.left])+zoneNames[a.zone]+group+' · '+ops[a.op].text.replace('#',a.n)+(a.op==='batchConvert'?'为「'+official[a.asset].title+'」':'');
 if(a.op==='if13')return '若'+predicate(a.test)+'【'+a.children.map(x=>sentence(x,key)).join('，')+'】'+(a.alternate?.length?'，否则【'+a.alternate.map(x=>sentence(x,key)).join('，')+'】':'');
 if(a.op==='aim13')return '限定'+sides[a.left]+' '+(nations[a.nation]||'')+filter10[a.filter]+({any:'',damaged:' · 已受伤',pinned:' · 被压制',ground:' · 陆军',tankInf:' · 坦克或步兵',death:' · 具有亡计'})[a.right]+(a.threshold<99?' ≤'+a.threshold+'费':'');
 if(a.op==='roll13')t='随机取 '+a.threshold+' 至 '+a.n+' 的整数';
 if(a.op==='chance13')t='有 '+a.n+'% 概率';
 if(a.op==='repeat13')t='重复 '+a.n+' 次';
 if(a.op==='scan')t='遍历'+(a.left==='any'?'双方':team[a.left])+zoneNames[a.zone]+group;
 if(a.op==='bind')t='记录'+items10[a.target];
 if(a.op==='calc')t='计算'+(a.relation==='rev'?a.n+'−'+label10(a.left):label10(a.left)+a.relation+a.n);
 if(a.op==='later')t='第'+(a.n||1)+when10[a.trigger]+(a.target==='none'?'':'追踪'+items10[a.target]);
 if(a.op==='phase')t=a.left==='vet'?'老兵形态':'普通形态';
 if(a.op==='ref')t='将「'+official[a.asset]?.title+'」加入'+teams10[a.left]+zoneNames[a.zone];
 if(a.op==='twice')t='先开发'+teams10[a.left]+'牌库，选完再开发'+teams10[a.right]+'牌库';
 if(a.op==='power')t='指挥点槽≤'+a.threshold+' 时造成 '+a.n+' 倍伤害';
 if(a.op==='price')t='友方'+zoneNames[a.zone]+group+(a.test?'且'+predicate(a.test):'')+'费用'+(a.n>0?'+':'')+a.n;
 if(a.op==='limit')t='友方'+group+'受到的对战伤害至多为 '+a.n;
 return t+(a.children?'【'+a.children.map(x=>sentence(x,key)).join('，')+'】':'')
}
