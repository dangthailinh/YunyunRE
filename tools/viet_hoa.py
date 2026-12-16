"""Rebuild and verify Yunyun Syndrome build 27023341 (Windows, Unity 6000.0.58f2)."""
from pathlib import Path
import gc
import hashlib
import json
import shutil
import struct
import sys
import tempfile
import zlib

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'build/vipack'))
import UnityPy

BASE = ROOT / 'portable_build/YunyunSyndrome_Portable/Yunyun_Syndrome_Data'
BACKUP = ROOT / 'build/original-27023341'
AA = Path('StreamingAssets/aa')
WINDOWS = AA / 'StandaloneWindows64'
ENGLISH = WINDOWS / 'localization-string-tables-english(en)_assets_all.bundle'
ENGLISH_ART = WINDOWS / 'localization-asset-tables-english(en)_assets_all.bundle'
STRINGS = WINDOWS / 'localization-string-tables-spanish(spain)(es-es)_assets_all.bundle'
ART = WINDOWS / 'localization-asset-tables-spanish(spain)(es-es)_assets_all.bundle'
LOCALES = WINDOWS / 'localization-locales_assets_all.bundle'
CATALOG = AA / 'catalog.bin'
MAIN = Path('data.unity3d')
FILES = [ENGLISH, STRINGS, ART, LOCALES, CATALOG, MAIN]
MANIFEST = BACKUP / 'installed.json'
HASH = '854a2a8a62c40c313d0fdf1e23a97d7187fb3509b18d786387650316eb6d0a46'
DISPLAY = 'Tiếng Việt'
# Use the first button in each column. Keep the serialized locale IDs the
# game uses for Addressables, UI events, save settings and ANovel scripts.
SLOT = 'es-ES'
SLOT_FILES = {
    STRINGS: '63870dd1a3913df669c3d2837daec2de7233bd0dce2b9672e43b28ab4955bfb3',
    ART: 'c55744138265310fce934a5ff30549a8fa139189647682a5a16b6b55d4347a64',
}
LANGUAGE_MENUS = (
    # Left column, right column, right column's first Text component
    (13306, 16955, 68719),
    (14351, 13915, 68890),
    (13767, 14199, 67581),
    (13144, 12045, 66459),
    (13145, 12046, 66460),
)
EXTRA_TEXT = {
    'Tutorial/Screenshot1': 'Tutorial/Screenshot1',
    'Siguiendo 1': 'Đang theo dõi 1',
    'Seguidores La mitad de Q': 'Người theo dõi: một nửa Q',
    'Seguidores　 Q - 100': 'Người theo dõi: Q - 100',
    'Seguidores　 Q +100': 'Người theo dõi: Q + 100',
    'Seguidores　 Q - 1000': 'Người theo dõi: Q - 1000',
    'Seguidores Q ÷ 3': 'Người theo dõi: Q ÷ 3',
    'Seguidores 200,000,000': 'Người theo dõi: 200.000.000',
    'Siguiendo': 'Đang theo dõi',
    'Seguidores': 'Người theo dõi',
}


def checksum(path):
    with path.open('rb') as handle:
        return hashlib.file_digest(handle, 'sha256').hexdigest()


def vietnamese_block(document):
    return next(item for item in document['List'] if item['Language'] == SLOT)


def english_keys(path, translations=None):
    tables = {}
    env = UnityPy.load(str(path))
    for obj in env.objects:
        if obj.type.name != 'MonoBehaviour':
            continue
        name = obj.peek_name().removesuffix('_en')
        entries = obj.read_typetree()['m_TableData']
        if translations is None:
            values = [row['m_Localized'] for row in entries]
        else:
            values = translations[name]
        keyed = {row['m_Id']: value for row, value in zip(entries, values, strict=True)}
        assert len(keyed) == len(entries)
        tables[name + '_' + SLOT] = keyed
    return tables


