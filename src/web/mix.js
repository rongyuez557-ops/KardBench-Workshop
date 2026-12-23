'use strict';
function blockName17(id){
 if(id.startsWith('trait.'))return traits[id.slice(6)]||id;
 if(id==='branch')return '如果';
 if(id==='compare')return '比较';
 const k=id.slice(2);
 return ({a:ops[k]?.text,e:ev[k]?.text,p:predNames[k],n:numDefs14[k]?.text})[id[0]]||k
}
function blockKey17(b){return b.type==='trait12'?'trait.'+b.getFieldValue('TRAIT'):concrete20(b)}
function focusMatch17(next=false){
 if($('filter12').value!=='matching17')return;
 const id=$('matching17').dataset.block;
 const hits=bench12.getAllBlocks(true).filter(b=>blockKey17(b)===id);
 if(!hits.length)return tell12('官方画布中有此积木，当前本机设计中没有找到。');
 const pos=next?(hits.findIndex(x=>x.id===selected12[bench12.id])+1)%hits.length:0;
 const b=hits[pos];b.select();selected12[bench12.id]=b.id;bench12.centerOnBlock(b.id);
 tell12('已定位「'+blockName17(id)+'」 '+(pos+1)+' / '+hits.length+(hits.length>1?'，再点「找同积木」定位下一处。':'，可以直接存入背包。'))
}
function lookupBlock17(){
 const b=bench12.getBlockById(selected12[bench12.id])||B.getSelected?.();
 if(!b||b.workspace!==bench12||!(/^[apen]_/.test(b.type)||['trait12','branch','compare'].includes(b.type)))return tell12('先点选普通动作、条件、算式、事件或自带词条。',true);
 const key=blockKey17(b);
 if($('filter12').value==='matching17'&&$('matching17').dataset.block===key)return focusMatch17(true);
 const matches=Object.values(book12).filter(x=>x.blocks17?.includes(key));
 if(!matches.length)return tell12('当前版本还没有用到这块积木的官方示例。',true);
 const opt=$('matching17');opt.dataset.block=key;opt.hidden=false;opt.textContent='同积木 · '+blockName17(key);
 $('filter12').value='matching17';$('search12').value='';listing12();
 tell12('官方原始画布中有 '+matches.length+' 张用到「'+blockName17(key)+'」，其中 '+matches.filter(x=>x.compiled).length+' 张通过整牌编译。切回「全部蓝图」取消筛选。')
}
let preview12=null,book12,bench12,current12,selected12={},pending12=0,opening12=false;
const user25='local25',key12='kb25.'+user25+'.work.',pack12='kb25.'+user25+'.pack',labels12={item:'当前牌',ally:'我方',enemy:'敌方',allyHQ:'我方总部',enemyHQ:'敌方总部',self:'自身',picked:'指定目标',event:'事件对象',other:'关联对象',spawned:'刚召唤的牌'};
function tell12(t,err=false){$('note12').textContent=t;$('note12').style.color=err?'#9f380e':'#176454'}
function scoped12(fn){
 const old=ws,prior=preview12;ws=bench12;preview12=current12.card;
 try{return fn()}finally{ws=old;preview12=prior}
}
function init12(){
 document.body.insertAdjacentHTML('beforeend',`<style>
 #mix12{padding:0;width:96vw;height:94vh;max-width:none;max-height:none;border:none;border-radius:16px;color:#172b44;background:#fff;overflow:hidden}
 #mix12::backdrop{background:#091b32aa}#mix12[open]{display:grid;grid-template-columns:258px 1fr;grid-template-rows:56px 1fr}
 #mix12 header{grid-column:1/-1;padding:0 15px;height:56px;gap:7px}#mix12 header button{padding:7px 10px}
 #browse12{display:flex;flex-direction:column;border-right:1px solid #d3dce8;min-height:0}
 #search12{padding:10px;margin:12px;border:1px solid #b5c6dc;border-radius:7px}
 #list12{overflow:auto;flex:1}#list12 button{display:block;text-align:left;width:100%;border-radius:0;border:0;border-bottom:1px solid #e8eef5;padding:11px 16px;background:white;color:#193650;white-space:normal}
 #list12 button:hover,#list12 .on{background:#e8f3ff;border-left:4px solid #2773c6;padding-left:12px}
 #list12 small{display:block;font-weight:400;color:#5c718b;margin-top:4px}
 #panel12{display:flex;min-height:0;min-width:0;flex-direction:column}#board12{flex:1;min-height:0;position:relative}
 #desc12{padding:12px 16px;line-height:1.6;max-height:116px;overflow:auto;background:#f2f7fd;font-size:14px}
 #desc12 b{margin-right:12px}#note12{padding:10px 14px;font-size:13px}
 #tools12{padding:8px 12px;display:flex;gap:7px;align-items:center;flex-wrap:wrap}#tools12 button{font-size:13px;padding:6px 9px}
 #tools12 a{color:#2967ae}#tools12 span{font-size:12px;color:#94511a}
 </style><dialog id="mix12"><header><strong>官方牌积木</strong><span id="count12"></span><i></i>
 <button id="copy12">存一块</button><button id="chain12">存整串</button><button id="paste12">取出积木</button>
 <button id="send12">加入当前牌</button><button id="apply12" class="green">整牌展开</button><button id="close12">返回</button></header>
 <div id="browse12"><input id="search12" placeholder="卡名、积木、词条、国家、牌组码"><select id="filter12" style="margin:0 12px 10px;padding:8px;border-radius:7px"><option value="">全部蓝图</option><option id="matching17" value="matching17" hidden>同积木</option><option value="winter">战火号召</option><option value="reuse25">二十五期 · 新组合和词条修正（38）</option><option value="reuse24">二十四期 · 现有积木组合（79）</option><option value="reuse23">二十三期 · 现有积木组合（121）</option><option value="reuse22">二十二期 · 现有积木组合（126）</option><option value="reuse21">二十一期 · 现有积木组合（288）</option><option value="reuse19">十九期 · 复用旧积木（48）</option><option value="hand18">手牌与预报 · 13 张</option><option value="added17">十七至十八期组合</option><option value="uses17">含十七至十八期积木</option><option value="added16">十六期组合</option><option value="uses16">含十六期积木</option><option value="new16">十六期补录</option><option value="extra">特殊卡</option><option value="hq">总部</option><option value="misc">其他资产</option><option value="core">原卡表</option><option value="code16">仅码表 · 无同名蓝图</option><option value="added15">十五期组合</option><option value="uses15">含十五期积木</option><option value="added14">十四期组合</option><option value="uses14">含十四期积木</option><option value="added13">十三期组合</option><option value="pending22">待转换（不含战役）</option><option value="campaign22">已跳过的战役牌</option><option value="compiled">已通过整牌编译</option><option value="actions">含普通动作</option><option value="draft">已保存设计</option></select><div id="list12"></div></div>
 <div id="panel12"><div id="desc12"></div><div id="tools12"><button id="new12" style="color:#0b6f59">＋ 普通积木</button><button id="find17" title="点选一块积木，查看还有哪些官方牌使用它">找同积木</button><button id="locate12">定位待转换</button><button id="undo12">撤销</button><button id="fit12">全部可见</button><button id="save12">保存设计</button><button id="reset12">恢复官方</button><a hidden id="raw12" target="_blank">核对原图 ↗</a><span id="state12"></span></div><div id="board12"></div><div id="note12"></div></div></dialog>`);
 const generic=(name,color,setup)=>B.Blocks[name]={init(){this.setColour(color);setup.call(this)}};
 profile12(generic);
 generic('record16','#52647b',function(){this.setDeletable(false);this.setMovable(false);this.appendDummyInput().appendField('原生记录').appendField(new B.FieldLabelSerializable('名称'),'TITLE')});
 generic('x12_event','#bb7213',function(){this.hat='cap';this.setNextStatement(true,['action','condition']);this.appendDummyInput().appendField('当').appendField(new B.FieldTextInput('触发'),'NAME')});
 generic('x12_literal','#278776',function(){this.setOutput(true);this.appendDummyInput().appendField(new B.FieldTextInput('值'),'VALUE')});
 generic('x12_num','#278776',function(){this.setOutput(true);this.appendDummyInput().appendField(new B.FieldNumber(1),'VALUE')});
 generic('x12_metric','#278776',function(){this.setOutput(true);this.appendDummyInput().appendField(dd(metrics),'VALUE')});
 generic('x12_loop','#3355b4',function(){this.appendValueInput('LIST').appendField('逐张遍历');this.appendStatementInput('DO').appendField('对当前牌').setCheck(['action','condition']);this.setPreviousStatement(true,'action');this.setNextStatement(true,'action')});
 generic('x12_if','#e58418',function(){this.appendValueInput('TEST').appendField('如果');this.appendStatementInput('DO').appendField('那么').setCheck(['action','condition']);this.appendStatementInput('ELSE').appendField('否则').setCheck(['action','condition']);this.setPreviousStatement(true,['condition','action']);this.setNextStatement(true,['condition','action'])});
 for(const output of [true,false]){
  const name=output?'x12_expr':'x12_action';
  generic(name,output?'#148877':'#7855ad',function(){
   this.appendDummyInput().appendField(new B.FieldTextInput('效果'),'NAME');
   if(output)this.setOutput(true);else{this.setPreviousStatement(true,'action');this.setNextStatement(true,['action','condition'])}
   this.saveExtraState=()=>({size:this.size12||0});
   this.loadExtraState=({size})=>{this.size12=size;for(let i=0;i<size;i++)this.appendValueInput('V'+i);this.setInputsInline(size<5)}
  })
 }
 $('mix12').showModal();
 bench12=B.inject('board12',{renderer:'zelos',media:'/media/',sounds:false,trashcan:true,move:{scrollbars:true,drag:true,wheel:true},zoom:{controls:true,wheel:false,startScale:.78,maxScale:1.5,minScale:.18},grid:{spacing:24,length:2,colour:'#c6d5e7',snap:false}});
 new ResizeObserver(()=>B.svgResize(bench12)).observe($('board12'));
 for(const w of [bench12,ws])w.addChangeListener(e=>{
  if(e.type===B.Events.SELECTED&&e.newElementId)selected12[w.id]=e.newElementId;
  if(e.type===B.Events.CLICK&&e.blockId)selected12[w.id]=e.blockId;
  if(w===bench12&&!opening12&&!e.isUiEvent&&current12)status12()
 });
 window.addEventListener('pagehide',()=>{if($('mix12').open)save12()});
 $('mix12').addEventListener('cancel',e=>{e.preventDefault();close12()});
 $('close12').onclick=()=>close12();$('search12').oninput=listing12;
 $('filter12').onchange=listing12;
 $('new12').onclick=choose12;$('find17').onclick=lookupBlock17;
 $('locate12').onclick=()=>{
  const options=bench12.getAllBlocks(false).filter(b=>b.type.startsWith('x12_'));
  const i=options.findIndex(b=>b.id===selected12[bench12.id]);
  const b=options[(i+1)%options.length];if(!b)return;
  b.select();selected12[bench12.id]=b.id;bench12.centerOnBlock(b.id);
  tell12('这是尚未接入编译器的设计积木。可替换为普通积木，或单独取出它内部的动作。',true)
 };
 $('copy12').onclick=()=>copy12(bench12);$('chain12').onclick=()=>copy12(bench12,true);
 $('paste12').onclick=()=>paste12(bench12);
 $('send12').onclick=()=>{if(copy12(bench12,true)){
  if(JSON.stringify(JSON.parse(localStorage.getItem(pack12))[0].data).includes('"type":"x12_')){tell12('整串包含设计积木。可用「存一块」取出其中的普通动作。',true);return}
  close12();paste12(ws,true)}};
 $('apply12').onclick=apply12;$('save12').onclick=()=>save12(true);
 $('reset12').onclick=()=>{if(current12){localStorage.removeItem(key12+current12.k);render12();current12.initial=JSON.stringify(B.serialization.workspaces.save(bench12))}};
 $('undo12').onclick=()=>bench12.undo(false);$('fit12').onclick=()=>bench12.zoomToFit()
}
function copy12(w,stack=false){
 const b=w.getBlockById(selected12[w.id])||B.getSelected?.(),msg=w===bench12?tell12:notice;
 if(b?.type==='base12'||b?.type==='record16'){msg('卡面单独保留，可复制下方的词条。',true);return false}
 if(!b||b.workspace!==w||b.isShadow()){msg('请先点选一块积木。',true);return false}
 const data=B.serialization.blocks.save(b,{addCoordinates:false,doFullSerialization:true,saveIds:false});
 if(!stack)delete data.next;
 const pack=JSON.parse(localStorage.getItem(pack12)||'[]');
 pack.unshift({data,from:w===bench12?current12.card.title:deck[idx].title,label:b.toString(32)});
 localStorage.setItem(pack12,JSON.stringify(pack.slice(0,30)));
 msg('已放入背包，可切换卡牌后取出。');return true
}
function paste12(w,latest=false){
 const pack=JSON.parse(localStorage.getItem(pack12)||'[]'),msg=w===bench12?tell12:notice;
 if(!pack.length){msg('背包还是空的，请先选中积木存入。',true);return}
 function take(i){
  const data=clone(pack[i].data);
  if(w!==bench12&&data.type==="trait12"){const t=data.fields.TRAIT;if(mode()==='unit'||t.startsWith('hasIntel')||t.startsWith('subtype.')){acceptTrait15(t);syncTraits15();dirty=true;refresh()}else msg('只有单位能带这个词条。',true);return}
  if(w!==bench12&&JSON.stringify(data).includes('"type":"x12_')){msg('包含设计积木，请在官方牌画布中取出，或单独复制普通积木。',true);return}
  const b=B.serialization.blocks.append(data,w,{recordUndo:true});
  const last=w.getTopBlocks(false).filter(z=>z!==b).reduce((y,z)=>Math.max(y,z.getRelativeToSurfaceXY().y+z.getHeightWidth().height),0);
  b.moveBy(40,last+36);b.select();selected12[w.id]=b.id;w.centerOnBlock(b.id);
  msg('已取出「'+pack[i].from+'」的积木。拖到需要的位置即可。')
 }
 if(latest||pack.length===1)return take(0);
 const d=document.createElement('dialog');d.style.cssText='padding:18px;width:440px;border:none;border-radius:12px;max-height:70vh';d.innerHTML='<button style="float:right">关闭</button><h3>积木背包</h3>';d.querySelector('button').onclick=()=>d.close();
 pack.forEach((p,i)=>{const b=document.createElement('button');b.style.cssText='display:block;width:100%;margin:5px 0;text-align:left;white-space:normal';b.textContent=p.from+' · '+p.label;b.onclick=()=>{d.close();take(i)};d.append(b)});
 document.body.append(d);d.onclose=()=>d.remove();d.showModal()
}
function value12(v){
 let b;
 if(v?.compare)return createTest(v.compare);
 if(v?.label)return graphBlock12(v,true);
 b=make(v?.metric?'x12_metric':typeof v==='number'?'x12_num':'x12_literal');
 put(b,'VALUE',v?.metric??labels12[v]??String(v));return b
}
function graphBlock12(a,output=false){
 const b=make(output?'x12_expr':'x12_action');b.loadExtraState({size:a.args.length});put(b,'NAME',a.label);
 a.args.forEach((v,i)=>b.getInput('V'+i).connection.connect(value12(v).outputConnection));
 if(a.fn)b.setTooltip(a.fn);return b
}
function statements12(socket,list,first=true){
 for(let i=0;i<list.length;i++){
  const a=list[i];let b;
  if(a.op){chain(socket,[a]);b=socket.targetBlock()}
  else if('loop' in a){
   b=make('x12_loop');b.getInput('LIST').connection.connect(value12(a.loop).outputConnection);statements12(b.getInput('DO').connection,a.children,false);socket.connect(b.previousConnection)
  }else if('test' in a){
   const simple=first&&list.length===1&&a.test?.compare&&a.yes.length&&[...a.yes,...a.no].every(v=>v.op);
   b=make(simple?'branch':'x12_if');
   b.getInput('TEST').connection.connect(value12(a.test).outputConnection);
   statements12(b.getInput('DO').connection,a.yes,false);statements12(b.getInput('ELSE').connection,a.no,false);
   socket.connect(b.previousConnection)
  }else{b=graphBlock12(a);socket.connect(b.previousConnection)}
  if(!b||b.getPreviousBlock()==null)throw Error('动作未能接入事件');
  socket=b.nextConnection
 }
}
function build12(obj){
 importCard(obj.card);
 let y=bench12.getTopBlocks(false).reduce((m,b)=>Math.max(m,b.getRelativeToSurfaceXY().y+b.getHeightWidth().height+35),30);
 for(const tree of obj.trees){
  const kind='e_'+tree.event,standard=!!B.Blocks[kind]&&tree.event!=='OnAfterExtraKreditSlotGain'&&tree.event!=='Aura'&&!roots10[tree.event];
  const h=make(standard?kind:'x12_event');
  if(!standard)put(h,'NAME',tree.title);else put(h,'TEAM',mode()==='gotcha'?'enemy':tree.team||'any');
  statements12(h.nextConnection,tree.body);
  h.moveBy(30,y);for(const b of h.getDescendants(false).reverse())b.render();
  y+=Math.max(110,h.getHeightWidth().height+40)
 }
 if(book12[obj.k].info16){
  const h=make('record16');put(h,'TITLE',groups16[book12[obj.k].category16]+' · '+obj.card.title);h.moveBy(30,y);h.render()
 }else drawBase12(obj.card);
}
function status12(){
 if(!current12)return;
 const all=bench12.getAllBlocks(false),spec=all.filter(b=>b.type.startsWith('x12_')).length;
 $('locate12').hidden=!spec;
 let issue=book12[current12.k].info16?'仅供查阅，可核对原生蓝图':spec?spec+' 块待转换，暂不能整牌打包':current12.notes.filter(x=>x!=='特殊属性需要核对').join('，');
 if(!issue)try{const card=baseCard12();scoped12(()=>{preview12=card;const result=extract();
  for(const r of result)if(JSON.stringify(r.test).includes('"left":"event"')&&!ev[r.event]?.obj)throw Error('请为条件选择有效事件对象。');
  return result})}catch(e){issue=e.message}
 $('state12').textContent=issue||'可展开到自由拼牌';$('apply12').disabled=!!issue;
 return issue
}
function render12(){
 const obj=current12;opening12=true;
 try{
  B.Events.disable();bench12.clear();bench12.scroll(0,0);bench12.clearUndo();
  const stored=localStorage.getItem(key12+obj.k);
  scoped12(()=>{if(stored)B.serialization.workspaces.load(JSON.parse(stored),ws);else build12(obj)});
  const c=obj.card,d=$('desc12'),name=document.createElement('b');name.textContent=c.title;d.replaceChildren(name);
  if(book12[obj.k].info16)d.append(groups16[book12[obj.k].category16]+' · '+obj.k+'　'+obj.description);else d.append([nations[c.nation]||c.nation,cardTypes[c.kind],c.cost+' 费',group(c.kind)==='unit'?c.atk+'/'+c.hp+' · 行动 '+c.operation:'',...c.traits.map(t=>traits[t]),c.armor?'重甲 '+c.armor:''].filter(Boolean).join('　')+'　'+obj.description);
  $('raw12').href='/all.html?open='+encodeURIComponent(obj.k);status12();
  tell12(book12[obj.k].info16?'该记录没有独立的单位、指令或反制卡槽。可点「核对原图」查看原生数据。':(stored?'已恢复设计。':'')+(bench12.getAllBlocks(false).length?'点选积木后可「找同积木」或存入背包。切换到另一张牌即可取出。展开前请核对原文和目标。':'本牌只有卡面和固有属性。'))
 }finally{opening12=false;B.Events.enable()}
}
function save12(force=false){
 if(!current12||opening12)return;
 try{
  const state=JSON.stringify(B.serialization.workspaces.save(bench12));
  if(force||state!==current12.initial){localStorage.setItem(key12+current12.k,state);current12.initial=state}
  if(force)tell12('设计已保存在本机，可以继续编辑。')
 }catch(e){tell12('本机草稿未能保存。'+e.message,true);throw e}
}
async function select12(k){
 save12();const id=++pending12;opening12=true;$('apply12').disabled=true;
 try{
  const r=await fetch('/mix/'+encodeURIComponent(k)).catch(()=>fetch('/mix/'+encodeURIComponent(k)));if(!r.ok)throw Error('读取失败');
  const obj=await r.json();if(id!==pending12)return;
  current12={...obj,k};render12();current12.initial=JSON.stringify(B.serialization.workspaces.save(bench12));
  for(const b of $('list12').children)b.classList.toggle('on',b.dataset.key===k);
  if($('filter12').value==='matching17')requestAnimationFrame(()=>{if(id===pending12&&current12?.k===k)focusMatch17()})
 }catch(e){if(id===pending12){current12=null;tell12(e.message,true);opening12=false}}
}
const groups16={core:'原卡表',winter:'战火号召',extra:'特殊卡',hq:'总部',misc:'其他资产'};
let codes16={};
const record16=k=>official[k]||book12[k]?.record16;
function listing12(){
 const q=$('search12').value.trim().toLowerCase(),list=$('list12');list.replaceChildren();list.scrollTop=0;
 const filter=$('filter12').value;
 if(filter==='code16'){
  const found=Object.entries(codes16).filter(([k,c])=>q.split(/\s+/).every(t=>(k+' '+c).toLowerCase().includes(t)));
  $('count12').textContent=found.length+' 条';
  for(const [k,c] of found){
   const line=document.createElement('button');line.disabled=true;line.style.overflowWrap='anywhere';line.textContent=c+' · '+k;
   const s=document.createElement('small');s.textContent='未找到同名蓝图，不能展开';line.append(s);list.append(line)
  }
  return
 }
 const keys=Object.keys(book12).filter(k=>!filter||(groups16[filter]?book12[k].category16===filter:filter==='matching17'?book12[k].blocks17?.includes($('matching17').dataset.block):filter==='new16'?book12[k].category16!=='core':filter==='reuse25'?book12[k].verified25:filter==='reuse24'?book12[k].verified24:filter==='reuse23'?book12[k].verified23:filter==='reuse22'?book12[k].verified22:filter==='reuse21'?book12[k].verified21:filter==='reuse19'?book12[k].verified19:filter==='hand18'?book12[k].verified18:filter==='added17'?book12[k].example17:filter==='uses17'?book12[k].uses17?.length:filter==='added16'?book12[k].example16:filter==='uses16'?book12[k].uses16?.length:filter==='uses15'?book12[k].uses15?.length:filter==='added15'?book12[k].example15:filter==='uses14'?book12[k].uses14?.length:filter==='added14'?book12[k].example14:filter==='added13'?book12[k].example13:filter==='pending22'?!book12[k].compiled&&!book12[k].info16&&!book12[k].skipCampaign22:filter==='campaign22'?book12[k].skipCampaign22:filter==='compiled'?book12[k].compiled:filter==='actions'?book12[k].usable:localStorage.getItem(key12+k))).filter(k=>q.split(/\s+/).every(t=>[k,book12[k].blockSearch17,record16(k).title,record16(k).code,nations[record16(k).nation],cardTypes[record16(k).kind],book12[k].english,groups16[book12[k].category16],...(book12[k].uses17||[]),...(book12[k].uses16||[]),book12[k].description,...(book12[k].uses15||[]),...(book12[k].uses14||[]),...book12[k].events].join(' ').toLowerCase().includes(t)));
 keys.sort((a,b)=>filter==='matching17'?Number(book12[b].compiled)-Number(book12[a].compiled):Number(record16(b).title.toLowerCase()===q)-Number(record16(a).title.toLowerCase()===q));
 $('count12').textContent=keys.length+' 张';let i=0;
 function more(){
  const end=Math.min(i+120,keys.length);
  while(i<end){
   const k=keys[i++],x=record16(k),b=document.createElement('button'),s=document.createElement('small');
   b.title=[...(book12[k].uses17||[]),...(book12[k].uses16||[]),...(book12[k].uses15||[]),...(book12[k].uses14||[])].join('、');b.dataset.key=k;b.textContent=x.title;s.textContent=[groups16[book12[k].category16],nations[x.nation]||'',book12[k].info16?'查阅':cardTypes[x.kind]||'反制',x.code,localStorage.getItem(key12+k)?'已存设计':book12[k].info16?'':book12[k].verified25?'二十五期组合':book12[k].verified24?'二十四期组合':book12[k].verified23?'二十三期组合':book12[k].verified22?'二十二期组合':book12[k].verified21?'二十一期组合':book12[k].verified19?'十九期组合':book12[k].example17?'十七期组合':book12[k].example16?'十六期组合':book12[k].example15?'十五期组合':book12[k].example14?'十四期组合':book12[k].example13?'十三期组合':book12[k].compiled?'整牌编译通过':book12[k].usable?'有普通动作':'设计'].filter(Boolean).join(' · ');
   b.append(s);b.onclick=()=>select12(k);b.classList.toggle('on',current12?.k===k);list.append(b)
  }
 }
 more();list.onscroll=()=>{if(list.scrollTop+list.clientHeight>=list.scrollHeight-100)more()}
}
async function open12(k){
 if(!book12){[book12,codes16]=await Promise.all(['/mix','/codes16'].map(url=>fetch(url).then(r=>r.json())));for(const x of Object.values(book12)){
 if(x.blocks19&&!x.verified24){x.compiled=x.verified19;x.usable=true;x.blocks17=x.blocks19}
 if(x.verified18){x.compiled=true;x.usable=true;x.blocks17=x.blocks18;x.uses17=[...new Set([...(x.uses17||[]),...x.uses18])]}
 if(x.verified21){x.compiled=true;x.usable=true;x.blocks17=x.blocks21}
 if(x.verified22){x.compiled=true;x.usable=true;x.blocks17=x.blocks22}
 if(x.verified23){x.compiled=true;x.usable=true;x.blocks17=x.blocks23}
 if(x.verified24){x.compiled=true;x.usable=true;x.blocks17=x.blocks24}
 if(x.verified25){x.compiled=true;x.usable=true;x.blocks17=x.blocks25}
 x.blockSearch17=(x.blocks17||[]).map(id=>[id,blockName17(id),routes20.get(redirect20[id]||id)?.cat,routes20.get(redirect20[id]||id)?.group].join(' ')).join(' ')}init12()}
 else $('mix12').showModal();
 $('search12').value='';$('filter12').value='';listing12();B.svgResize(bench12);await select12(k||current12?.k||'card_event_air_superiority')
}
function close12(){save12();pending12++;opening12=false;$('mix12').close()}
function apply12(){
 if(status12())return;if(!commit()){tell12(issue||'请先返回自由画布接好已有积木。',true);return}
 const c=baseCard12();c.rules=scoped12(()=>{preview12=c;return extract()});
 last10={idx,card:clone(deck[idx]),layout:clone(layouts[idx])};$('undo10').hidden=false;
 const {id,code,name,visual}=deck[idx];deck[idx]={...c,id,code,name,visual};delete layouts[idx];
 close12();load(idx);dirty=true;refresh();notice('已展开「'+c.title+'」，可撤回。请核对卡面和目标后打包。')
}

