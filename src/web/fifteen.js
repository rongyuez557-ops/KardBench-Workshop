const zones15={board:'战场',hand:'手牌',deck:'牌库',front:'前线',support:'支援阵线'},gateKinds15={unit:'单位',either:'单位或总部',hq:'总部'};
const loops15=['reverse19','index19','loop15','index15','pick15','thisTurn15','lastTurn15','battle15','deadTurn15','deadBattle15','drawList15','peek15'];
const params15=['set19','add19','index19','while19','until19','inc15','replace15'];
const memory15={num:'数字',flag:'标记',id:'对象',list:'列表'};
const marker15=['p15_any','p15_empty','p15_recorded','p15_first','p15_last'];
function condition15(b,k,v){
 const r=b.appendDummyInput();
 if(k==='p15_exists'||k==='p15_none'){
  r.appendField(k==='p15_exists'?'存在':'不存在').appendField(dd(team),'SIDE').appendField(dd(zones15),'RIGHT');
  b.appendValueInput('A').setCheck('Boolean').appendField('当前牌满足（可空）');return
 }
 if(k.startsWith('p15_tag')||k==='p15_front'||k==='p15_support'){r.appendField(dd(who12),'SIDE').appendField(v);return}
 if(!marker15.includes(k)){r.appendField(dd(who12),'SIDE');put(b,'SIDE','self')}
 r.appendField(v);
 if(!['p15_first','p15_last'].includes(k))r.appendField(dd(slots14),'SLOT')
}
function action15(b,r,k,o){
 r.appendField(o.text);if(k==='log15'||k==='logSelf15')return;
 const choose=()=>{r.appendField(dd(who12),'TARGET');put(b,'TARGET','self')};
 const slot=()=>r.appendField(dd(slots14),'SLOT');
 const count=(max=99)=>r.appendField(new B.FieldNumber(1,1,max,1),'N');
 if(k==='gate15'||k==='light15'){
  if(k==='gate15')r.appendField(dd(team),'LEFT').appendField(dd(gateKinds15),'RIGHT');
  b.appendValueInput('TEST').setCheck('Boolean').appendField(k==='gate15'?'且指定目标满足（可空）':'若');return
 }
 if(loops15.includes(k)){
  if(['index15','pick15','loop15'].includes(k))slot();
  if(k==='index15'){r.appendField('第');count();r.appendField('张')}
  if(['drawList15','peek15'].includes(k))r.appendField(dd(teams10),'LEFT');
  if(k==='drawList15'){count(10);r.appendField('张')}
  b.appendValueInput('TEST').setCheck('Boolean').appendField('符合条件（可空）');
  b.appendStatementInput('CHILD').setCheck('action').appendField('对当前牌');
 }else if(k==='clear15')slot();
 else if(!['break15','skip15'].includes(k)){
  choose();
  if(k.startsWith('copy'))r.appendField('接收方').appendField(dd(teams10),'LEFT');
  else if(k!=='pull15'){
   if(k==='erase15')r.appendField(dd(memory15),'RIGHT');
   slot();
   if(params15.includes(k))b.appendValueInput('NUM14').setCheck('Number').appendField('数值')
  }
 }
}
function words15(a,key){
 const label=ops[a.op].text;
 if(a.op==='gate15')return '限定'+team[a.left]+gateKinds15[a.right]+(a.test?'且'+predicate(a.test):'');
 if(a.op==='light15')return '高亮条件为'+predicate(a.test);
 let text=label+(who12[a.target]||'')+(team[a.left]||'')+(memory15[a.right]||'')+(a.slot||'');
 if(a.op==='index15')text='取列表'+a.slot+'第'+a.n+'张';
 if(a.op==='drawList15')text=team[a.left]+'抽'+a.n+'张并逐张处理';
 if(a.num14)text+=' '+numberText14(a.num14);
 if(a.test)text+='，若'+predicate(a.test);
 return text+(a.children?'【'+a.children.map(x=>sentence(x,key)).join('，')+'】':'')
}
function validate15(a,key,scope){
 if(['skip15','break15'].includes(a.op)&&!scope.list15)fail('停止或跳过需要放在列表遍历或条件循环中。');
 if(key==='OnOtherCardDrawnFromDeck'&&['drawList15','pull15'].includes(a.op))fail('抽牌事件不能再次抽牌。');
 if(key==='OnOtherCardSpawnedInHand'&&a.op==='copyHand15'||key==='OnOtherCardEnterPlay'&&a.op==='copyBoard15')fail('该复制会再次触发当前事件。');
}
