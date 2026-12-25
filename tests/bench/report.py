#!/usr/bin/env python3
"""docs/BENCHMARKS.md from a result folder: tests/bench/report.py [folder]
Folder: out (run-bench.sh, the default) or the result folder of run-bench.ps1. Prints the mean ratios."""
import pathlib, statistics, math, sys, re
d = pathlib.Path(__file__).parent; o = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else d / 'out'
def load(n):
    """median of the passes' medians, fastest and slowest round of all passes, checksum"""
    r = {}
    for p in sorted(o.glob(n + '.[0-9]*.tsv')):
        for f in (l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig')):
            if len(f) == 5: r.setdefault(f[0], []).append(f)
    return {k: (statistics.median(float(f[1]) for f in v), min(float(f[2]) for f in v), max(float(f[3]) for f in v), v[0][4] if len({f[4] for f in v}) == 1 else 'differs') for k, v in r.items()}
j = load('jvm'); runs = [(n, load(f)) for n, f in (('J2Net JIT', 'jit'), ('J2Net AOT', 'aot'))]; runs = [r for r in runs if r[1]]
passes = len(list(o.glob('jvm.[0-9]*.tsv')))
cpu = (o / 'cpu.txt').exists()   # processor time: 'Bench all cpu', the setup in cpu.txt
if cpu: setup, st = (o / 'cpu.txt').read_text().strip(), []
elif (o / 'conditions.txt').exists():   # Windows
    c = [l.strip() for l in open(o / 'conditions.txt', encoding='utf-8-sig')]
    def val(k): return next((l[len(k):].strip(' :,') for l in c if l.startswith(k)), '?')
    java = re.sub(r'^.*?\(build ([^,)]*).*$', r'OpenJDK \1', val('JVM'))
    setup = f"{val('processor')}, Windows {val('Windows')}. {java}, .NET {val('.NET').split()[-1]}. The script waited until nobody used the computer and other programs were quiet." + ('' if (o / 'aot.1.tsv').exists() else ' Native AOT was not measured.')
    st = [m.groups() for m in (re.match(r'start-up (.+?)  (\d+)  (\d+)  (\d+)$', l.rstrip()) for l in open(o / 'table.txt', encoding='utf-8-sig')) if m]
else:
    ld = [float(l.split('load average:')[1].split(',')[0]) for l in open(o / 'load.txt')]
    setup = f"Linux x64, 2 virtual CPUs of a shared machine. Load average before each run and at the end: {', '.join(f'{x:.1f}' for x in ld)}." + (' Above 2 the runs had to share the CPUs with other work, so read the ratios as rough.' if max(ld) > 2.5 else '')
    st = [l.rstrip('\n').split('\t') for l in open(o / 'start.txt') if l.count('\t') == 3]
MIN = 0.05   # ms; below that the JVM removed the loop
def cell(v): return f'{v[0]:.1f} ({v[1]:.1f} to {v[2]:.1f})' if v[0] >= 1 else f'{v[0]:.2f} ({v[1]:.2f} to {v[2]:.2f})'
def x(v, b):
    if b[0] < MIN: return 'n/a'
    r = v[0] / b[0]; return f'{r:.0f}x' if r >= 20 else f'{r:.1f}x' if r >= 1 else f'{r:.2f}x'
method = '''In each pass a task warms up for at least 3 s, then 9 rounds are
  timed. The table shows the median of the passes' medians and, in brackets, the fastest and slowest round of all passes, in milliseconds.''' if not cpu else '''The numbers are **processor time of the whole process**
  (all threads, compiler and garbage collector included), not waiting time. The JVM collects garbage on several threads at once, so
  tasks that allocate a lot look better for J2Net here than on a clock. Each task gets 2 s of it as warm-up; then the mean over at least 0.8 s is taken. The
  table shows the median of the passes and, in brackets, the lowest and highest pass, in milliseconds.'''
cmp_ = [k for k in j if j[k][0] >= MIN]; gone = [k for k in j if k not in cmp_]
gm = lambda m: math.exp(statistics.mean(math.log(m[k][0] / j[k][0]) for k in cmp_))
bad = [k for k in j if any(j[k][3] != m[k][3] for _, m in runs)]
jit = runs[0][1]; slow = sorted(((jit[k][0] / j[k][0], k) for k in cmp_), reverse=True); fast = [k for k in cmp_ if jit[k][0] < j[k][0]]
rows = ''.join(f'| {k} | {cell(j[k])} |' + ''.join(f' {cell(m[k])} | {x(m[k], j[k])} |' for _, m in runs) + '\n' for k in j)
out = f'''# Benchmarks

**In short:** in the geometric mean over {len(cmp_)} tasks, J2Net takes {' and '.join(f"**{gm(m):.1f} times** as long as the JVM ({n[6:]})" for n, m in runs)}.
Slowest on the JIT: {', '.join(f'"{k}" {r:.0f} times' for r, k in slow[:3])}. {len(fast)} of {len(cmp_)} tasks {'is' if len(fast) == 1 else 'are'} faster than on the JVM.
If raw speed is what you need and a JVM is an option, use the JVM.

- **Setup:** {setup}
- **Settings:** the defaults of both sides. Default mode of J2Net, not `--jdk`.
- **Method:** the runtimes took turns, {passes} complete pass{'es' if passes != 1 else ''}. {method}
- **Same work:** every task returns a checksum. {'All checksums are equal in all runs.' if not bad else 'Different checksums: ' + ', '.join(bad)}
{'- **Not compared:** ' + ', '.join(gone) + '. The JVM worked out that the result never changes and removed the loop, so there is nothing to compare.' + chr(10) if gone else ''}- "caught runtime errors" throws and catches 80,000 exceptions per round. The JVM turns such exceptions into jumps inside a hot method; .NET
  needs about {max(1, round(jit.get('caught runtime errors', (0,))[0] / 80))} microseconds for each. Code that uses exceptions as normal control flow is the worst case for J2Net.
- "HashMap put/get", "ArrayList<Integer> fill+sum" and "linked nodes" create hundreds of thousands of small objects (boxed numbers, entries,
  nodes) that stay alive for a while. After exceptions, that is the pattern where J2Net loses most time against the JVM.
- These are small synthetic loops written for this page, plus one real library (Gson). They do not predict your program.

| Task | JVM, ms |{''.join(f' {n}, ms | vs JVM |' for n, _ in runs)}
|---|---|{'---|---|' * len(runs)}
{rows}
"vs JVM" is time divided by the JVM's time: below 1 is faster, above 1 is slower.

''' + ('''## Start-up

A hello-world program, 15 process starts each, wall time in milliseconds:

| | median | fastest | slowest |
|---|---|---|---|
''' + ''.join(f'| {r[0]} | {r[1]} | {r[2]} | {r[3]} |\n' for r in st) + '''
"J2Net JIT" is a .NET program that references a dll translated at build time.

''' if st else '') + '''## Run it yourself

Linux: `JDK=/path/to/jdk-25 tests/bench/run-bench.sh [rid]`, then `tests/bench/report.py`. Windows: make a folder with
`tests/bench/pack-windows.sh`, run `run-bench.ps1` in it, then `tests/bench/report.py <result folder>`.
'''
(d.parent.parent / 'docs/BENCHMARKS.md').write_text(out); print(' '.join(f'{n} {gm(m):.2f}' for n, m in runs), slow[:6], 'faster:', fast)
