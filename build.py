"""Cross-build the standalone Windows download from the sources and baked assets."""
from pathlib import Path
import hashlib
import os
import shutil
import struct
import subprocess
import zlib

root = Path(__file__).resolve().parent
os.chdir(root)
out = root / "build"
out.mkdir(exist_ok=True)
bflat = Path(os.environ.get("BFLAT", "bflat"))
zig = str(os.environ.get("ZIG", "zig"))
env = os.environ.copy()
if bflat.is_absolute():
    env["LD_LIBRARY_PATH"] = str(bflat.parent / "lib64") + ":" + env.get("LD_LIBRARY_PATH", "")
prebuilt_engine = os.environ.get("CREEPS_PREBUILT_ENGINE")
if prebuilt_engine:
    # UI-only builds may reuse an explicitly supplied engine compiled from the same simulation source.
    engine_path = Path(prebuilt_engine).resolve()
    if engine_path != (out / "engine.dll").resolve():
        shutil.copyfile(engine_path, out / "engine.dll")
else:
    subprocess.run([str(bflat), "build", "src/World.cs", "src/Wire.cs", "src/GameMode.cs",
                    "--os", "windows", "--arch", "x64", "--target", "shared", "-Os",
                    "--no-globalization", "--no-stacktrace-data", "--no-debug-info",
                    "--langversion", "preview", "-o", str(out / "engine.dll")], env=env, check=True)
files = [*sorted((root / "app").iterdir()), out / "engine.dll",
         root / "vendor/sciter/sciter.dll", root / "licenses/ThirdParty.txt"]
raw = bytearray()
for file in files:
    data = file.read_bytes()
    name = file.name.encode("ascii")
    raw.extend(struct.pack("<II", len(name), len(data)) + name + data)
packed = zlib.compress(raw, 9)
payload_name = hashlib.sha256(packed).hexdigest() + ".bin"
(out / payload_name).write_bytes(packed)
identity = hashlib.sha256(raw).hexdigest()[:24]
(out / "package.h").write_text(f'#define PACKAGE_BYTES {len(packed)}\n#define CONTENT_BYTES {len(raw)}\n#define BUILD_ID L"{identity}"\n')
(out / "payload.S").write_text(f'.section .rdata,"dr"\n.globl payload\npayload:\n.incbin "{payload_name}"\n')
subprocess.run([zig, "c++", "-target", "x86_64-windows-gnu", "-std=c++17", "-O2", "-s",
                "-I.", "-I../vendor", "-I../vendor/sciter/include", "../src/host.cpp", "payload.S",
                "-luser32", "-lole32", "-lshell32", "-lwinmm",
                "-Wl,--subsystem,windows", "-o", "Creeps.exe"], cwd=out, check=True)
exe = out / "Creeps.exe"
if packed not in exe.read_bytes():
    raise SystemExit("Embedded payload differs from the assets compiled for this build")
if exe.stat().st_size > 10_000_000:
    raise SystemExit(f"Download exceeds 10 MB: {exe.stat().st_size} bytes")
print(f"{exe.name}  {exe.stat().st_size:,} bytes")
