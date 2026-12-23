#!/usr/bin/env python3
"""docs/COMPATIBILITY.md from out/results.tsv (run-compat.sh)."""
import pathlib, re
d = pathlib.Path(__file__).parent
rows = [l.rstrip('\n').split('\t') for l in open(d / 'out/results.tsv')]
rows = [r + [''] * (6 - len(r)) for r in rows]
ran = [r for r in rows if r[2] != 'skipped']
def jar(n): return re.search(r'// jars: (\S+)', (d / f'smoke/{n}Smoke.java').read_text()).group(1)
def cell(v, why): return 'identical' if v == 'identical' else 'fails'
sh = sum(r[2] == 'identical' for r in ran); jd = sum(r[3] == 'identical' for r in ran)
def esc(s): return s.replace('|', '\\|').replace('<', '&lt;').strip() or ' '
out = f'''# Library compatibility

One small program per library, run on the JVM (OpenJDK 25) and through J2Net. "Identical" means the program's output is
byte-identical to the JVM's.

| Mode | Identical |
|---|---|
| Default mode (J2Net's own JDK subset, C#) | {sh} of {len(ran)} |
| Full JDK mode (`--jdk`, experimental, see [FULL_JDK.md](FULL_JDK.md)) | {jd} of {len(ran)} |

**What this shows and what it does not**

- The libraries are real, unmodified jars. The programs were written by the J2Net project, and failures they showed were
  fixed where possible. Each one calls a few functions of its library, so "identical" is not a promise for the rest of it.
- The jars are the ones that were on the test machine (a Maven cache), not a ranking of the most popular libraries.
  Missing from it, and therefore untested: Jackson, SnakeYAML, picocli and many others.
- A failure in default mode is nearly always a JDK class that the C# subset does not have. The jar itself still
  translates; the call throws when it runs.
- All {len(ran)} programs ran in one pass on 23 December 2026. Linux x64, JIT. Neither mode was run on Windows or macOS.

Run it yourself: `JDK=/path/to/jdk-25 tests/compat/run-compat.sh`, then `tests/compat/report.py`. The programs are in
[tests/compat/smoke](../tests/compat/smoke).

| Library | Default mode | Full JDK mode | First problem |
|---|---|---|---|
'''
for r in sorted(ran, key=lambda r: jar(r[0]).lower()):
    why = ('default: ' + r[4] if r[2] != 'identical' else '') + ('; ' if r[2] != 'identical' and r[3] != 'identical' else '') + ('JDK mode: ' + r[5] if r[3] != 'identical' else '')
    why = re.sub(r'java\.lang\.(NoClassDefFoundError|NoSuchMethodError|NoSuchFieldError)', r'\1', why)[:120]
    out += f'| {jar(r[0])} | {cell(r[2], r[4])} | {cell(r[3], r[5])} | {esc(why)} |\n'
for r in rows:
    if r[2] == 'skipped': out += f'\nNot run: {r[0]} ({r[4]})\n'
scan = d / 'out/scan.tsv'
if scan.exists():
    q = [l.rstrip('\n').split('\t') for l in open(scan)]; withc = [x for x in q if x[1] != 'no classes']; ok = [x for x in withc if x[1] == 'ok']
    bad = [x for x in ok if int(x[3]) > 0]
    out += f'''
## Does it translate at all?

`tests/compat/scan-all.sh` translates every jar of the same Maven cache on its own, in default mode and without its
dependencies, and lets the JIT compile every method. This says nothing about correct behaviour.

- {len(withc)} jars contain classes. **{len(ok)} translated**, {sum(int(x[2]) for x in ok):,} classes in total.
- Not finished: {', '.join(f"{x[0]} ({x[1].split(':')[0]})" for x in withc if x[1] != 'ok')}. The limit was 120 seconds per jar.
- Five jars were scanned again after fixes that the first scan led to; the numbers are from the later scan.
- The JIT rejected {sum(int(x[3]) for x in ok)} methods, in {len(bad)} jar{'' if len(bad) == 1 else 's'} ({', '.join(x[0] for x in bad)}). Such a method throws when it is called.
- Only {sum(int(x[4]) == 0 for x in ok)} jars have no unsupported place at all: most name some JDK class that default mode lacks.
'''
(d.parent.parent / 'docs/COMPATIBILITY.md').write_text(out)
print(f'{len(ran)} libraries, default {sh}, jdk {jd}')
