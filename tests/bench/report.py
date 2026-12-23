#!/usr/bin/env python3
"""docs/BENCHMARKS.md from out/*.tsv and out/start.txt (run-bench.sh)."""
import pathlib, statistics, math
d = pathlib.Path(__file__).parent; o = d / 'out'
def load(n): return {f[0]: tuple(map(float, f[1:4])) + (f[4],) for f in (l.rstrip('\n').split('\t') for l in open(o / n)) if len(f) == 5}
j, t, a = load('jvm.tsv'), load('jit.tsv'), load('aot.tsv')
def c(v): return f'{v[0]:.1f} ({v[1]:.1f} to {v[2]:.1f})'
def x(v, b):
    if b[0] < 0.05: return 'n/a'
    r = v[0] / b[0]; return f'{r:.1f}x' if r >= 1 else f'{r:.2f}x'
cmp_ = [k for k in j if j[k][0] >= 0.05]; gone = [k for k in j if k not in cmp_]
load = [l.split('load average:')[1].strip() for l in open(o / 'load.txt')]
gm = lambda m: math.exp(statistics.mean(math.log(m[k][0] / j[k][0]) for k in cmp_))
rows = ''.join(f'| {k} | {c(j[k])} | {c(t[k])} | {x(t[k], j[k])} | {c(a[k])} | {x(a[k], j[k])} |\n' for k in j)
bad = [k for k in j if not (j[k][3] == t[k][3] == a[k][3])]
st = [l.rstrip('\n').split('\t') for l in open(o / 'start.txt') if l.count('\t') == 3]
slow = sorted(((t[k][0] / j[k][0], k) for k in cmp_), reverse=True)
fast = [k for k in cmp_ if t[k][0] < j[k][0]]
out = f'''# Benchmarks

**In short:** in the geometric mean over {len(cmp_)} tasks, J2Net on the .NET JIT takes **{gm(t):.1f} times** as long as the JVM,
and as native AOT **{gm(a):.1f} times**. The slowest task on the JIT is "{slow[0][1]}" at {slow[0][0]:.1f} times. {len(fast)} of {len(cmp_)} tasks {'is' if len(fast) == 1 else 'are'} faster than on the JVM.
If raw speed is what you need and a JVM is an option, use the JVM.

- **Setup:** Linux x64, a shared cloud container with 2 virtual CPUs and other work running at the same time, so single
  numbers can be off noticeably. Load average (1, 5, 15 minutes) at the start of the JVM, JIT and AOT runs and at the end:
  {'; '.join(load)}. A load above 2 means the runs had to share the CPUs.
- **Read the ratios with care:** the JIT and AOT runs started at a higher load than the JVM run, which makes J2Net look
  slower than it is. An earlier run of a slightly older build at a load of about 2.5 gave 3.9x (JIT) and 2.2x (AOT) for Gson
  and 9.0x and 13.3x for the pattern switch, far less than in the table below. A run on a quiet machine is still to be done.
- **Versions:** OpenJDK 25.0.5 and .NET 10.0.16, both with default settings. Default mode of J2Net, not
  `--jdk`.
- **Method:** every task runs for at least 1.5 s of warm-up, then 9 timed rounds. The table shows the median and, in
  brackets, the fastest and slowest round, in milliseconds per round. Each runtime ran once, one after the other.
- **Same work:** every task returns a checksum. {'All checksums are equal in the three runs.' if not bad else 'Different checksums: ' + ', '.join(bad)}
{'- **Not compared:** ' + ', '.join(gone) + '. The JVM worked out that the result never changes and removed the loop, so there is nothing to compare; those rows show the times only and are not in the mean.' + chr(10) if gone else ''}- These are small synthetic loops written for this page, plus one real library (Gson). They do not predict your program.

| Task | JVM, ms | J2Net JIT, ms | vs JVM | J2Net AOT, ms | vs JVM |
|---|---|---|---|---|---|
{rows}
"vs JVM" is time divided by the JVM's time: below 1 is faster, above 1 is slower.

## Start-up

A hello-world program, 15 process starts each, wall time in milliseconds:

| | median | fastest | slowest |
|---|---|---|---|
''' + ''.join(f'| {r[0]} | {r[1]} | {r[2]} | {r[3]} |\n' for r in st) + '''
"J2Net JIT" is a .NET program that references a dll translated at build time.

## Run it yourself

`JDK=/path/to/jdk-25 tests/bench/run-bench.sh [rid]`, then `tests/bench/report.py`.
'''
(d.parent.parent / 'docs/BENCHMARKS.md').write_text(out); print(f'jit {gm(t):.2f} aot {gm(a):.2f}', slow[:6], 'faster:', fast)
