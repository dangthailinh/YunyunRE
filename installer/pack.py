"""Build the x64 installer from a tested source installation, on Windows only."""
import argparse
import ctypes as ct
import gzip
import hashlib
import io
import json
from pathlib import Path
import struct

import lz4.block

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "build/release"
DATA = Path("Yunyun_Syndrome_Data")
APP = DATA / "Managed/App.dll"
MAIN = DATA / "data.unity3d"
BLOCK = 131072
GROUP = 64
APP_HASH = "ad5144d88b8d1ab82f661597ea4d65c65dbdebe9c2f3105d6951a919645f778d"
MAIN_HASH = "854a2a8a62c40c313d0fdf1e23a97d7187fb3509b18d786387650316eb6d0a46"


class Input(ct.Structure):
    _fields_ = [("buffer", ct.c_char_p), ("size", ct.c_size_t), ("editable", ct.c_int)]


class Output(ct.Structure):
    _fields_ = [("buffer", ct.c_void_p), ("size", ct.c_size_t)]


msdelta = ct.WinDLL("msdelta.dll", use_last_error=True, winmode=0x800)
msdelta.CreateDeltaB.argtypes = [ct.c_int64] * 3 + [Input] * 5 + [
    ct.c_void_p, ct.c_uint32, ct.POINTER(Output)]
msdelta.DeltaFree.argtypes = [ct.c_void_p]


def delta(source, target):
    result = Output()
    stamp = ct.c_int64(0)
    ok = msdelta.CreateDeltaB(1, 0, 0, Input(source, len(source)), Input(target, len(target)),
                               Input(), Input(), Input(), ct.byref(stamp), 0, ct.byref(result))
    if not ok:
        raise ct.WinError(ct.get_last_error())
    try:
        return ct.string_at(result.buffer, result.size)
    finally:
        msdelta.DeltaFree(result.buffer)


def put(stream, value):
    stream.write(struct.pack("<I", len(value)))
    stream.write(value)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").digest()


class Bundle:
    """Layout of the two UnityFS bundles produced by build 27023341 and UnityPy."""

    def __init__(self, path):
        self.path = path
        with path.open("rb") as stream:
            self.header = bytearray(stream.read(64))
            packed, size, flags = struct.unpack_from(">III", self.header, 38)
            if flags != 0x243 or not self.header.startswith(b"UnityFS\0"):
                raise ValueError("Unexpected UnityFS format")
            self.table = bytearray(lz4.block.decompress(stream.read(packed), size))
        count = struct.unpack_from(">I", self.table, 16)[0]
        self.offsets = [(64 + packed + 15) & ~15]
        self.sizes = []
        for i in range(count):
            raw, stored, mode = struct.unpack_from(">IIH", self.table, 20 + 10 * i)
            if mode not in (0, 2) or (i < count - 1 and raw != BLOCK):
                raise ValueError("Unsupported UnityFS block")
            self.offsets.append(self.offsets[-1] + stored)
            self.sizes.append(stored if mode == 2 else -stored)
        if self.offsets[-1] != path.stat().st_size:
            raise ValueError("Truncated UnityFS file")
        pos = 20 + 10 * count
        entries = struct.unpack_from(">I", self.table, pos)[0]
        pos += 4
        for _ in range(entries):
            end = self.table.index(0, pos + 20)
            if self.table[pos + 20:end] == b"resources.assets":
                self.start, self.length = struct.unpack_from(">QQ", self.table, pos)
                self.size_field = pos + 8
                self.first = self.start // BLOCK
                self.last = (self.start + self.length + BLOCK - 1) // BLOCK
                return
            pos = end + 1
        raise ValueError("Missing resources.assets")

    def read(self, first, last):
        buf = bytearray()
        with self.path.open("rb") as stream:
            stream.seek(self.offsets[first])
            for size in self.sizes[first:last]:
                block = stream.read(abs(size))
                buf.extend(lz4.block.decompress(block, BLOCK) if size > 0 else block)
        return buf


