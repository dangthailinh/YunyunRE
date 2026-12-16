"""Compile the self-contained patch installer after generating patch.gz with pack.py."""
import os
from pathlib import Path
import subprocess

from PIL import Image, ImageDraw

from pack import OUTPUT, ROOT, digest


def make_icon(path):
    icon = Image.new("RGBA", (256, 256))
    draw = ImageDraw.Draw(icon)
    draw.rounded_rectangle((0, 0, 255, 255), radius=52, fill="#221b35")
    draw.polygon([(36, 60), (77, 60), (127, 130), (178, 60), (220, 60),
                  (146, 159), (146, 210), (108, 210), (108, 159)], fill="#ffa6d5")
    draw.polygon([(127, 34), (137, 56), (159, 65), (137, 74),
                  (127, 96), (117, 74), (95, 65), (117, 56)], fill="#85f7dc")
    icon.save(path, sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])


def build():
    framework = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319"
    dotnet = Path(os.environ["ProgramFiles"]) / "dotnet"
    sdk = subprocess.check_output(["dotnet", "--version"], cwd=ROOT, text=True).strip()
    compiler = dotnet / "sdk" / sdk / "Roslyn/bincore/csc.dll"
    payload = OUTPUT / "patch.gz"
    if not 0 < payload.stat().st_size <= 10 * 1024 * 1024:
        raise ValueError("Run installer/pack.py first")
    icon = OUTPUT / "YunyunRE.ico"
    make_icon(icon)
    setup = OUTPUT / "YunyunRE-Setup.exe"
    refs = ["mscorlib", "System", "System.Core", "System.Windows.Forms", "System.Drawing",
            "System.IO.Compression", "Microsoft.CSharp"]
    source = ROOT / "installer"
    subprocess.run([
        "dotnet", compiler, "/nologo", "/target:winexe", "/platform:x64", "/unsafe",
        "/optimize+", "/codepage:65001", "/deterministic+", "/noconfig", "/nostdlib",
        f"/win32manifest:{source / 'Setup.manifest'}", f"/win32icon:{icon}",
        f"/resource:{payload},patch.gz", f"/out:{setup}",
        *[f"/reference:{framework / name}.dll" for name in refs],
        *sorted(source.glob("*.cs"))
    ], cwd=ROOT, check=True)
    sha = digest(setup).hex()
    (OUTPUT / "SHA256SUMS.txt").write_text(f"{sha}  {setup.name}\n", encoding="ascii")
    print(setup, setup.stat().st_size, sha)


if __name__ == "__main__":
    build()