def build_addressables(original, output, translations):
    catalog = (original / CATALOG).read_bytes()
    mirrors = {}
    target_en = output / ENGLISH
    target_en.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(original / ENGLISH, target_en)
    assert checksum(target_en) == checksum(original / ENGLISH)
    tables = english_keys(original / ENGLISH, translations)
    tables.update(english_keys(BASE / ENGLISH_ART))
    for relative in (STRINGS, ART, LOCALES):
        path = original / relative
        env = UnityPy.load(str(path))
        asset, = env.file.files.values()
        old_crc = zlib.crc32(asset.reader.bytes)
        for obj in env.objects:
            if obj.type.name != 'MonoBehaviour':
                continue
            name = obj.peek_name()
            if relative == LOCALES and name != 'Spanish (Spain) (es-ES)':
                continue
            tree = obj.read_typetree()
            before = obj.get_raw_data()
            if relative != LOCALES:
                entries = tree['m_TableData']
                values = tables[name]
                assert len(entries) == len(values) + (15 if name == 'Text_es-ES' else 0)
                for row in entries:
                    key = row['m_Id']
                    if key not in values:
                        assert name == 'Text_es-ES'
                        values[key] = EXTRA_TEXT[row['m_Localized']]
                    row['m_Localized'] = values[key]
            else:
                tree['m_LocaleName'] = DISPLAY
            obj.save_typetree(tree)
            # Embedded copies have local script and shared-data references.
            # Only the serialized payload following those pointers is identical.
            offset = 32 + (len(name.encode()) + 3) // 4 * 4
            offset += 12  # length-prefixed, padded es-ES
            if relative != LOCALES:
                offset += 12  # shared table data pointer
            after = obj.get_raw_data()
            assert before[:offset] == after[:offset]
            mirrors[name] = (offset, before[offset:], after[offset:])
        target = output / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(env.file.save(packer='original'))
        decoded = UnityPy.load(str(target))
        chunk, = decoded.file.files.values()
        crc = zlib.crc32(chunk.reader.bytes)
        old = struct.pack('<II', old_crc, path.stat().st_size)
        assert catalog.count(old) == 1, relative
        catalog = catalog.replace(old, struct.pack('<II', crc, target.stat().st_size))
        for obj in decoded.objects:
            if obj.type.name != 'MonoBehaviour' or obj.peek_name() not in mirrors:
                continue
            name = obj.peek_name()
            tree = obj.read_typetree()
            if relative != LOCALES:
                assert {r['m_Id']: r['m_Localized'] for r in tree['m_TableData']} == tables[name]
            else:
                assert tree['m_LocaleName'] == DISPLAY
    assert len(mirrors) == 13
    (output / CATALOG).write_bytes(catalog)
    return mirrors


def localize_story(script, values):
    doc = json.loads(script)
    block = vietnamese_block(doc)
    assert len(values) == len(doc['Keys']) == len(block['Lines'])
    block['Lines'] = values
    return json.dumps(doc, ensure_ascii=False, indent=4).replace('\n', '\r\n')


def ui_string(value):
    data = value.encode('utf8')
    return struct.pack('<I', len(data)) + data + bytes(-len(data) % 4)


def language_menus(resources, writing):
    objects = resources.objects
    for left, right, label_id in LANGUAGE_MENUS:
        for column, count in ((left, 7), (right, 8)):
            group = objects[column].read()
            rect = objects[group.m_Component[0].component.path_id].read()
            assert len(rect.m_Children) == count
            for index, child in enumerate(rect.m_Children):
                frame_id = objects[child.path_id].read().m_GameObject.path_id
                frame = objects[frame_id].read()
                assert frame.m_Name == 'Frame'
                if writing and index:
                    frame.m_IsActive = False
                    frame.save()
                assert bool(frame.m_IsActive) == (index == 0)
        label = objects[label_id]
        data = label.get_raw_data()
        if writing:
            assert data[144:] == ui_string('Español (España)')
            label.set_raw_data(data[:144] + ui_string(DISPLAY))
        else:
            assert data[144:] == ui_string(DISPLAY)


