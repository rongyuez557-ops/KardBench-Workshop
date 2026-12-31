const slots14={A:'A',B:'B',C:'C',D:'D',E:'E',F:'F',G:'G',H:'H'},attrs14={atk:'攻击',hp:'防御',cost:'费用',op:'行动费'};
const cmp14={'=':'＝','!=':'≠','<':'＜','>':'＞','<=':'≤','>=':'≥'};
const areas14=['sum14','sample14','sampleKill14','each14','random14','first14','count14','max14','min14'];
const nest14=['math14','hand14','deck14','repeatBy14',...areas14.filter(k=>k!=='sampleKill14'),'adj14','recall14','read14'];
const stat14=['p14_atk','p14_hp','p14_op','p14_cost','p14_memory'];
function condition14(b,k,v){
 if(['p14_fromAttack','p14_fromFight','p14_retaliation'].includes(k)){b.appendDummyInput().appendField(v);return}
 if(k==='p14_math')return mathTest14(b);
 const r=b.appendDummyInput();
 if(['p14_result','p14_damage'].includes(k)){r.appendField(v).appendField(dd(cmp14),'OP').appendField(new B.FieldNumber(1,0,999,1),'N');return}
 if(k==='p14_topNavy'){r.appendField(dd(teams10),'SIDE').appendField(v);return}
 r.appendField(dd(who12),'SIDE');put(b,'SIDE','self');
 if(k.startsWith('p14_same')){r.appendField('与').appendField(dd(who12),'RIGHT').appendField(v);return}
 r.appendField(v);
 if(k==='p14_name')r.appendField(new Asset13('card_unit_m4_sherman'),'RIGHT').appendField('⌕');
 if(k==='p14_faction')r.appendField(dd({...nations,Neutral:'中立'}),'RIGHT');
 if(['p14_mark','p14_memory'].includes(k))r.appendField(dd(slots14),'SLOT');
 if(stat14.includes(k)){
  r.appendField(dd(cmp14),'OP').appendField(dd({num:'固定值',...who12}),'RIGHT').appendField(new B.FieldNumber(1,0,999,1),'N').appendField(dd(attrs14),'ATTR');
  const toggle=v=>{b.getField('N').setVisible(v==='num');b.getField('ATTR').setVisible(v!=='num');if(b.rendered)b.queueRender();return v};
  b.getField('RIGHT').setValidator(toggle);toggle('num')
 }
}
function describe14(t){
 if(['p14_fromAttack','p14_fromFight','p14_retaliation'].includes(t.kind))return predNames[t.kind];
 if(t.kind==='p14_name')return who12[t.left]+'是「'+official[t.right]?.title+'」';
 if(['p14_result','p14_damage'].includes(t.kind))return predNames[t.kind]+cmp14[t.op]+t.n;
 let s=(who12[t.left]||team[t.left])+predNames[t.kind]+(t.slot||'');
 if(t.kind.startsWith('p14_same'))return who12[t.left]+'与'+who12[t.right]+predNames[t.kind];
 if(t.kind==='p14_faction')s+=(t.right==='Neutral'?'中立':nations[t.right]);
 if(stat14.includes(t.kind))s+=cmp14[t.op]+(t.right&&t.right!=='num'?who12[t.right]+attrs14[t.attr]:t.n);
 return s
}
function action14(b,r,k,o,filter){
 if(k==='copies14'){
  r.appendField('洗入').appendField(dd(teams10),'LEFT').appendField('牌库').appendField(new Asset13('card_unit_4th_alpini_regiment'),'ASSET').appendField('⌕');
  b.appendValueInput('NUM14').setCheck('Number').appendField('张数（最多 40）');return
 }
 if(k==='repeatBy14'){
  r.appendField('按算式重复（最多 12 次）');b.appendValueInput('NUM14').setCheck('Number');b.appendStatementInput('CHILD').setCheck('action').appendField('执行');return
 }
 if(k==='deck14'||k==='hand14'){
  r.appendField('依次检查').appendField(dd(teams10),'LEFT').appendField(dd(k==='deck14'?{start:'牌顶',end:'牌底'}:{start:'手牌左侧',end:'手牌右侧'}),'RIGHT');
  b.appendDummyInput().appendField('第').appendField(new B.FieldNumber(1,1,99,1),'THRESHOLD').appendField('张起，共').appendField(new B.FieldNumber(1,1,99,1),'N').appendField('张');
  b.appendStatementInput('CHILD').setCheck('action').appendField('对当前牌');return
 }
 if(k==='math14'){r.appendField('计算算式');b.appendValueInput('NUM14').setCheck('Number');b.appendStatementInput('CHILD').setCheck('action').appendField('用计算结果');return}
 if(areas14.includes(k)){
  r.appendField(o.text).appendField(dd(team),'LEFT').appendField(dd(k==='sampleKill14'?{board:'战场',support:'支援阵线',front:'前线'}:k==='random14'?{...zoneNames,pool24:'可用牌池',elite24:'可用精英牌池'}:zoneNames),'ZONE');put(b,'ZONE','board');filter(b);
  if(k==='sum14')b.appendDummyInput().appendField('合计').appendField(dd(attrs14),'REL');
  if(k.startsWith('sample'))b.appendDummyInput().appendField('至多').appendField(new B.FieldNumber(2,1,99,1),'N').appendField('张');
  if(['max14','min14'].includes(k))b.appendDummyInput().appendField('比较').appendField(dd(attrs14),'REL').appendField('并列取首张');
 }else{
  r.appendField(o.text);
  if(!['recall14','forget14'].includes(k)){r.appendField(dd(who12),'TARGET');put(b,'TARGET','self')}
  if(k!=='adj14')r.appendField(dd(slots14),'SLOT');
  if(k==='flag14')r.appendField(dd({on:'开启',off:'关闭'}),'RIGHT');
  if(['write14','add14'].includes(k)){
   r.appendField(dd({num:'固定值',calc:'计算结果'}),'RIGHT').appendField(new B.FieldNumber(1,0,99,1),'N');
   b.getField('RIGHT').setValidator(v=>{b.getField('N').setVisible(v==='num');if(b.rendered)b.queueRender();return v})
  }
 }
 if(areas14.includes(k)||k==='adj14')b.appendValueInput('TEST').setCheck('Boolean').appendField('且满足（可空）');
 if(nest14.includes(k))b.appendStatementInput('CHILD').setCheck('action').appendField(['count14','sum14','read14'].includes(k)?'用计算结果':k==='recall14'?'对记录对象':'对当前牌');
}
function words14(a,key){
 let s=ops[a.op].text;
 if(a.op==='copies14')return '将'+numberText14(a.num14)+'张「'+official[a.asset]?.title+'」洗入'+team[a.left]+'牌库';
 if(a.op==='repeatBy14')return '重复'+numberText14(a.num14)+'次【'+a.children.map(x=>sentence(x,key)).join('，')+'】';
 if(['hand14','deck14'].includes(a.op))return team[a.left]+(a.op==='deck14'?(a.right==='start'?'牌顶':'牌底'):(a.right==='start'?'手牌左侧':'手牌右侧'))+'起第'+a.threshold+'张开始，共'+a.n+'张【'+a.children.map(x=>sentence(x,key)).join('，')+'】';
 if(a.op.startsWith('sample'))s+=' '+a.n+' 张';
 if(a.op==='math14')return s+numberText14(a.num14)+'【'+a.children.map(x=>sentence(x,key)).join('，')+'】';
 if(areas14.includes(a.op))s+=' · '+({pool24:'可用牌池',elite24:'可用精英牌池'}[a.zone]||team[a.left]+zoneNames[a.zone])+(nations[a.nation]||'')+filter10[a.filter]+(a.threshold<99?' 费用≤'+a.threshold:'')+(attrs14[a.relation]?' 按'+attrs14[a.relation]:'');
 else s+=(who12[a.target]||'')+(a.slot||'');
 if(a.right)s+=({on:'开启',off:'关闭',calc:'计算结果',num:a.n})[a.right];
 if(a.test)s+='且'+predicate(a.test);
 return s+(a.children?'【'+a.children.map(x=>sentence(x,key)).join('，')+'】':'')
}
