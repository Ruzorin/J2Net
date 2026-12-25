# Benchmarks

**In short:** in the geometric mean over 29 tasks, J2Net takes **2.3 times** as long as the JVM (JIT).
Slowest on the JIT: "caught runtime errors" 1635 times, "HashMap put/get" 10 times, "ArrayList<Integer> fill+sum" 8 times. 5 of 29 tasks are faster than on the JVM.
If raw speed is what you need and a JVM is an option, use the JVM.

- **Setup:** AMD Ryzen 5 7535HS with Radeon Graphics, 12 logical, Windows 10.0.26300.0, power plan: Balanced. OpenJDK 25.0.1+8-LTS, .NET 10.0.10. The script waited until nobody used the computer and other programs were quiet. Native AOT was not measured.
- **Settings:** the defaults of both sides. Default mode of J2Net, not `--jdk`.
- **Method:** the runtimes took turns, 5 complete passes. In each pass a task warms up for at least 3 s, then 9 rounds are
  timed. The table shows the median of the passes' medians and, in brackets, the fastest and slowest round of all passes, in milliseconds.
- **Same work:** every task returns a checksum. All checksums are equal in all runs.
- **Not compared:** lambda calls. The JVM worked out that the result never changes and removed the loop, so there is nothing to compare.
- "caught runtime errors" throws and catches 80,000 exceptions per round. The JVM turns such exceptions into jumps inside a hot method; .NET
  needs about 3 microseconds for each. Code that uses exceptions as normal control flow is the worst case for J2Net.
- "HashMap put/get", "ArrayList<Integer> fill+sum" and "linked nodes" create hundreds of thousands of small objects (boxed numbers, entries,
  nodes) that stay alive for a while. After exceptions, that is the pattern where J2Net loses most time against the JVM.
- These are small synthetic loops written for this page, plus one real library (Gson). They do not predict your program.

| Task | JVM, ms | J2Net JIT, ms | vs JVM |
|---|---|---|---|
| int loop (sieve) | 5.6 (5.2 to 9.2) | 6.3 (5.6 to 6.7) | 1.1x |
| double loop (n-body like) | 48.1 (43.3 to 49.3) | 47.8 (45.2 to 49.2) | 1.00x |
| matrix multiply 160 | 0.82 (0.52 to 1.01) | 3.4 (1.5 to 6.8) | 4.1x |
| long hash mixing | 37.2 (35.7 to 38.3) | 36.8 (35.1 to 42.2) | 0.99x |
| ArrayList<Integer> fill+sum | 3.8 (2.8 to 50.8) | 30.8 (25.7 to 44.1) | 8.1x |
| HashMap put/get | 7.5 (5.5 to 45.9) | 75.4 (46.1 to 116.5) | 10.0x |
| HashMap<String> merge | 5.0 (4.7 to 9.2) | 9.5 (9.1 to 11.5) | 1.9x |
| TreeMap put/navigate | 2.7 (2.5 to 5.9) | 3.4 (2.9 to 6.1) | 1.2x |
| sort 200k objects | 48.1 (45.9 to 62.7) | 112.9 (87.0 to 134.2) | 2.3x |
| StringBuilder append | 3.1 (2.8 to 4.3) | 6.2 (5.4 to 7.2) | 2.0x |
| StringBuilder charAt scan | 1.1 (1.0 to 1.5) | 1.3 (0.7 to 2.3) | 1.2x |
| String concat+hash+split | 6.8 (5.7 to 13.7) | 5.1 (4.8 to 9.4) | 0.74x |
| String.format | 9.1 (8.5 to 14.5) | 9.8 (9.0 to 10.5) | 1.1x |
| lambda calls | 0.00 (0.00 to 0.00) | 25.9 (18.1 to 33.6) | n/a |
| stream filter/map/sum | 1.0 (0.8 to 1.2) | 2.3 (2.0 to 3.5) | 2.2x |
| stream groupingBy | 2.8 (2.4 to 4.8) | 4.5 (4.2 to 8.6) | 1.6x |
| throw/catch depth 10 | 2.9 (2.2 to 5.2) | 10.8 (10.4 to 13.9) | 3.8x |
| try region without throw | 8.1 (7.8 to 12.3) | 13.7 (11.8 to 16.5) | 1.7x |
| allocate small records | 3.2 (2.9 to 3.5) | 7.7 (7.4 to 9.1) | 2.4x |
| linked nodes (GC) | 6.9 (6.5 to 8.5) | 55.4 (43.9 to 81.1) | 8.0x |
| pattern switch | 1.9 (1.7 to 3.7) | 5.0 (4.0 to 8.8) | 2.7x |
| Gson parse+write | 3.0 (2.5 to 6.0) | 8.5 (4.5 to 10.3) | 2.9x |
| JSON reader by hand | 1.7 (1.4 to 3.3) | 3.3 (2.1 to 17.6) | 1.9x |
| word count | 3.7 (3.5 to 4.7) | 5.6 (4.7 to 8.9) | 1.5x |
| edit distance | 16.9 (12.8 to 21.0) | 8.5 (8.1 to 12.6) | 0.50x |
| interface calls, 4 classes | 59.5 (55.5 to 70.8) | 11.1 (10.6 to 13.0) | 0.19x |
| enum switch and EnumMap | 0.81 (0.76 to 1.00) | 1.9 (1.7 to 3.5) | 2.3x |
| parse and print numbers | 3.2 (2.9 to 5.4) | 5.4 (5.1 to 8.7) | 1.7x |
| caught runtime errors | 0.13 (0.13 to 0.31) | 219.1 (211.4 to 330.6) | 1635x |
| write and read a text file | 2.6 (2.2 to 3.3) | 3.8 (2.9 to 4.8) | 1.4x |

"vs JVM" is time divided by the JVM's time: below 1 is faster, above 1 is slower.

## Start-up

A hello-world program, 15 process starts each, wall time in milliseconds:

| | median | fastest | slowest |
|---|---|---|---|
| JVM | 90 | 87 | 95 |
| J2Net JIT | 84 | 82 | 92 |

"J2Net JIT" is a .NET program that references a dll translated at build time.

## Run it yourself

Linux: `JDK=/path/to/jdk-25 tests/bench/run-bench.sh [rid]`, then `tests/bench/report.py`. Windows: make a folder with
`tests/bench/pack-windows.sh`, run `run-bench.ps1` in it, then `tests/bench/report.py <result folder>`.