def bundle_patch(original, translated):
    # Only replace resources.assets. Keep the compressed game files on either side
    # byte-for-byte, including any data sharing the first or last affected block.
    base = Bundle(original)
    mod = Bundle(translated)
    first, last = base.first, base.last
    head = base.start - first * BLOCK
    if mod.length > base.length:
        raise ValueError("Translation exceeds the original reserved area")
    struct.pack_into(">Q", base.table, base.size_field, mod.length)
    for index in range(first, last):
        struct.pack_into(">IIH", base.table, 20 + index * 10, BLOCK, BLOCK, 0)
    base.table[:16] = bytes(16)
    packed = lz4.block.compress(bytes(base.table), store_size=False)
    prefix = base.offsets[first] - base.offsets[0]
    total = ((64 + len(packed) + 15) & ~15) + prefix + (last - first) * BLOCK
    total += original.stat().st_size - base.offsets[last]
    struct.pack_into(">QI", base.header, 30, total, len(packed))
    header = bytes(base.header) + packed + bytes(-len(packed) % 16)
    output = io.BytesIO()
    result = hashlib.sha256(header)
    with original.open("rb") as stream:
        output.write(struct.pack("<II", base.offsets[0], prefix))
        put(output, delta(stream.read(base.offsets[0]), header))
        result.update(stream.read(prefix))
    output.write(struct.pack("<I", (last - first + GROUP - 1) // GROUP))
    for i in range(first, last, GROUP):
        stop = min(last, i + GROUP)
        # Neighbouring blocks cover the offsets moved by variable-length dialogue.
        left, right = max(first, i - 3), min(last, stop + 3)
        source = base.read(left, right)
        target = source[(i - left) * BLOCK:(stop - left) * BLOCK]
        a = max(0, i * BLOCK - base.start)
        b = min(mod.length, stop * BLOCK - base.start)
        if a < b:
            p, q = mod.start + a, mod.start + b
            raw = mod.read(p // BLOCK, (q + BLOCK - 1) // BLOCK)
            at = base.start + a - i * BLOCK
            target[at:at + b - a] = raw[p % BLOCK:p % BLOCK + b - a]
        if stop == last:
            tail = head + mod.length - (i - first) * BLOCK
            target[tail:tail + base.length - mod.length] = bytes(base.length - mod.length)
        result.update(target)
        sizes = base.sizes[left:right]
        output.write(struct.pack("<II", base.offsets[left], len(sizes)))
        output.write(struct.pack("<" + "i" * len(sizes), *sizes))
        put(output, delta(bytes(source), bytes(target)))
        if (i - first) % (GROUP * 10) == 0:
            print(f"Resources {i-first}/{last-first}, patch {output.tell():,} bytes", flush=True)
    output.write(struct.pack("<I", base.offsets[last]))
    with original.open("rb") as stream:
        stream.seek(base.offsets[last])
        while chunk := stream.read(1 << 20):
            result.update(chunk)
    return result.digest(), output.getvalue()


def payload(root, game):
    patched = root / "portable_build/YunyunSyndrome_Portable"
    installed = json.loads((root / "build/original-27023341/installed.json").read_text())
    if digest(game / APP).hex() != APP_HASH or digest(game / MAIN).hex() != MAIN_HASH:
        raise ValueError("Expected clean Steam build 27023341")
    if digest(patched / APP).hex() != (root / "build/denpa/installed.sha256").read_text().strip().lower():
        raise ValueError("Install DENPA first")
    changed = {APP}
    for name, sha in installed.items():
        path = DATA / name
        if digest(patched / path).hex() != sha:
            raise ValueError(f"Unexpected translation file: {path}")
        if digest(game / path).hex() != sha:
            changed.add(path)
    if MAIN not in changed or len(changed) != 6:
        raise ValueError("Install the complete Vietnamese mod first")
    paths = sorted(p.relative_to(game) for p in game.rglob("*") if p.is_file())
    if len(paths) != 344:
        raise ValueError("Use a clean game folder (344 files)")
    path = OUTPUT / "patch.gz"
    with gzip.open(path, "wb") as output:
        output.write(struct.pack("<I", len(paths)))
        for relative in paths:
            put(output, str(relative).encode("utf-8"))
            source = game / relative
            target = patched / relative
            output.write(digest(source))
            if relative not in changed:
                output.write(b"\0")
                continue
            if relative == MAIN:
                sha, patch = bundle_patch(source, target)
                output.write(b"\2")
            else:
                sha = digest(target)
                patch = delta(source.read_bytes(), target.read_bytes())
                output.write(b"\1")
            print(relative.name, len(patch), flush=True)
            output.write(sha)
            put(output, patch)
        plugin = patched / DATA / "Managed/Denpa.dll"
        if digest(plugin) != digest(root / "build/denpa/Denpa.dll"):
            raise ValueError("DENPA build mismatch")
        output.write(digest(plugin))
        put(output, plugin.read_bytes())
    if path.stat().st_size > 10 * 1024 * 1024:
        raise ValueError("Unexpectedly large patch")
    print("Payload", path.stat().st_size)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("game", type=Path)
    parser.add_argument("--root", type=Path, default=ROOT)
    args = parser.parse_args()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    payload(args.root, args.game)
