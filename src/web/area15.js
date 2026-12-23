const areaZones15={board:'场上单位',both:'战场含总部',backHQ:'支援阵线含总部',front:'前线',support:'支援阵线',adjacent:'相邻目标',hand:'手牌',deck:'牌库'};
const areaNumbers15=['area15_hit','area15_hp','area15_loss'];
const restrict15={'0':'无法抽牌','1':'无法增加指挥点槽','2':'无法使用指令','3':'无法部署单位','4':'陆军无法攻击','5':'手牌不会被弃掉'};
function group15Block(b,r,k,o){
 if(k.startsWith('lock15_')||k==='unlock15'){
  r.appendField(dd(teams10),'LEFT').appendField(o.text);put(b,'LEFT','enemy');
  if(k==='unlock15')r.appendField(dd(restrict15),'RIGHT');
  else r.appendField(new B.FieldNumber(1,1,9999,1),'N').appendField('回合');return
 }
 if(k.startsWith('flag')){
  r.appendField(dd(who12),'TARGET').appendField(o.text);put(b,'TARGET','self');
  b.appendDummyInput().appendField('致命、溢出仅标记，需配合伤害事件');
  return
 }
 const zones={...areaZones15};
 if(k!=='area15_collect'){delete zones.hand;delete zones.deck;if(k!=='area15_hit'){delete zones.both;delete zones.backHQ}}
 r.appendField(o.text.replace('#','')).appendField(dd(team),'LEFT').appendField(dd(zones),'ZONE');
 r.appendField(dd({visible:'不含隐蔽',all:'含隐蔽'}),'RIGHT');
 const line=b.appendDummyInput('CENTER').appendField('以').appendField(dd(who12),'TARGET').appendField('为中心');
 put(b,'TARGET','self');
 line.setVisible(false);b.getField('ZONE').setValidator(v=>{line.setVisible(v==='adjacent');if(b.rendered)b.queueRender();return v});
 if(areaNumbers15.includes(k)){
  const input=b.appendDummyInput();
  input.appendField(dd({constant:'固定值',expr14:'插入算式'}),'AMOUNT').appendField(new B.FieldNumber(1,0,99,1),'N');
  b.getField('AMOUNT').setValidator(v=>fieldsMath14(b,v))
 }
 if(k==='area15_collect')b.appendDummyInput().appendField('保存到列表').appendField(dd(slots14),'SLOT');
 if(k==='area15_convert')b.appendDummyInput().appendField('转为').appendField(new Asset13('card_unit_m4_sherman'),'ASSET').appendField('⌕');
 b.appendValueInput('TEST').setCheck('Boolean').appendField('当前牌满足（可空）');
 if(k==='area15_countKill17')b.appendStatementInput('CHILD').setCheck('action').appendField('有目标时执行 · 计算结果为目标数')
}
function areaWords15(a){
 const label=ops[a.op].text;
 if(a.op.startsWith('area15_'))return team[a.left]+(a.zone==='adjacent'?who12[a.target]+'的':'')+areaZones15[a.zone]+(a.test?'中符合「'+predicate(a.test)+'」的牌':'')+'，'+label.replace('#',a.num14?numberText14(a.num14):a.n)+(a.slot||'')+(a.asset?official[a.asset]?.title:'');
 if(a.op.startsWith('flag'))return who12[a.target]+label;
 return team[a.left]+label+(a.op==='unlock15'?restrict15[a.right]:a.n+'回合')
}
