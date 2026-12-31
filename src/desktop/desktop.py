import json,os,threading,shutil,subprocess as sp,tempfile,hashlib,time,mimetypes,re,gzip,struct
from pathlib import Path as P
from http.server import ThreadingHTTPServer,BaseHTTPRequestHandler
from urllib.parse import unquote,urlsplit
import desktop_install as install,kmod_desktop as desktop
import sys,webbrowser,ctypes,urllib.request
APP=P(sys.executable if getattr(sys,'frozen',False) else __file__).resolve().parent
ROOT=APP/'组件'
os.chdir(ROOT)
DATA=APP/'作品'
OUT=APP/'导出'
for f in [DATA,OUT]:f.mkdir(exist_ok=True)
mimetypes.init()
# On Windows SO_REUSEADDR can send requests to another workshop instance.
ThreadingHTTPServer.allow_reuse_address=False
ThreadingHTTPServer.request_queue_size=64
last=time.monotonic()
job={}
defaults=json.loads(P('defaults.json').read_bytes())
static={('/'+p.relative_to('web').as_posix()):p for p in P('web').rglob('*')if p.is_file()}
static.update({'/mix/'+p.stem:p for p in P('recipes').glob('*.json')})
keylock=threading.Lock()
slots=threading.BoundedSemaphore(2)
jobs={}
def valid(b):
 if len(b['cards'])!=26 or not isinstance(b['layout'],(dict,list)):raise ValueError('请检查卡槽和画布')
 for c,v in zip(b['cards'],defaults):
  if any(c[k]!=v[k] for k in ('name','code','id')):raise ValueError('卡槽编号有误')
  if not c['title'].isprintable() or not c['title'].strip() or len(c['title'].encode('utf-16le'))>64 or c['title'].startswith('-') or any(x in c['title']for x in '"\\'):raise ValueError('请检查卡名')
  if any(type(c[k])!=int or not 0<=c[k]<=99 for k in ('cost','atk','hp','operation','armor')):raise ValueError('数值有误')
  if c['nation'] not in 'USA Britain Soviet Japan Germany France Italy Poland Finland Anzac Neutral'.split():raise ValueError('无效国家')
  if len(c['rules'])>65:raise ValueError('单牌事件过多')
  for k in ['art','stamp','texture']:
   tag=(c.get('visual')or{}).get(k)
   if tag and not re.fullmatch('[0-9a-f]{64}'+(r'\.bgra'if k=='texture'else r'\.png'),tag):raise ValueError('素材编号无效')
def atomic(path,raw):
 with tempfile.NamedTemporaryFile(dir=path.parent,delete=False)as f:f.write(raw)
 os.replace(f.name,path)
def run(*args,cwd=ROOT):
 x=sp.run([ROOT/args[0],*args[1:]],creationflags=sp.CREATE_NO_WINDOW,cwd=cwd,capture_output=True,timeout=45,env=dict(os.environ,DOTNET_ROLL_FORWARD='LatestPatch',DOTNET_EnableDiagnostics='0'))
 if x.returncode:raise ValueError((x.stderr or x.stdout).decode('utf8','replace').splitlines()[0][:140] if x.stderr or x.stdout else '编译失败')
 return x.stdout
