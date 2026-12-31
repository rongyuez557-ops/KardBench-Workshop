function showKs3(rows,canLoad,loadScript){
 const panel=document.createElement('dialog');
 panel.id='ks3Panel';
 panel.setAttribute('aria-label','第三期脚本库');
 panel.innerHTML=`<div class="ksTop"><strong>第三期 · 脚本库</strong>
 <input type="search" placeholder="搜牌名、代码、原文或回调" aria-label="搜索卡牌" autofocus>
 <select aria-label="核验状态"></select><button id="ks3Close">关闭</button></div>
 <div id="ks3Body"><nav><b></b><div id="ks3List"></div></nav>
 <section><small></small><h2></h2><p></p><div id="ks3Note"></div><pre></pre>
 <details><summary>蓝图节点与待核调用</summary><p></p></details>
 <p>仅载入效果。费用、属性、词条和介绍请在积木界面设置。所有候选均未验证实战。</p>
 <button id="ks3Use" class="green"></button></section></div>`;
 document.body.append(panel);
 const get=s=>panel.querySelector(s),filter=get('select'),search=get('input'),list=get('#ks3List'),use=get('#ks3Use');
 const states=['主要效果','差异待核','老兵单面','暂无脚本'];
 filter.add(new Option('全部 · '+rows.length,''));
 for(const s of states)filter.add(new Option(s+' · '+rows.filter(x=>x.status===s).length,s));
 const index=rows.slice().sort((a,b)=>states.indexOf(a.status)-states.indexOf(b.status)||a.id-b.id)
  .map(x=>[x,Object.values(x).join(' ').toLowerCase()]);
 function select(x,b){
  list.querySelector('[aria-current]')?.removeAttribute('aria-current');
  b.setAttribute('aria-current','true');
  get('section').scrollTop=0;
  get('section small').textContent=[x.status,'#'+x.id,x.code,x.nation,x.kind,x.cost+'K',x.stats,x.traits,x.armor?'重甲 '+x.armor:''].filter(Boolean).join(' · ');
  get('h2').textContent=x.title;
  get('p').textContent=x.text||'无独立牌面文字';
  get('#ks3Note').textContent=x.note;
  get('pre').textContent=x.script;
  get('pre').hidden=!x.script;
  get('details p').textContent=[x.callbacks,x.calls].filter(Boolean).join('\n')||'未列出';
  use.disabled=!x.script||!canLoad(x);
  use.textContent=!x.script?'暂无脚本':use.disabled?'请先切换卡牌类型为'+({order:'指令',gotcha:'反制'}[x.kind]||'单位'):'载入效果脚本';
  use.onclick=()=>{if(loadScript(x))panel.close()};
 }
 function render(){
  list.replaceChildren();
  const q=search.value.trim().toLowerCase();
  for(const [x,str] of index){
   if((filter.value&&x.status!==filter.value)||!str.includes(q))continue;
   const b=document.createElement('button');
   b.textContent=x.title;
   const label=document.createElement('small');
   label.textContent=x.status+' · '+x.code;
   b.append(label);list.append(b);b.onclick=()=>select(x,b);
  }
  list.scrollTop=0;
  get('b').textContent=list.childElementCount+' 张匹配';
  get('section').hidden=!list.firstChild;
  list.firstChild?.click()
 }
 filter.onchange=search.oninput=render;
 get('#ks3Close').onclick=()=>panel.close();
 panel.onclose=()=>panel.remove();
 render();panel.showModal()
}
