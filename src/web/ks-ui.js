'use strict';
(()=>{
 const examples={
 '打出 · 铁拳':`on Played {
  select(enemy)
  if is(picked, tank) {
    damage(picked, 3)
    draw(ally, 1)
  } else {
    damage(picked, 1)
  }
}`,
 '变量 · 抽牌与总部伤害':`on Played {
  let total = 1
  total += 2
  if total >= 3 {
    hqDamage(enemy, total * 2)
  } else {
    draw(ally, 1)
  }
}`,
 '重复 · 两次抽牌':`on Played {
  repeat 2 { draw(ally, 1) }
}`,
 '条件循环 · 计数':`on Played {
  let x = 0
  while(x < 3, 3) {
    x += 1
  }
  hqDamage(enemy, x)
}`,
 '列表 · 记录两个友军（单位）':`on Played {
  clear(A)
  sample(ally, 2) { unique(A, item) }
}
on End ally {
  if onBoard(self) && size(A) > 0 {
    list(A) {
      if onBoard(item) { defense(item, 1) }
    }
    clear(A)
  }
}`,
 '随机 · 两个不同友军':`on Played {
  sample(ally, 2) {
    attack(item, 2)
    defense(item, 1)
  }
}`,
 '历史 · 同名牌加成':`on Played {
  let count = 1
  history {
    if sameSide(item, self) && sameName(item, self) && !same(item, self) {
      count += 1
    }
  }
  sample(ally, 99) {
    if count > 0 {
      attack(item, 2)
      defense(item, 1)
      count = count - 1
    }
  }
}`,
 '群体 · 按目标数伤害':`on Played {
  destroyAll(ally) {
    hqDamage(enemy, result)
  }
}`,
 '监听 · 收拢残部':`on Played {
  mark(A, on)
}
on Enter ally {
  if flag(A) && is(event, "溃军") {
    attack(event, 1)
    defense(event, 1)
    keyword(event)
  }
}`,
 '记忆 · 回合计数（单位）':`on Played {
  remember(A, 0)
  mark(B, on)
}
on Start ally {
  if flag(B) && onBoard(self) {
    increase(A, 1)
    if memory(A) >= 2 {
      defense(self, 3)
      mark(B, off)
    }
  }
}`,
 '引用 · 记录友军（单位）':`on Played {
  select(ally)
  store(A, picked)
}
on End ally {
  if onBoard(self) {
    resolve(A) {
      if onBoard(saved) { defense(saved, 1) }
    }
  }
}`,
 '延迟 · 回合结束加防':`on Played {
  select(ally)
  after(End, 1, picked) {
    defense(saved, 3)
  }
}`
 };
 document.body.insertAdjacentHTML('beforeend',`
 <dialog id="ksDialog" aria-labelledby="ksTitle">
 <div class="ksTop"><strong id="ksTitle">造卡脚本</strong><span id="ksCard"></span><button id="ksLibrary">第三期 · 421 张</button><button id="ksClose">返回积木</button></div>
 <div class="ksGrid"><section>
 <div class="ksTools"><select id="ksExamples" aria-label="载入示例"><option value="">载入示例…</option></select><input type="file" id="ksFile" accept=".ks,.txt" hidden><button id="ksImport">导入</button><button id="ksExport">导出</button><button id="ksUndo">恢复应用前画布</button></div>
 <textarea id="ksCode"  spellcheck="false" maxlength="16000" aria-label="KardScript 脚本"></textarea>
 <small id="ksDraft"></small></section>
 <aside><b>规则预览</b><div id="ksReport" role="status"></div>
 <details open><summary>写法速查</summary><pre id="ksGuide"></pre></details>
 <details><summary>当前类型的可用事件</summary><pre id="ksEvents"></pre></details>
 <details><summary>数值指标</summary><pre id="ksMetrics"></pre></details>
 </aside></div>
 <div class="ksFoot"><span>应用仅替换当前卡的效果积木，卡图、属性和手写介绍保留。</span><button id="ksCheck">检查并试编译</button><button class="green" id="ksApply" disabled>应用到画布</button></div>
 </dialog><div id="ksStage" aria-hidden="true"></div>`);
 const dlg=$('ksDialog'),editor=$('ksCode'),report=$('ksReport'),apply=$('ksApply'),check=$('ksCheck'),menu=$('ksExamples');
 for(const k in examples)menu.add(new Option(k,k));
 $('ksGuide').textContent=`on Played { draw(ally, 1) }
on Enter ally { defense(event, 1) }
用 # 或 // 写注释，Ctrl + Enter 试编译

self 自身 · picked 指定单位
event 事件对象 · other 关联对象
item 当前牌 · saved 记录对象
ally 我方 · enemy 敌方

select(enemy)  打出时先指定目标
attack / defense / damage (对象, 数字)
loseAttack / loseDefense / setAttack / setDefense
kill / pin / suppress / retreat (对象)
keyword / guard / blitz (对象)
draw / heal / hqDamage / credit (阵营, 数字)

let x = 1   x += 2   x = x * 2
stat(self, hp) · metric(board)
if x >= 1 && !is(event, tank) { … } else { … }
is(item, "溃军") · onBoard(item)
repeat 2 { … } · history { … }
动态重复上限 12 次，重复和延迟放事件外层。
each(ally) / random(enemy) / sample(ally, 2)
上面三种遍历都接 { … }，内部使用 item
destroyAll(ally) { hqDamage(enemy, result) }
result 为目标数，含隐蔽

while(x < 3, 3) { x += 1 } · 上限 32
列表 push / unique / remove (A, item)
clear(A) · size(A) · list(A) { … }

记忆槽 A–H，存于本牌
remember(A, 2) · increase(A, 1) · memory(A)
mark(B, on) · flag(B) · mark(B, off)
store(C, picked) · resolve(C) { … }
after(Start, 1, picked) { defense(saved, 1) }
延迟中用 saved，不能读外层临时变量。
同一延迟再次安排会覆盖之前的记录。`;
 const key=()=> 'kardscript-v1-'+deck[idx].name+'-'+mode();
 const undo=new Map();
 let stage,candidate,version=0;
 function say(msg,bad=false){report.textContent=msg;report.classList.toggle('ksError',bad)}
 function reset(){
  version++;candidate=null;apply.disabled=true;
  say('试编译会在临时目录生成卡牌文件，不会保存或打包。');
 }
 function draft(){
  reset();
  try{localStorage.setItem(key(),editor.value);$('ksDraft').textContent='脚本草稿已存到本机。应用后可继续编辑积木，积木修改不会回写脚本。'}
  catch{$('ksDraft').textContent='浏览器无法保存草稿，请复制保留。'}
 }
 editor.oninput=draft;
 $('ksImport').onclick=()=>$('ksFile').click();
 $('ksFile').onchange=async e=>{
  const file=e.target.files[0];e.target.value='';
  if(!file)return;
  if(file.size>64000)return say('脚本文件过大',true);
  const v=version;
  try{
   const src=await file.text();
   if(!dlg.open||v!==version)return;
   if(src.length>16000)return say('脚本超过 16000 字符',true);
   if(editor.value.trim()&&!confirm('替换当前脚本草稿？画布保持不变。'))return;
   editor.value=src;draft()
  }catch{say('读取失败，请使用 UTF-8 文本。',true)}
 };
 $('ksExport').onclick=()=>{
  const a=document.createElement('a');
  a.href=URL.createObjectURL(new Blob([editor.value],{type:'text/plain;charset=utf-8'}));
  a.download=deck[idx].title+'.ks';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),10000)
 };
 menu.onchange=()=>{
  const s=examples[menu.value];menu.value='';
  if(!s||editor.value.trim()&&!confirm('用示例替换当前脚本草稿？画布保持不变。'))return;
  editor.value=s;draft()
 };
 function compare(a,b,path='规则'){
  if(a===b)return;
  if(a&&b&&typeof a==='object'&&typeof b==='object'&&(!Array.isArray(a)||a.length===b.length)){
   for(const k of Object.keys(a))compare(a[k],b[k],path+'.'+k);
   return
  }
  throw Error(path+' 回读不一致（'+String(a)+' → '+String(b)+'），请检查对象、范围和数值')
 }
 function stageRules(rules){
  stage??=B.inject('ksStage',{renderer:'zelos',media:'/media/',sounds:false,trashcan:false});
  const old=ws;B.Events.disable();
  try{
   ws=stage;ws.clear();importCard({rules});
   const out=extract();compare(rules,out);
   const workspace=B.serialization.workspaces.save(ws);
   ws.clear();B.serialization.workspaces.load(workspace,ws);
   if(JSON.stringify(extract())!==JSON.stringify(out))throw Error('保存回读时规则发生变化');
   return {rules:out,workspace}
  }finally{ws=old;B.Events.enable()}
 }
 async function run(){
  reset();const v=version,source=editor.value;
  check.disabled=true;
  try{
   const rules=KardScript.parse(source,{events:ev,refs:official,metrics});
   for(const r of rules)if(!allowed(r.event)||!B.Blocks['e_'+r.event])throw Error('当前卡牌类型不支持 '+r.event);
   const data=stageRules(rules),card={...deck[idx],rules:data.rules};
   for(const k of ['variants','ksSources','visual'])delete card[k];
   const summary=data.rules.map(r=>(team[r.team]||'')+(mode()==='order'&&r.event==='OnPlayedFromHand'?'指令打出时':ev[r.event].text)+' · '+textRule(r)).join('\n');
   say('正在试编译…\n'+summary);
   const response=await fetch('/script/check',{method:'POST',headers:{'X-Factory':'17','Content-Type':'application/json'},body:JSON.stringify({index:idx,card})});
   if(!response.headers.get('Content-Type')?.includes('application/json'))throw Error('试编译服务不可用，请重新启动新版工坊。');
   const result=await response.json();
   if(!result.ok)throw Error(result.message||'试编译失败');
   if(v!==version)return;
   candidate={data,source,index:idx};apply.disabled=false;
   say('已通过积木回读与卡牌编译 · '+rules.length+' 条规则\n'+summary+'\n\n尚未验证实战结算。')
  }catch(e){if(v===version)say(e.message,true)}
  finally{check.disabled=false}
 }
 check.onclick=run;
 function snapshot(){return clone({card:deck[idx],layout:layouts[idx]})}
 function restoreShot(x){deck[idx]=x.card;layouts[idx]=x.layout;dirty=true;load(idx)}
 apply.onclick=()=>{
  if(!candidate||candidate.source!==editor.value||candidate.index!==idx||!commit())return;
  const before=snapshot();
  try{
   const c=deck[idx];c.rules=candidate.data.rules;layouts[idx]=candidate.data;
   c.ksSources={...c.ksSources,[mode()]:editor.value};
   dirty=true;load(idx);
   if(issue||JSON.stringify(c.rules)!==JSON.stringify(candidate.data.rules))throw Error(issue||'画布与试编译规则不一致');
   undo.set(key(),before);dlg.close();notice('脚本已转为积木，尚未保存。可在造卡脚本中恢复上次画布。')
  }catch(e){restoreShot(before);say(e.message,true)}
 };
 $('ksUndo').onclick=()=>{
  if(!undo.has(key())||!confirm('恢复上次应用脚本前的效果积木？之后对这些积木所做的更改将被替换。'))return;
  const prev=undo.get(key());undo.delete(key());
  deck[idx].rules=prev.card.rules;layouts[idx]=prev.layout;dirty=true;load(idx);dlg.close()
 };
 $('ksLibrary').onclick=async()=>{
  const btn=$('ksLibrary');btn.disabled=true;
  try{
   const res=await fetch('/ks3.json');
   if(!res.ok)throw Error('请重启新版工坊');
   const rows=await res.json();
   if(dlg.open)showKs3(rows,x=>group(x.kind)===mode(),x=>{
    if(editor.value.trim()&&editor.value!==x.script&&!confirm('用《'+x.title+'》覆盖当前脚本草稿？画布仍会保留。'))return false;
    editor.value=x.script;draft();say(x.title+' · '+x.status+'\n'+x.note+'\n请先检查并试编译。');return true
   })
  }catch(e){say('脚本库加载失败 · '+e.message,true)}
  finally{btn.disabled=false}
 };
 $('ksOpen').onclick=()=>{
  if(!loaded||!commit())return;
  reset();$('ksUndo').disabled=!undo.has(key());
  $('ksCard').textContent=deck[idx].title+' · '+cardTypes[deck[idx].kind];
  let saved;try{saved=localStorage.getItem(key())}catch{}
  editor.value=saved??deck[idx].ksSources?.[mode()]??'';
  editor.placeholder='从上方载入示例，或输入 on Played { draw(ally, 1) }';
  $('ksDraft').textContent='草稿按卡位和类型单独保存。原积木不会自动转写为脚本。';
  $('ksEvents').textContent=Object.entries(ev).filter(([k])=>allowed(k)&&B.Blocks['e_'+k]&&!roots10[k]&&k!=='Aura').map(([k,d])=>k+' '+d.text+(d.obj?' · event':'')).join('\n');
  $('ksMetrics').textContent=Object.entries(metrics).map(([k,v])=>k+' '+v.text).join('\n');
  dlg.showModal();editor.focus()
 };
 $('ksClose').onclick=()=>dlg.close();dlg.onclose=()=>{if(!dlg.open)reset()};
 dlg.addEventListener('keydown',e=>{
  if(e.ctrlKey&&['Enter','s'].includes(e.key)){e.preventDefault();e.stopPropagation();if(e.key==='Enter')check.click();else draft()}
 });
 $('ksOpen').disabled=false;
 if(location.search==='?test-ks')window.ksTest={examples,run,stageRules}
})();
