# SPDX-License-Identifier: GPL-3.0-only
"""Build an isolated Windows application from source and pinned runtime assets."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parent
SRC = ROOT / "src"
SHA256 = "6e96fa730f3e799307d156dc927b12c44404d6bd28331f02fc6a6200a3012418"


def run(*args):
    subprocess.run(args, check=True, cwd=ROOT)


def assemble(archive, out):
    with archive.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != SHA256:
            raise SystemExit("请使用 v1.0.0-beta.1 原始 Windows ZIP，文件校验失败。")
    if out.exists():
        raise SystemExit(f"请指定新的输出目录，已有目录保留不动：{out}")
    out.mkdir(parents=True)
    app = out / "积木工坊"
    comp = app / "组件"
    with zipfile.ZipFile(archive) as z:
        for entry in z.infolist():
            name = entry.filename
            if entry.is_dir() or not name.startswith(("积木工坊/组件/", "积木工坊/外部工具/", "积木工坊/使用说明.txt")):
                continue
            if name.startswith(("积木工坊/组件/tools/Blocks.", "积木工坊/组件/tools/ArTool.")):
                continue
            z.extract(entry, out)
    for project, mode in [("Blocks", "Debug"), ("ArTool", "Release")]:
        proj = SRC / project / (project + ".csproj")
        run("dotnet", "build", proj, "-c", mode, "--output", out / project,
            "-p:WorkshopTools=" + str(comp / "tools"), "-p:NuGetAudit=false")
        for ext in [".dll", ".deps.json", ".runtimeconfig.json"]:
            shutil.copy2(out / project / (project + ext), comp / "tools")
    shutil.copytree(SRC / "web", comp / "web", dirs_exist_ok=True)
    shutil.copytree(SRC / "data", comp, dirs_exist_ok=True)
    # Keep UI and compiler definitions in sync when a contributor edits the catalog.
    state_file = comp / "state.json"
    state = json.loads(state_file.read_bytes())
    for field, filename in [("catalog", "catalog"), ("lib", "events"),
                            ("defaults", "defaults"), ("cards", "defaults")]:
        state[field] = json.loads((comp / (filename + ".json")).read_bytes())
    state_file.write_text(json.dumps(state, ensure_ascii=False), encoding="utf-8")
    run(sys.executable, "-m", "PyInstaller", "--noconfirm", "--noupx",
        "--onedir", "--windowed", "--name", "积木工坊",
        "--specpath", out / "spec", "--distpath", out / "dist",
        "--workpath", out / "work", SRC / "desktop" / "desktop.py")
    shutil.copytree(out / "dist" / "积木工坊", app, dirs_exist_ok=True)
    shutil.copy2(ROOT / "LICENSE", app / "LICENSE")
    print(app / "积木工坊.exe")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--out", type=Path, default=ROOT / "build" / "local")
    args = parser.parse_args()
    assemble(args.archive.resolve(), args.out.resolve())