function profile12(generic){
 generic('base12','#176b79',function(){
  this.hat='cap';this.setDeletable(false);this.setNextStatement(true,'keyword');
  this.appendDummyInput().appendField('卡面').appendField(new B.FieldTextInput('名称'),'TITLE').appendField(dd({...nations,Neutral:'中立'}),'NATION').appendField(dd(cardTypes),'KIND');
  this.appendDummyInput().appendField('费用').appendField(new B.FieldNumber(1,0,99,1),'COST').appendField('攻击').appendField(new B.FieldNumber(1,0,99,1),'ATK').appendField('防御').appendField(new B.FieldNumber(1,1,99,1),'HP').appendField('行动').appendField(new B.FieldNumber(1,0,9,1),'OPERATION').appendField('重甲').appendField(new B.FieldNumber(0,0,9,1),'ARMOR')
 });
 generic('trait12','#8e46b7',function(){
  this.setPreviousStatement(true,'keyword');this.setNextStatement(true,'keyword');this.appendDummyInput().appendField('自带').appendField(dd(traits),'TRAIT')
 });
}
function drawBase12(c){
 const h=make('base12');for(const k of ['title','nation','kind','cost','atk','hp','operation','armor'])put(h,k.toUpperCase(),c[k]);
 let tail=h;
 for(const t of c.traits){const b=make('trait12');put(b,'TRAIT',t);tail.nextConnection.connect(b.previousConnection);tail=b}
 const bottom=ws.getTopBlocks(false).filter(b=>b!==h).reduce((y,b)=>Math.max(y,b.getRelativeToSurfaceXY().y+b.getHeightWidth().height),0);
 h.moveBy(30,bottom?bottom+50:30);for(const b of h.getDescendants(false).reverse())b.render()
}
function baseCard12(){
 const c=clone(current12.card),all=bench12.getAllBlocks(false),heads=all.filter(x=>x.type==='base12');
 if(heads.length!==1)throw Error('请保留一个卡面');
 const h=heads[0];for(const k of ['title','nation','kind','cost','atk','hp','operation','armor'])c[k]=field(h,k.toUpperCase());
 c.traits=[];for(let b=h.getNextBlock();b;b=b.getNextBlock())c.traits.push(field(b,'TRAIT'));
 if(!c.title.trim()||c.title.length>32)throw Error('请把卡面名称改为 1 至 32 字');
 if(!cardNations24[c.nation])throw Error('请在卡面积木中选择一个可组牌的国家');
 if(group(c.kind)!=='unit'&&c.traits.some(t=>!t.startsWith('hasIntel')&&!t.startsWith('subtype.')))throw Error('指令和反制只可自带情报和类别标签');
 if(c.traits.filter(t=>t.startsWith('hasIntel')).length>1)throw Error('情报只能选择一个等级');
 if(new Set(c.traits).size!==c.traits.length)throw Error('自带词条重复了');
 return c
}

