"""Compile one workshop slot in a disposable directory without saving the deck."""
import json
import subprocess
import tempfile
import threading
from pathlib import Path


_gate = threading.BoundedSemaphore(1)

def check_card(data, defaults, root):
    dotnet = root/'rt/dotnet.exe'
    dll = root/'tools/Blocks.dll'
    index = data['index']
    if type(index) is not int or not 0 <= index < len(defaults):
        raise ValueError('卡位无效')
    base = defaults[index]
    card = {**base, **{k:data['card'][k] for k in
            ('title','kind','nation','atk','hp','armor','operation','cost','rules','traits','intro')}}
    if not _gate.acquire(blocking=False):
        raise ValueError('正在试编译其他脚本，请稍后重试')
    try:
        with tempfile.TemporaryDirectory(prefix='KardScript-') as tmp:
            path = Path(tmp)/'plan.json'
            stage = Path(tmp)/'stage'
            path.write_text(json.dumps([card],ensure_ascii=False),'utf8')
            proc = subprocess.run([dotnet,dll,path,stage],cwd=root,capture_output=True,
                                  timeout=30,creationflags=subprocess.CREATE_NO_WINDOW)
            if proc.returncode:
                reason = (proc.stderr or proc.stdout).decode('utf8','replace').splitlines()
                raise ValueError(next((s[:350] for s in reason if s.strip()),'编译失败'))
            for ext in ('.uasset','.uexp'):
                if not any(p.stat().st_size for p in stage.rglob(base['name']+ext)):
                    raise ValueError('未生成卡牌文件 '+ext)
            return {'ok':True}
    finally:
        _gate.release()
