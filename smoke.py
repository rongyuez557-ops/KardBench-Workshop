# SPDX-License-Identifier: GPL-3.0-only
"""Compile a fresh set of default cards using a disposable copy of a local build."""
import argparse
import json
from pathlib import Path
import shutil
import socket
import subprocess
import tempfile
import time
import urllib.request

http = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def request(base, path, data=None):
    headers = {"Origin": base, "X-Factory": "17"}
    payload = json.dumps(data).encode() if data is not None else None
    with http.open(urllib.request.Request(base + path, payload, headers), timeout=4) as r:
        return json.load(r)


def test(app):
    exe = app / "积木工坊.exe"
    with subprocess.Popen([str(exe), "--check"], cwd=app) as proc:
        try:
            for _ in range(16):
                time.sleep(0.5)
                for port in reversed(range(19825, 19845)):
                    base = f"http://127.0.0.1:{port}"
                    try:
                        with socket.create_connection(("127.0.0.1", port), timeout=0.06):
                            pass
                        info = request(base, "/ping")
                        if info.get("app") == "workshop26" and Path(info["root"]) == app:
                            break
                    except (OSError, ValueError, KeyError):
                        continue
                else:
                    continue
                break
            else:
                raise RuntimeError("未找到独立测试进程")
            state = request(base, "/state")
            assert len(state["cards"]) == 26
            check = request(base, "/script/check", {"index": 0, "card": state["cards"][0]})
            assert check["ok"]
            assert request(base, "/state")["cards"] == state["cards"]
            job = request(base, "/build", {k: state[k] for k in ("cards", "layout")})
            for _ in range(240):
                if not job["busy"]:
                    break
                time.sleep(0.5)
                job = request(base, "/status")
            if job.get("error") or job.get("busy"):
                raise RuntimeError(job)
            pak, = (app / "导出").glob("*.pak")
            entries = subprocess.check_output([app / "组件/tools/repak.exe", "list", pak])
            assert len(entries.splitlines()) == 109
            print("OK", len(state["cards"]), "cards,", len(entries.splitlines()), "files")
        finally:
            if proc.poll() is None:
                proc.terminate()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("app", type=Path)
    args = parser.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        dest = Path(tmp).resolve() / "workshop"
        shutil.copytree(args.app, dest, ignore=shutil.ignore_patterns("作品", "导出", "外部工具"))
        test(dest)