function choose12(){
 const d=document.createElement('dialog');
 d.style.cssText='padding:18px;width:460px;max-height:72vh;border:none;border-radius:14px';
 d.innerHTML='<button style="float:right">关闭</button><h3>添加普通积木</h3><input style="padding:10px;width:95%;margin:0 0 10px" placeholder="搜索抽牌、亡计、手牌、增加攻击…"><div></div>';

 const input=d.querySelector('input'),list=d.querySelector('div'),filter=document.createElement('select');
 filter.add(new Option('全部分类',''));
 for(const c of Object.keys(sections20))filter.add(new Option(c,c));
 filter.style.cssText='width:95%;margin-bottom:8px';list.before(filter);
 d.querySelector('button').onclick=()=>d.close();d.onclose=()=>d.remove();
 filter.onchange=input.oninput=()=>{
  const q=input.value.trim();
  const rows=scoped12(()=>choices20(q,false));
  if(!q||('自带词条 '+Object.values(traits).join(' ')).includes(q))rows.unshift({cat:'词条能力',group:'卡面',type:'trait12',fields:{}});
  list.replaceChildren();
  for(const k of rows){
   if(filter.value&&filter.value!==k.cat)continue;
   const opt=document.createElement('button');opt.style.cssText='width:100%;display:block;text-align:left;white-space:normal;padding:8px;margin:3px';
   const ids=families20.get(k.type);
   const name=k.type==='trait12'?'自带词条':k.type==='a_if13'?'嵌套如果':k.fields.TARGET==='enemySide'?blockName17(k.type).replace(/^我方/,'敌方'):blockName17(k.type);
   opt.textContent=k.cat+' · '+name+(ids?' ▾ '+ids.length+' 项':'');
   opt.title=k.group+' · '+(ids||[k.type]).map(blockName17).join('、');
   opt.onclick=()=>{
    d.close();
    const block=scoped12(()=>{const b=make(k.type);for(const [key,v] of Object.entries(k.fields))put(b,key,v);b.render();return b});
    const sel=bench12.getBlockById(selected12[bench12.id]);
    const pos=sel?.getRelativeToSurfaceXY()||{x:70,y:15};
    block.moveBy(pos.x+(sel?.width||130)+26,pos.y+40);
    block.select();selected12[bench12.id]=block.id;bench12.centerOnBlock(block.id);
    tell12('把新积木拖到需要的位置。可以右键删除旧积木。')
   };
   list.append(opt)
  }
 };document.body.append(d);input.oninput();d.showModal();input.focus()
}
