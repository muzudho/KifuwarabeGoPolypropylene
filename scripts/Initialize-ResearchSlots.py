"""Snapshot the primary into slot 4 and reserve slots 5-9 without changing primary."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import shutil

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--root', type=Path, default=Path(r'D:\Projects\KifuwarabeGoPolypropylene'))
args = parser.parse_args()
root = args.root.resolve()
config_path = root / 'engine-switch.json'
original = config_path.read_bytes()
config = json.loads(original.decode('utf-8-sig'))
if len(config['engines']) != 3:
    parser.error('initialization requires the original three-slot configuration; existing research slots are preserved')
source = (root / config['engines'][config['primary'] - 1]['path']).resolve()
names = [source.stem + suffix for suffix in ('.exe', '.dll', '.deps.json', '.runtimeconfig.json')]
for name in names:
    if not (source.parent / name).is_file():
        parser.error('missing source runtime file: ' + name)
for slot in range(4, 10):
    destination = root / f'{slot}系'
    if destination.exists():
        parser.error(f'{destination} already exists; no files were changed')
stamp = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ')
backup = root / f'engine-switch.before-nine-slots-{stamp}.json'
if backup.exists():
    parser.error('backup already exists')
backup.write_bytes(original)
manifest = {'sourcePrimary': config['primary'], 'createdUtc': stamp, 'files': {}}
for slot in range(4, 10):
    directory = root / f'{slot}系'
    directory.mkdir()
    if slot == 4:
        for name in names:
            shutil.copy2(source.parent / name, directory / name)
            digest = hashlib.sha256((directory / name).read_bytes()).hexdigest()
            assert digest == hashlib.sha256((source.parent / name).read_bytes()).hexdigest()
            manifest['files'][name] = digest
        (directory / 'baseline-manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    else:
        (directory / 'README.txt').write_text('Reserved research slot. Copy a verified engine here before selecting this slot.\n', encoding='utf-8')
    config['engines'].append({'path': f'{slot}系/{source.name}'})
# A matching nine-slot wrapper must be installed before using this configuration.
if config_path.read_bytes() != original:
    raise RuntimeError('Configuration changed concurrently; backup and snapshots were retained, configuration not replaced')
temporary = root / f'engine-switch.{stamp}.tmp'
temporary.write_text(json.dumps(config, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
temporary.replace(config_path)
print(json.dumps({'primary': config['primary'], 'baselineSlot': 4, 'reservedSlots': list(range(5, 10)), 'backup': str(backup)}))
