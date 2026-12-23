(()=>{
'use strict';
const offline=window.diyAdapter;
const id=s=>document.getElementById(s),mini=id('visualMini'),dialog=document.createElement('dialog');
dialog.id='visualDialog';
dialog.innerHTML=`
<div class="vtop"><strong>卡面工作台</strong><span id="vtitle"></span><button id="vcancel">取消</button></div>
<div class="vbody"><div class="vstage" id="vdrop">
<canvas id="vcanvas" width="1000" height="1404"></canvas>
<small id="vhint">拖动插画调整构图 · 滚轮缩放</small>
</div><div class="vtools">
<h3>插画与徽标</h3>
<div class="vrow"><button id="vart">导入卡图</button><button id="vreset">重置构图</button><button id="vbase">原始卡图</button></div>
<p>支持 PNG、JPG、WebP。可以把图片拖到左侧预览区。</p>
<div class="vrow"><button id="vstamp">导入徽标</button><button id="vclear">移除徽标</button><button id="vswitch">编辑徽标</button></div>
<label>缩放<input type="range" id="vz" min="100" max="500"><output></output></label>
<label>水平<input type="range" id="vx" min="-100" max="100"><output></output></label>
<label>垂直<input type="range" id="vy" min="-100" max="100"><output></output></label>
<p>卡图和徽标会一起写入游戏贴图。徽标可拖动，建议避开卡框边缘。</p>
<hr><div class="vrow"><b>导出</b><button id="vpng">整卡 PNG</button><button id="vpic">游戏卡图 PNG</button></div>
<input id="vfile" type="file" accept="image/jpeg,image/png,image/webp,image/avif" hidden>
</div></div><div class="vbottom"><span id="vmsg" role="status"></span><button id="vall">还原全部外观</button><button class="primary" id="vapply">应用到当前卡</button></div>`;
document.body.append(dialog);
if(offline){
 id('vapply').textContent='应用并保存';
 id('vbase').textContent='清空插画';
 const notes=dialog.querySelectorAll('.vtools p');
 notes[1].textContent='插画和徽标会一起导出。可切换编辑图层，分别调整位置和大小。';

}
const cv=id('vcanvas'),create=n=>Object.assign(document.createElement('canvas'),{width:n,height:n}),cache=new Map(),root='/CardMake/';
const countries={USA:'美国',Soviet:'苏联',Britain:'英国',Germany:'德国',Japan:'日本',France:'法国',Italy:'意大利',Finland:'芬兰',Poland:'波兰',Anzac:'中立'};
const kinds={infantry:'步兵',fighter:'战斗机',artillery:'炮兵',tank:'坦克',bomber:'轰炸机',order:'指令',gotcha:'反制指令'};
const initial=()=>({zoom:1,x:0,y:0,sz:22,sx:78,sy:22});
let c,v,stamp=false,busy=false,version=0,miniVersion=0,miniTimer,miniKey='',currentFrame,renderPromise;
function msg(s,err=false){id('vmsg').textContent=s;id('vmsg').style.color=err?'#bb392e':'#356258'}
function remember(key,loader){
 if(cache.has(key))return cache.get(key);
 if(cache.size>=34)cache.delete(cache.keys().next().value);
 const p=loader().catch(e=>{cache.delete(key);throw e});cache.set(key,p);return p
}
function file(url){return remember(url,async()=>{const i=new Image();i.src=url;await i.decode();return i})}
function nativeArt(name){return remember(name,async()=>{
 if(offline)return offline.blank();
 const r=await fetch('/visual/base/'+name);if(!r.ok)throw Error('无法读取样卡贴图，请重启工坊服务');
 const a=new Uint8ClampedArray(await r.arrayBuffer());swap(a);
 const x=create(1022);x.getContext('2d').putImageData(new ImageData(a,1022,1022),0,0);return x
})}
function swap(a){for(let i=0;i<a.length;i+=4){const b=a[i];a[i]=a[i+2];a[i+2]=b}}
async function send(body,ext){
 if(offline)return offline.store(body);
 const r=await fetch('/visual/'+ext,{method:'POST',headers:{'X-Factory':'17'},body});
 if(!r.ok)throw Error((await r.json().catch(()=>null))?.message||'写入失败，请重启工坊服务');
 return (await r.json()).key
}
const png=x=>new Promise((resolve,reject)=>x.toBlob(b=>b?resolve(b):reject(Error('无法生成 PNG')),'image/png'));
const external=k=>offline?remember(k,()=>offline.read(k)):file('/visual/file/'+k);
function layout(img,m){
 const sc=Math.max(1022/img.width,1022/img.height)*m.zoom;
 const w=img.width*sc,h=img.height*sc;
 return {w,h,x:(1022-w)*(1-m.x/100)/2,y:(1022-h)*(1-m.y/100)/2}
}
async function paint(card,m){
 const isUnit=!['order','gotcha'].includes(card.kind),air=['fighter','bomber'].includes(card.kind);
 const country=countries[card.nation]||'中立',type=kinds[card.kind];
 const [art,logo,frame,flag,symbol,rarity]=await Promise.all([
  m.art?external(m.art):nativeArt(card.name),m.stamp?external(m.stamp):null,
  file(root+'frame/'+(isUnit?'单位':'指令')+'边框.avif'),
  file(root+'country/'+country+(isUnit?(country==='中立'?'单位':air?'空军':'陆军'):'')+'.avif'),
  file(root+(['指令','反制指令'].includes(type)?'command/':'unit/')+type+'.avif'),
  file(root+'rarity/普通.avif'),
  document.fonts.load('100px FactoryNum')
 ]);
 const pic=create(1022),g=pic.getContext('2d'),box=layout(art,m);g.imageSmoothingQuality='high';
 g.drawImage(art,box.x,box.y,box.w,box.h);
 if(logo){let s=10.22*m.sz/Math.max(logo.width,logo.height),w=logo.width*s,h=logo.height*s;g.drawImage(logo,m.sx*10.22-w/2,m.sy*10.22-h/2,w,h)}
 const out=create(1000);out.height=1404;
 const ctx=out.getContext('2d');ctx.imageSmoothingQuality='high';ctx.beginPath();ctx.roundRect(0,0,1000,1404,28);ctx.clip();
 const height=isUnit?861:812;
 ctx.fillStyle='#d6cebb';ctx.fillRect(0,0,1000,1404);ctx.drawImage(pic,0,(1022-height*1022/950)/2,1022,height*1022/950,25,190,950,height);
 ctx.drawImage(frame,0,0,1000,1404);
 function fit(image,x,y,w,h){if(!image)return;const k=Math.min(w/image.width,h/image.height);ctx.drawImage(image,x-image.width*k/2,y-image.height*k/2,image.width*k,image.height*k)}
 if(isUnit)ctx.drawImage(flag,192,25);else fit(flag,896,105,112,112);
 ctx.drawImage(symbol,isUnit?163:455,isUnit?937:909);
 ctx.drawImage(rarity,500-rarity.width/2,1348);
 function text(str,x,y,size,max,color='#2d302d',font='FactoryNum'){
  ctx.font='bold '+size+'px '+font;ctx.fillStyle=color;ctx.textAlign='center';ctx.textBaseline='middle';ctx.fillText(String(str),x,y,max)
 }
 const ink='#c6c3ac';text(card.cost,card.cost<10?76:81,103,card.cost<10?157:106,card.cost<10?103:119,ink);
 text('K',148,isUnit?72:106,48,38,'#d78a39');
 if(isUnit){text(card.operation,148,136,57,48,ink);text(card.atk,259,1041,122,126,ink);text(card.hp,736,1041,122,126,ink)}
 text(card.title,512,106,78,613,isUnit?ink:'#363932','"Microsoft YaHei",sans-serif');
 const lines=[];let size=48,top=isUnit?1122:1018;
 for(;size>=20;size-=2){
  ctx.font='bold '+size+'px "Microsoft YaHei",sans-serif';lines.length=0;
  for(const p of card.words.split('\n')){let line='';for(const ch of p){if(ctx.measureText(line+ch).width>855&&line){lines.push(line);line=''}line+=ch}if(line)lines.push(line)}
  if(lines.length*size*1.26<=1338-top)break
 }
 const maxLines=Math.floor((1338-top)/(size*1.26)),cut=lines.length>maxLines;
 if(cut){lines.length=maxLines;lines[maxLines-1]+='…'}
 lines.forEach((s,i)=>text(s,500,(top+1338)/2+(i-(lines.length-1)/2)*size*1.26,size,858,'#373932','"Microsoft YaHei",sans-serif'));
 return {out,pic,art,cut,height}
}
function snapshot(){
 const card=deck[idx];
 if(offline)return {...card,words:card.intro};
 const [head,...rows]=id('rules').children,skip=['order','gotcha'].includes(card.kind)?2:3;
 const keywords=head?.textContent.split(' · ').slice(skip).join(' · ');
 return {...card,words:[keywords,rows.map(x=>x.textContent).join(' ').trim()||card.intro].filter(Boolean).join('\n')}
}
window.previewCardVisual=()=>{
 if(!loaded||!deck?.[idx])return;
 const card=snapshot(),key=JSON.stringify([card.name,card.kind,card.title,card.nation,card.cost,card.atk,card.hp,card.operation,card.words,card.visual]);
 if(miniKey===key)return;miniKey=key;
 const n=++miniVersion;clearTimeout(miniTimer);
 miniTimer=setTimeout(async()=>{try{
  const {out}=await paint(card,{...initial(),...card.visual});if(n!==miniVersion)return;
  mini.getContext('2d').clearRect(0,0,mini.width,mini.height);mini.getContext('2d').drawImage(out,0,0,mini.width,mini.height)
 }catch(e){if(n===miniVersion)miniKey=''}},150)
};
function render(){
 const n=++version;currentFrame=null;
 renderPromise=paint(c,{...v}).then(frame=>{
  if(n!==version)return;currentFrame=frame;
  const ctx=cv.getContext('2d');ctx.clearRect(0,0,1000,1404);ctx.drawImage(frame.out,0,0);
  msg(frame.cut?'预览文字过长，末尾已省略。':c.nation==='Anzac'?'素材未含澳新图标，预览暂用中立图标。':'1000 × 1404 · 预览排版与游戏可能有差异。')
 }).catch(e=>{if(n===version)msg('预览失败，请检查素材。'+e.message,true)})
}
function controls(){
 stamp=stamp&&!!v.stamp;
 id('vswitch').disabled=!v.stamp;id('vswitch').textContent=stamp?'编辑插画':'编辑徽标';
 id('vclear').disabled=!v.stamp;
 id('vhint').textContent=stamp?'拖动徽标调整位置 · 滚轮改变大小':'拖动插画调整构图 · 滚轮缩放';
 for(const [k,lo,hi,value]of [['vz',stamp?3:100,stamp?80:500,stamp?v.sz:Math.round(v.zoom*100)],['vx',stamp?0:-100,100,stamp?v.sx:v.x],['vy',stamp?0:-100,100,stamp?v.sy:v.y]]){
  const input=id(k);input.min=lo;input.max=hi;input.value=value;input.nextElementSibling.textContent=input.value+'%'
 }

}
function change(){controls();render()}
function block(on){busy=on;for(const el of dialog.querySelectorAll('button,select,input'))el.disabled=on;if(!on)controls()}
async function task(fn){if(busy)return;block(true);try{await fn()}catch(e){msg(e.message,true)}finally{block(false)}}
function upload(file,k){if(!file)return;return task(async()=>{
 if(file.size>40000000||!['image/png','image/jpeg','image/webp','image/avif'].includes(file.type))throw Error('请选择 40 MB 以内的 PNG、JPG、WebP 或 AVIF');
 const bitmap=await createImageBitmap(file),s=Math.min(1,(k==='art'?3072:1024)/Math.max(bitmap.width,bitmap.height)),x=create(Math.max(1,Math.round(bitmap.width*s)));x.height=Math.max(1,Math.round(bitmap.height*s));
 const ctx=x.getContext('2d');ctx.imageSmoothingQuality='high';ctx.drawImage(bitmap,0,0,x.width,x.height);bitmap.close();
 v[k]=await send(await png(x),'png');delete v[k+'Choice'];
 if(k==='art'){Object.assign(v,{zoom:1,x:0,y:0});stamp=false}
 if(k==='stamp'){Object.assign(v,{sz:22,sx:78,sy:22});stamp=true}
 change()
})}
function pick(k){const file=id('vfile');file.value='';file.onchange=()=>upload(file.files[0],k);file.click()}
id('vart').onclick=()=>pick('art');id('vstamp').onclick=()=>pick('stamp');
id('vdrop').ondragover=e=>e.preventDefault();id('vdrop').ondrop=e=>{e.preventDefault();upload(e.dataTransfer.files[0],'art')};
id('vreset').onclick=()=>{Object.assign(v,stamp?{sz:22,sx:78,sy:22}:{zoom:1,x:0,y:0});change()};
id('vbase').onclick=()=>{delete v.art;stamp=false;id('vreset').click()};
id('vclear').onclick=()=>{delete v.stamp;change()};
id('vswitch').onclick=()=>{stamp=!stamp;controls()};
id('vall').onclick=()=>{v=initial();change()};
for(const key of ['vz','vx','vy'])id(key).oninput=()=>{
 const [z,x,y]=['vz','vx','vy'].map(k=>Number(id(k).value));Object.assign(v,stamp?{sz:z,sx:x,sy:y}:{zoom:z/100,x,y});change()
};
let drag;
cv.onpointerdown=e=>{if(busy||!currentFrame)return;cv.setPointerCapture(e.pointerId);drag={px:e.clientX,py:e.clientY,start:{...v},frame:currentFrame}};
cv.onlostpointercapture=()=>drag=null;
cv.onpointermove=e=>{
 if(!drag||busy)return;const {px,py,start,frame}=drag,r=cv.getBoundingClientRect(),dx=(e.clientX-px)*1000/r.width/950,dy=(e.clientY-py)*1404/r.height/950;
 const box=layout(frame.art,start),clamp=(n,lo)=>Math.round(Math.min(100,Math.max(lo,n)));
 if(stamp){v.sx=clamp(start.sx+100*dx,0);v.sy=clamp(start.sy+100*dy,0)}
 else{v.x=box.w>1022?clamp(start.x+dx*204400/(box.w-1022),-100):0;v.y=box.h>1022?clamp(start.y+dy*204400/(box.h-1022),-100):0}
 change()
};
cv.onwheel=e=>{e.preventDefault();if(!busy){const z=id('vz');z.value=Number(z.value)-Math.sign(e.deltaY)*(stamp?2:8);z.oninput()}};
function download(pic){return task(async()=>{
 await renderPromise;if(!currentFrame)throw Error('预览尚未生成');
 if(window.FactoryPNG){window.FactoryPNG.exportPng((pic?currentFrame.pic:currentFrame.out).toDataURL('image/png').split(',')[1]);return}
 const url=URL.createObjectURL(await png(pic?currentFrame.pic:currentFrame.out)),a=document.createElement('a');
 a.download=c.title+(pic?'_卡图':'_整卡')+'.png';a.href=url;a.click();setTimeout(()=>URL.revokeObjectURL(url),10000)
})}
id('vpng').onclick=()=>download(false);id('vpic').onclick=()=>download(true);
dialog.oncancel=e=>{if(busy)e.preventDefault()};
id('vcancel').onclick=()=>dialog.close();
id('vapply').onclick=()=>task(async()=>{
 await renderPromise;if(!currentFrame)throw Error('请先完成卡面预览');
 if(c.name!==deck[idx].name)throw Error('卡槽已切换，请重新打开卡面工作台');
 if(!offline&&(v.art||v.stamp||v.zoom!==1||v.x||v.y)){
  const bytes=currentFrame.pic.getContext('2d').getImageData(0,0,1022,1022).data;swap(bytes);v.texture=await send(bytes,'bgra')
 }else delete v.texture;
 if(offline){offline.save(v);dialog.close();return}
 deck[idx].visual={...v};dirty=true;refresh();keepDraft();dialog.close();notice('外观已应用到当前卡槽。点击「保存全部」保存到作品目录，或直接打包。')
});
id('visualOpen').onclick=()=>{
 if(!loaded||!deck?.[idx])return;refresh();c=snapshot();v=initial();for(const key of [...Object.keys(v),'art','stamp'])if(c.visual?.[key]!=null)v[key]=c.visual[key];stamp=false;
 id('vtitle').textContent=c.title+' · '+kinds[c.kind];cv.getContext('2d').clearRect(0,0,1000,1404);msg('正在预览…');dialog.showModal();change()
};
if(typeof loaded!=='undefined'&&loaded)window.previewCardVisual()
})();
