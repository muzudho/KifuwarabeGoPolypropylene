"""Local 19x19 GTP round robin. A game timeout is unscored, never a loss."""
from __future__ import annotations
import argparse
import hashlib
import itertools
import json
import math
import os
from pathlib import Path
import queue
import subprocess
import threading
import time


class Engine:
    def __init__(self, assembly: Path):
        self.lines = queue.Queue()
        self.process = subprocess.Popen(
            ['dotnet', str(assembly)], cwd=assembly.parent,
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
            text=True, encoding='utf-8', bufsize=1,
            env=dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_ROLL_FORWARD='Major'))
        self.reader = threading.Thread(target=self._read, daemon=True)
        self.reader.start()

    def _read(self):
        try:
            for line in self.process.stdout:
                self.lines.put(line.rstrip('\r\n'))
        finally:
            self.lines.put(None)

    def command(self, command: str, deadline: float):
        if time.monotonic() >= deadline:
            raise TimeoutError('game deadline')
        self.process.stdin.write(command + '\n')
        self.process.stdin.flush()
        response = []
        while True:
            remaining = deadline - time.monotonic()
            if remaining <= 0:
                raise TimeoutError('game deadline')
            try:
                line = self.lines.get(timeout=remaining)
            except queue.Empty:
                raise TimeoutError('game deadline') from None
            if line is None:
                raise RuntimeError('engine closed its GTP output')
            if line == '':
                if response:
                    break
                continue
            response.append(line)
        if not response[0].startswith('='):
            raise RuntimeError('GTP rejected ' + command + ': ' + '\n'.join(response))
        return '\n'.join(response)[1:].strip()

    def close(self):
        if self.process.poll() is None:
            self.process.kill()
        self.process.wait(timeout=3)
        self.reader.join(timeout=1)
        self.process.stdin.close()
        self.process.stdout.close()


def play(black_path, white_path, seconds, komi):
    players = []
    moves = []
    start = time.monotonic()
    deadline = start + seconds
    result = dict(outcome='timeout', score=None, moves=moves, phase='setup')
    try:
        for assembly in (black_path, white_path):
            player = Engine(assembly)
            players.append(player)
            player.command('boardsize 19', deadline)
            player.command('komi ' + str(komi), deadline)
        result['phase'] = 'play'
        passes = 0
        for ply in range(400):
            own = ply % 2
            color = 'b' if own == 0 else 'w'
            before = time.monotonic()
            move = players[own].command('genmove ' + color, deadline)
            if move.lower() == 'resign':
                result.update(outcome='resign', score='W+R' if own == 0 else 'B+R')
                break
            result['pendingMove'] = dict(ply=ply + 1, color=color, move=move,
                                         note='Generated; peer acknowledgement not yet confirmed')
            # Acknowledgement by the other engine independently checks legality and keeps histories aligned.
            players[1 - own].command('play ' + color + ' ' + move, deadline)
            moves.append(dict(ply=ply + 1, color=color, move=move,
                              elapsedSeconds=time.monotonic() - before))
            result.pop('pendingMove', None)
            passes = passes + 1 if move.lower() == 'pass' else 0
            if passes == 2 or ply == 399:
                scores = [p.command('final_score', deadline) for p in players]
                result.update(outcome='two-passes' if passes == 2 else 'move-limit',
                              score=scores[0] if scores[0] == scores[1] else None,
                              engineScores=scores, provisionalScore=True)
                break
    except TimeoutError:
        result.update(outcome='timeout', score=None)
    except Exception as error:
        result.update(outcome='error', score=None, error=str(error))
    finally:
        result['elapsedSeconds'] = time.monotonic() - start
        for player in players:
            player.close()
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=Path(r'D:\Projects\KifuwarabeGoPolypropyleneBots\remote-match-switch'))
    parser.add_argument('--slots', default='4,5,6,7,8,9')
    parser.add_argument('--game-seconds', type=float, default=1.0)
    parser.add_argument('--komi', type=float, default=0.0)
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    slots = [int(s) for s in args.slots.split(',')]
    if len(slots) < 2 or len(set(slots)) != len(slots) or any(s < 1 or s > 9 for s in slots):
        parser.error('provide at least two distinct slots between 1 and 9')
    if not math.isfinite(args.game_seconds) or args.game_seconds <= 0 or not math.isfinite(args.komi):
        parser.error('game-seconds must be finite and positive; komi must be finite')
    if args.output.exists():
        parser.error('use a new output directory to preserve previous evidence')
    config = json.loads((args.root / 'engine-switch.json').read_text(encoding='utf-8-sig'))
    assemblies = {}
    for slot in slots:
        assembly = (args.root / config['engines'][slot - 1]['path']).resolve().with_suffix('.dll')
        if not assembly.is_file():
            parser.error(f'missing engine for slot {slot}: {assembly}')
        assemblies[slot] = assembly
    args.output.mkdir(parents=True)
    hashes = {str(slot): hashlib.sha256(path.read_bytes()).hexdigest() for slot, path in assemblies.items()}
    results = []
    started = time.monotonic()
    with (args.output / 'games.jsonl').open('w', encoding='utf-8') as log:
        for a, b in itertools.combinations(slots, 2):
            for black, white in ((a, b), (b, a)):
                result = play(assemblies[black], assemblies[white], args.game_seconds, args.komi)
                result.update(gameIndex=len(results), blackSlot=black, whiteSlot=white, size=19, komi=args.komi)
                log.write(json.dumps(result) + '\n')
                log.flush()
                results.append(result)
    summary = dict(slots=slots, pairs=len(slots) * (len(slots) - 1) // 2,
                   games=len(results), gameSeconds=args.game_seconds, size=19, komi=args.komi,
                   engineHashes=hashes, uniqueEngineHashes=len(set(hashes.values())),
                   elapsedSeconds=time.monotonic() - started,
                   outcomes={key: sum(r['outcome'] == key for r in results)
                             for key in sorted(set(r['outcome'] for r in results))},
                   note='Timeouts are unscored. Scores are engine-reported and provisional. No automatic promotion. Identical hashes are controls, not different candidates.')
    (args.output / 'summary.json').write_text(json.dumps(summary, indent=2), encoding='utf-8')
    print(json.dumps(summary, indent=2))
    return 1 if any(r['outcome'] == 'error' for r in results) else 0


if __name__ == '__main__':
    raise SystemExit(main())