def inspect_resources(path, translations, mirrors, output=None, proof=None):
    env = UnityPy.load(str(path))
    resources = env.file.files['resources.assets']
    language_menus(resources, output is not None)
    seen = set()
    story = {}
    for obj in resources.objects.values():
        kind = obj.type.name
        if kind not in ('MonoBehaviour', 'TextAsset'):
            continue
        name = obj.peek_name() or ''
        if kind == 'MonoBehaviour' and name in mirrors:
            offset, old, new = mirrors[name]
            data = obj.get_raw_data()
            if output:
                assert data[offset:] == old, name
                obj.set_raw_data(data[:offset] + new)
            else:
                assert data[offset:] == new, name
            seen.add(name)
        elif kind == 'TextAsset' and name.endswith('.lang'):
            asset = obj.read()
            if output:
                asset.m_Script = localize_story(asset.m_Script, translations[name])
                asset.save()
            document = json.loads(asset.m_Script)
            assert vietnamese_block(document)['Lines'] == translations[name]
            story[name] = hashlib.sha256(asset.m_Script.encode()).hexdigest()
    assert seen == set(mirrors) and len(story) == 160
    if output:
        print('Repacking', len(story), 'ANovel scripts +', len(seen), 'resources', flush=True)
        (output / MAIN).write_bytes(env.file.save(packer='original'))
    else:
        assert story == proof
        print('Read back', sum(map(len, translations.values())), 'rows from', path, flush=True)
    return story


def install(source, pending):
    # Keep the last working set in the staging directory until every rename succeeds.
    with tempfile.TemporaryDirectory(dir=BACKUP) as tmp:
        rollback = Path(tmp)
        replaced = []
        try:
            for part in FILES:
                old = rollback / part.name
                shutil.copyfile(BASE / part, old)
                new = rollback / (part.name + '.new')
                shutil.copyfile(source / part, new)
                assert checksum(new) == pending[str(part)]
                new.replace(BASE / part)
                replaced.append(part)
            record = rollback / 'installed.json'
            record.write_text(json.dumps(pending, indent=2), encoding='ascii')
            record.replace(MANIFEST)
        except BaseException:
            for part in reversed(replaced):
                (rollback / part.name).replace(BASE / part)
            raise


def main():
    active = {str(p): checksum(BASE / p) for p in FILES}
    if MANIFEST.exists():
        recorded = json.loads(MANIFEST.read_text())
        # Migrate from the earlier English-only patch with verified original bundles.
        for part, digest in SLOT_FILES.items():
            if str(part) not in recorded:
                recorded[str(part)] = digest
        assert active == recorded, 'Game files changed since last build'
    else:
        assert active[str(MAIN)] == HASH
    for p in FILES:
        target = BACKUP / p
        if not target.exists():
            assert not MANIFEST.exists() or p in SLOT_FILES and active[str(p)] == SLOT_FILES[p]
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(BASE / p, target)
        if not MANIFEST.exists():
            assert checksum(target) == active[str(p)]
        if p in SLOT_FILES:
            assert checksum(target) == SLOT_FILES[p]
    assert checksum(BACKUP / MAIN) == HASH
    if sys.argv[1:] == ['--restore']:
        install(BACKUP, {str(p): checksum(BACKUP / p) for p in FILES})
        return
    vi = json.loads((ROOT / 'vi.json').read_text(encoding='utf8'))
    assert len(vi) == 171 and sum(map(len, vi.values())) == 7037
    with tempfile.TemporaryDirectory(dir=BACKUP) as tmp:
        target = Path(tmp)
        mirrors = build_addressables(BACKUP, target, vi)
        proof = inspect_resources(BACKUP / MAIN, vi, mirrors, output=target)
        gc.collect()
        inspect_resources(target / MAIN, vi, mirrors, proof=proof)
        gc.collect()
        print('Verified bundles and story data', flush=True)
        if sys.argv[1:] == ['--apply']:
            hashes = {str(p): checksum(target / p) for p in FILES}
            assert active == {str(p): checksum(BASE / p) for p in FILES}
            install(target, hashes)
            print('Installed', BASE)


if __name__ == '__main__':
    main()
