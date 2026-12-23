from pathlib import Path as P
import os,ctypes,winreg,hashlib,tempfile,shutil,re,json,threading
lock=threading.Lock()
pack='KardBench_Workshop26_1998_P.pak'
def check(path):
 v=str(path).strip().strip('"')
 if not re.match(r'^[a-zA-Z]:[\\/]',v) or ctypes.windll.kernel32.GetDriveTypeW(v[:2]+'\\') not in (2,3):raise ValueError('请选择本地磁盘中的游戏目录')
 start=P(v).resolve()
 for root in [start,*list(start.parents)[:4],start/'游戏',start/'game',start/'KardBench'/'游戏',start/'default'/'game']:
  p=root/'kards/Content/Paks'
  if (p/'kards-Windows.pak').is_file() and (root/'kards/Binaries/Win64/kards-Win64-Shipping.exe').is_file():
   if p.resolve()!=p:raise ValueError('资源目录有重定向，请选择实际安装位置')
   return p
 raise ValueError('未找到 kards-Windows.pak 和 Win64 游戏程序，请选择游戏根目录或 Paks 文件夹')
def detect(app,prev):
 seen=set();options=[]
 def add(f):
  try:
   p=check(f)
   if p not in seen:seen.add(p);options.append(str(p))
  except (ValueError,OSError,RuntimeError):pass
 if prev:add(prev)
 for f in [app,app.parent,P.home()/'Desktop',P.home()/'Downloads',P.home()/'Documents']:
  add(f)
  for c in f.glob('*'):
   if re.search('kard|游戏|私服',c.name,re.I):add(c)
 roots=[]
 try:
  with winreg.OpenKey(winreg.HKEY_CURRENT_USER,r'Software\Valve\Steam') as k:roots.append(P(winreg.QueryValueEx(k,'SteamPath')[0]))
 except OSError:pass
 for l in 'CDEFGHIJKLMNOPQRSTUVWXYZAB':
  d=P(l+':/')
  if ctypes.windll.kernel32.GetDriveTypeW(str(d))!=3:continue
  roots.extend([d/'SteamLibrary',d/'Program Files (x86)/Steam',d/'Steam'])
  for base in [d,d/'Games',d/'游戏',d/'Program Files',d/'Program Files (x86)']:
   for c in base.glob('*'):
    if re.search('kard|游戏|私服',c.name,re.I):add(c)
 for r in roots.copy():
  try:
   v=(r/'steamapps/libraryfolders.vdf').read_text('utf8')
   roots.extend(P(s.replace('\\\\','\\')) for s in re.findall(r'"path"\s+"([^"]+)"',v) if re.match(r'^[a-zA-Z]:',s))
  except (OSError,UnicodeError):pass
 for lib in set(roots):
  for folder in (lib/'steamapps/common').glob('*Kard*'):add(folder)
 return options
def digest(f):
 with f.open('rb') as s:return hashlib.file_digest(s,'sha256').hexdigest()
def manage(home,folder,src=None,remove=False):
 p=check(folder);target=p/pack
 if src is None and not remove:return {'path':str(p),'name':pack,'exists':target.is_file()}
 with lock:
  if p!=P(folder):raise ValueError('目录已改变，请重新确认')
  receipts=home/'装包记录';receipts.mkdir(exist_ok=True)
  tag=hashlib.sha256(str(p).lower().encode()).hexdigest()
  receipt=receipts/(tag+'.txt')
  if target.is_symlink() or target.exists() and (not receipt.exists() or digest(target)!=receipt.read_text('ascii')):
   raise ValueError('同名文件不属于本工坊或已被修改，已保留原文件')
  if remove:
   if not target.exists():raise ValueError('此目录没有工坊安装包')
   target.unlink();receipt.unlink(missing_ok=True)
   return {'message':'已移除工坊包，本地导出仍保留。'}
  if any(p.glob('Workshop_*_1998_P.pak')) or any(p.glob('*Factory26_1998_P.pak')):raise ValueError('检测到其他工坊卡包，请先移出，避免卡表冲突')
  with tempfile.NamedTemporaryFile(dir=p,prefix='Workshop-',suffix='.pending',delete=False) as tmp:pending=P(tmp.name)
  try:
   shutil.copyfile(src,pending)
   h=digest(src)
   if digest(pending)!=h:raise ValueError('复制校验失败')
   if target.exists():os.replace(pending,target)
   else:pending.rename(target)
   receipt.write_text(h,'ascii')
   (home/'上次装包目录.txt').write_text(str(p),'utf8')
  finally:pending.unlink(missing_ok=True)
  return {'message':'已装入 '+str(target)}