def compile_job(home,job,data,folder):
 try:
  with tempfile.TemporaryDirectory(dir=DATA)as tmp:
   tmp=P(tmp);stage=tmp/'stage';plans=tmp/'cards.json';plans.write_text(json.dumps(data,ensure_ascii=False),'utf8')
   shutil.copytree(ROOT/'inputs',tmp/'inputs')
   for name in ('refs.json','events.json','catalog.json'):shutil.copy2(ROOT/name,tmp/name)
   run('rt/dotnet.exe',ROOT/'tools/Blocks.dll',plans,stage,cwd=tmp)
   tex=stage/'kards/Content/Assets/Textures/DIY/Images/Japan';shutil.copytree('art',tex,dirs_exist_ok=True)
   reg=P('inputs/kards/AssetRegistry.bin')
   for i,c in enumerate(data):
    name=c['name'];key=(c.get('visual')or{}).get('texture')
    if key:
     raw=(home/key).read_bytes()
     path=tex/('t_'+name+'.uexp')
     src=path.read_bytes()
     if len(raw)!=1022*1022*4 or len(src)!=148+len(raw):raise ValueError('卡图尺寸无效')
     path.write_bytes(src[:120]+raw+src[-28:])
    job['message']=f'正在登记卡牌 {i+1} / 26…'
    dest=tmp/('reg%d'%(i%2))
    run('rt/dotnet.exe','tools/ArTool.dll','--base',reg,'--template','card_unit_mod_kamikaze_06_card','--name',name,'--folder','/Game/Blueprints/Cards/Japan/CovertOp/units','--out',dest,'--image',f'/Game/Assets/Textures/DIY/Images/Japan/t_{name}.t_{name}','--title',c['title'],'--faction',c['nation'])
    if not dest.is_file():raise ValueError('登记失败')
    reg=dest
   shutil.copyfile(reg,stage/'kards/AssetRegistry.bin')
   pak=tmp/'made.pak'
   run('tools/repak.exe','pack','-q','--version','V11','--compression','Zlib',stage,pak)
   names=run('tools/repak.exe','list',pak).decode('utf8').splitlines()
   if len(names)!=109 or set(names)!={x.relative_to(stage).as_posix()for x in stage.rglob('*') if x.is_file()}:raise ValueError('包目录校验失败')
   raw=pak.read_bytes()
   if len(raw)>128*1024*1024:raise ValueError('卡包过大')
   filename='Workshop_'+time.strftime('%Y%m%d_%H%M%S')+'_1998_P.pak'
   dest=OUT/filename
   if dest.exists():raise ValueError('文件已存在，请稍后重试')
   os.rename(pak,dest)
   msg='已导出 '+filename
   failed=False
   if folder:
    try:msg+=' · '+install.manage(home,folder,dest)['message']
    except Exception as e:failed=True;msg+=' · 装入失败，已保留导出文件。'+str(e)
   with keylock:job.update(busy=False,error=failed,message=msg)
 except Exception as e:
  with keylock:job.update(error=True,busy=False,message='打包失败，请检查积木和卡图。'+str(e)[:150])
 finally:slots.release()
