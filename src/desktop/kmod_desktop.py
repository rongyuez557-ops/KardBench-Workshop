"""Optional Windows companion for the local workshop. No game or project writes."""
from pathlib import Path
import sys,os,subprocess,hashlib,ctypes,threading

BASE=Path(sys.executable).resolve().parent/'外部工具'/'KModStudio-0.5.7-Windows-x64-Debug'
EXE=BASE/'KModStudio.exe'
lock=threading.Lock()
FILES={'KModStudio.exe':'4526aac3ac47c65de66f99f715f56b35a2e2e4446fcb23e6d280a830cd97fdea',
       'KModStudio.pck':'f6400ea8788385dc272d56b5d077ca1fc8c73962f538331b130b2bffebfc2d51',
       'kmodrepak.dll':'2337ee1db8b2084c0d0315ec1438ba34ebdc54b5ee7d18d54ac6ec85f98b7d8e',
       'data_KModStudio_windows_x86_64/KModStudio.dll':'167b9abf288019f56ea642eab14357606f901f5b4ec8d6a36ec9557712b6136e'}
child=None
def present():return os.name=='nt' and all((BASE/x).is_file() for x in FILES)
def running():return child is not None and child.poll() is None
def launch():
 global child
 if running():
  user=ctypes.windll.user32
  @ctypes.WINFUNCTYPE(ctypes.c_bool,ctypes.c_void_p,ctypes.c_void_p)
  def show(window,_):
   pid=ctypes.c_ulong()
   h=ctypes.c_void_p(window)
   user.GetWindowThreadProcessId(h,ctypes.byref(pid))
   if pid.value==child.pid and user.IsWindowVisible(h):
    if user.IsIconic(h):user.ShowWindow(h,9)
    user.SetForegroundWindow(h)
    return False
   return True
  user.EnumWindows(show,0)
  return 'KMod Studio 已在运行，可从任务栏切换。'
 if not present():raise ValueError('未找到完整的 Windows 工具目录。')
 for name,digest in FILES.items():
  if hashlib.sha256((BASE/name).read_bytes()).hexdigest()!=digest:raise ValueError('程序文件与配置的 0.5.7 版本不一致，请核对外部工具目录。')
 child=subprocess.Popen([str(EXE)],cwd=BASE,creationflags=subprocess.CREATE_NO_WINDOW)
 try:
  child.wait(timeout=.6)
  raise ValueError('程序已退出，请查看独立程序的调试日志。')
 except subprocess.TimeoutExpired:return '已启动 KMod Studio。工坊卡槽保持不变。'
def action(op):
 if op=='launch':
  with lock:return launch()
 if op not in ('examples','builds'):raise ValueError('未知操作')
 folder=BASE/('Examples' if op=='examples' else 'Builds')
 if op=='builds':folder.mkdir(exist_ok=True)
 if not folder.is_dir() or folder.resolve().parent!=BASE.resolve():raise ValueError('找不到工具子目录。')
 os.startfile(str(folder))
 return '已打开 '+folder.name+' 目录。'
