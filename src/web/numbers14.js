let numDefs14={};
function defineNumbers14(){
 for(const [k,o] of Object.entries(numDefs14))register('n_'+k,o.phase19?o.group15:'算式',o.text+' '+(k==='metric14'?Object.values(metrics).map(m=>m.text).join(' '):''),function(){
  this.setOutput(true,'Number');
  if(o.binary){
   this.appendValueInput('X').setCheck('Number');
   this.appendValueInput('Y').setCheck('Number').appendField(o.symbol);
   return
  }
  const row=this.appendDummyInput();
  if(k==='n19_var'){row.appendField(o.text).appendField(dd(slots14),'SLOT');return}
  if(k==='n19_id'||k==='n19_flag'){row.appendField(dd(who12),'ROLE').appendField(o.text);put(this,'ROLE','self');if(k==='n19_flag')row.appendField(dd(slots14),'SLOT');return}
  if(k==='n16_A'||k==='n16_B'){row.appendField('目标 '+k.slice(-1)).appendField(dd(attrs14),'ATTR');return}
  if(k==='n15_count'){
   row.appendField('统计').appendField(dd(team),'ROLE').appendField(dd(zones15),'ATTR');
   this.appendValueInput('MATCH').setCheck('Boolean').appendField('当前牌满足（可空）');return
  }
  if(k==='n15_size')row.appendField('列表').appendField(dd(slots14),'SLOT').appendField('长度');
  else if(k==='literal14')row.appendField(new B.FieldNumber(1,0,999,1),'N');
  else if(k==='metric14')row.appendField(dd(metrics),'METRIC');
  else if(k==='baseCost14'||k==='n17_keywords'||k==='ks3_armor'){row.appendField(dd(who12),'ROLE').appendField(o.text);put(this,'ROLE','self')}
  else if(k==='stat14'){
   row.appendField(dd(who12),'ROLE').appendField(dd(attrs14),'ATTR');put(this,'ROLE','self')
  }else if(k==='mem14'){
   row.appendField(dd(who12),'ROLE').appendField('记录的数字').appendField(dd(slots14),'SLOT');put(this,'ROLE','self')
  }else row.appendField(o.text);
 })
}
function numberBlock14(x){
 const b=make('n_'+x.kind);if(x.filter)b.getInput('MATCH').connection.connect(createTest(x.filter).outputConnection);
 for(const key of ['n','role','slot','metric','attr'])put(b,key.toUpperCase(),x[key]);
 for(const key of ['x','y'])if(x[key])b.getInput(key.toUpperCase()).connection.connect(numberBlock14(x[key]).outputConnection);
 return b
}
function readNumber14(b,level=0){
 if(!b||!b.type.startsWith('n_'))fail('请从「算式」拖入数字或数值积木，补齐算式空位。');
 if(level>7)fail('算式最多套八层。');
 const x={kind:concrete20(b).slice(2)};if(b.getInput('MATCH')&&b.getInputTargetBlock('MATCH'))x.filter=readTest(b.getInputTargetBlock('MATCH'),1);
 for(const key of ['n','role','slot','metric','attr'])if(b.getField(key.toUpperCase()))x[key]=key==='n'?+field(b,'N'):field(b,key.toUpperCase());
 for(const key of ['x','y'])if(b.getInput(key.toUpperCase()))x[key]=readNumber14(b.getInputTargetBlock(key.toUpperCase()),level+1);
 return x
}
function numberText14(x){
 const o=numDefs14[x.kind];
 if(o.phase19)return (who12[x.role]||'')+o.text+(x.slot||'');
 if(o.binary)return '（'+numberText14(x.x)+o.symbol+numberText14(x.y)+'）';
 if(x.kind==='n16_A'||x.kind==='n16_B')return '目标 '+x.kind.slice(-1)+attrs14[x.attr];
 if(x.kind==='n15_count')return team[x.role]+zones15[x.attr]+(x.filter?'中'+predicate(x.filter):'')+'的牌数';
 if(x.kind==='n15_size')return '列表'+x.slot+'长度';
 if(x.kind==='literal14')return String(x.n);
 if(x.kind==='metric14')return metrics[x.metric].text;
 if(x.kind==='baseCost14'||x.kind==='n17_keywords'||x.kind==='ks3_armor')return who12[x.role]+o.text;
 if(x.kind==='stat14')return who12[x.role]+attrs14[x.attr];
 if(x.kind==='mem14')return who12[x.role]+'记录的数字 '+x.slot;
 return o.text
}
function checkNumber14(x,key,scope={}){
 if(!x)return;
 const cb16=ev[key]?.fn||key;
 const need16={ks3_spent:['OnOtherCardOperationKreditsSpent','OnOperationKreditsSpent','OnAfterOtherCardAttacks','OnAfterAttack','OnMoveToFrontline','OnOtherCardMoveToFrontline'],n16_A:['OnPlayedFromHand'],n16_B:['OnPlayedFromHand'],n16_damage:['OnOtherCardDealDamageAddDamage','OnReceiveDamage','OnCardDealDamage','OnOtherCardReceiveDamage','OnOtherCardDealDamage'],n16_delta:['OnAfterOtherCardChangeAttack'],n16_gained:['OnAfterGainDefense','OnAfterOtherCardGainDefense']};
 if(need16[x.kind]&&!need16[x.kind].includes(cb16))fail('此处无法读取'+numDefs14[x.kind].text);
 if(x.kind==='n15_index'&&!scope.list15)fail('当前序号需要列表遍历。');
 if(x.kind==='result14'&&!scope.calc)fail('请在产生计算结果的容器中使用「计算结果」。');
 if(x.kind==='eventDamage14'&&key!=='OnCardDealDamage'&&key!=='Modify14')fail('本次伤害值只能在自身造成伤害时使用。');
 if(x.role==='item'&&!scope.zone||x.role==='saved'&&!scope.saved)fail('算式需要遍历中的当前牌或记录对象。');
 if(x.role==='picked'&&key!=='OnPlayedFromHand'||x.role==='event'&&!eventSpec24(key)?.obj||x.role==='other'&&!ev[key]?.other)fail('这个时机没有所选的算式对象。');
 checkNumber14(x.x,key,scope);checkNumber14(x.y,key,scope)
}
function fieldsMath14(b,v){
 if(v==='expr14'&&!b.getInput('NUM14'))b.appendValueInput('NUM14').setCheck('Number').appendField('数值');
 if(v!=='expr14'&&b.getInput('NUM14'))b.removeInput('NUM14');
 b.getField('N').setVisible(v==='constant');if(b.rendered)b.queueRender();return v
}
function loadMath14(b,x){b.getInput('NUM14').connection.connect(numberBlock14(x).outputConnection)}
function mathTest14(b){
 b.appendValueInput('X').setCheck('Number').appendField('比较');
 b.appendValueInput('Y').setCheck('Number').appendField(dd(cmp14),'OP')
}