class Handler(BaseHTTPRequestHandler):
 def log_message(self,*a):pass
 def respond(self,b,kind='application/json',code=200):
  if not isinstance(b,bytes):b=json.dumps(b,ensure_ascii=False).encode()
  self.send_response(code);self.send_header('Cache-Control','no-store');self.send_header('X-Frame-Options','DENY');self.send_header('Content-Security-Policy',"default-src 'self' data: blob:; script-src 'self' 'unsafe-inline' 'unsafe-eval'; style-src 'self' 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'")
  if len(b)>2000 and ('json'in kind or 'javascript'in kind or 'text/'in kind or 'octet'in kind and len(b)==1022*1022*4) and 'gzip'in self.headers.get('Accept-Encoding',''):
   b=gzip.compress(b,compresslevel=2);self.send_header('Content-Encoding','gzip')
  self.send_header('Content-Type',kind);self.send_header('Content-Length',str(len(b)));self.end_headers();self.wfile.write(b)
 def do_GET(self):self.handle_it(False)
 def do_POST(self):self.handle_it(True)
 def handle_it(self,post):
  try:
   p=unquote(urlsplit(self.path).path)
   global last
   if self.headers.get('Host')!=host or self.headers.get('Sec-Fetch-Site')=='cross-site':return self.send_error(403)
   if post and (self.headers.get('Origin')!='http://'+host or self.headers.get('X-Factory')!='17'):return self.send_error(403)
   last=time.monotonic()
   home=DATA;state=home/'设计.json'
   if p=='/ping':return self.respond(dict(app='workshop26',root=str(APP)))
   if post:
    if p in ('/kmod/launch','/kmod/examples','/kmod/builds'):
     return self.respond(dict(message=desktop.action(p.split('/')[-1])))
    if p=='/folder':
     os.startfile(OUT);return self.respond({})
    size=int(self.headers.get('Content-Length','-1'))
    if not 0<=size<=12000000:return self.send_error(413)
    if p=='/script/check':
     from script_check import check_card
     if not 0<size<=150000 or self.headers.get('Transfer-Encoding'):return self.send_error(413)
     return self.respond(check_card(json.loads(self.rfile.read(size)),defaults,ROOT))
    raw=self.rfile.read(size)
    if p=='/install/detect':
     prev=home/'上次装包目录.txt'
     previous=prev.read_text('utf8') if prev.exists() else ''
     paths=install.detect(APP,previous)
     return self.respond(dict(paths=paths,previous=previous if previous in paths else ''))
    if p in ('/install/check','/install/remove'):
     with keylock:
      if p.endswith('remove') and job.get('busy'):raise ValueError('请等待导出完成')
      return self.respond(install.manage(home,json.loads(raw)['path'],remove=p.endswith('remove')))
    if p in ['/visual/png' ,'/visual/bgra']:
     ext=p[8:]
     if not (len(raw)==1022*1022*4 if ext=='bgra' else raw.startswith(b'\x89PNG\r\n\x1a\n')):raise ValueError('图片格式无效')
     key=hashlib.sha256(raw).hexdigest()+'.'+ext
     if not (home/key).exists():
      if shutil.disk_usage(DATA).free<200000000:raise ValueError('磁盘空间不足')
      atomic(home/key,raw)
     return self.respond(dict(key=key))
    if p not in ['/build','/save']:return self.send_error(404)
    payload=json.loads(raw);valid(payload);folder=self.headers.get('X-Target','');folder=unquote(folder)
    with keylock:
     if job.get('busy'):raise ValueError('请等待当前导出完成')
     if state.exists():atomic(home/'上次设计.json',state.read_bytes())
     atomic(state,raw)
     job.clear();job.update(message='已保存到作品目录',busy=False,error=False)
     if p=='/build':
      slots.acquire()
      job.update(message='正在编译 26 张卡…',busy=True)
      threading.Thread(target=compile_job,args=(home,job,payload['cards'],folder),daemon=True).start()
     return self.respond(job)
   if p=='/state':
    d=json.loads(P('state.json').read_bytes())
    if state.exists():d.update(json.loads(state.read_bytes()))
    return self.respond(d)
   if p=='/status':
    with keylock:return self.respond(job)
   if p.startswith('/visual/base/')and p[13:]in {c['name']for c in defaults}:return self.respond(P('art/t_'+p[13:]+'.uexp').read_bytes()[120:-28],'application/octet-stream')
   if re.fullmatch(r'/visual/file/[a-f0-9]{64}\.png',p):return self.respond((home/p[13:]).read_bytes(),'image/png')
   if p in static:
    f=static[p];return self.respond(f.read_bytes(),mimetypes.guess_type(f.name)[0] or 'application/json')
   self.send_error(404)
  except (ConnectionError,BrokenPipeError):pass
  except Exception as e:self.respond(dict(message=str(e)[:120]),code=400)

def main():
 global host
 ports=range(19825,19845)
 for port in (reversed(ports) if '--check' in sys.argv else ports):
  host='127.0.0.1:'+str(port)
  address='http://'+host+'/index.html'
  try:server=ThreadingHTTPServer(('127.0.0.1',port),Handler)
  except OSError:
   try:
    with urllib.request.build_opener(urllib.request.ProxyHandler({})).open('http://'+host+'/ping',timeout=.4) as resp:info=json.load(resp)
    if info==dict(app='workshop26',root=str(APP)):
     os.startfile(address);return
   except Exception:pass
   continue
  server.timeout=2
  if '--check' not in sys.argv:os.startfile(address)
  while job.get('busy') or time.monotonic()-last<300:server.handle_request()
  server.server_close();return
 raise OSError('工坊端口均被占用')
if __name__=='__main__':
 try:main()
 except Exception as e:ctypes.windll.user32.MessageBoxW(0,str(e),'积木工坊',16)
