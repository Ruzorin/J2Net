# Benchmarks

**In short:** in the geometric mean over 21 tasks, J2Net on the .NET JIT takes **4.0 times** as long as the JVM,
and as native AOT **3.9 times**. The slowest task on the JIT is "pattern switch" at 24.1 times. 1 of 21 tasks is faster than on the JVM.
If raw speed is what you need and a JVM is an option, use the JVM.

- **Setup:** Linux x64, a shared cloud container with 2 virtual CPUs and other work running at the same time, so single
  numbers can be off noticeably. Load average (1, 5, 15 minutes) at the start of the JVM, JIT and AOT runs and at the end:
  7.09, 5.41, 5.44; 12.29, 6.92, 5.95; 10.94, 7.37, 6.15; 5.78, 6.51, 5.91. A load above 2 means the runs had to share the CPUs.
- **Read the ratios with care:** the JIT and AOT runs started at a higher load than the JVM run, which makes J2Net look
  slower than it is. An earlier run of a slightly older build at a load of about 2.5 gave 3.9x (JIT) and 2.2x (AOT) for Gson
  and 9.0x and 13.3x for the pattern switch, far less than in the table below. A run on a quiet machine is still to be done.
- **Versions:** OpenJDK 25.0.5 and .NET 10.0.16, both with default settings. Default mode of J2Net, not
  `--jdk`.
- **Method:** every task runs for at least 1.5 s of warm-up, then 9 timed rounds. The table shows the median and, in
  brackets, the fastest and slowest round, in milliseconds per round. Each runtime ran once, one after the other.
- **Same work:** every task returns a checksum. All checksums are equal in the three runs.
- **Not compared:** lambda calls. The JVM worked out that the result never changes and removed the loop, so there is nothing to compare; those rows show the times only and are not in the mean.
- These are small synthetic loops written for this page, plus one real library (Gson). They do not predict your program.

| Task | JVM, ms | J2Net JIT, ms | vs JVM | J2Net AOT, ms | vs JVM |
|---|---|---|---|---|---|
| int loop (sieve) | 9.5 (8.9 to 13.7) | 9.0 (7.7 to 12.8) | 0.95x | 7.5 (7.0 to 12.8) | 0.79x |
| double loop (n-body like) | 48.1 (46.4 to 86.9) | 50.2 (47.4 to 55.9) | 1.0x | 49.4 (48.5 to 51.2) | 1.0x |
| matrix multiply 160 | 0.8 (0.8 to 1.0) | 14.2 (13.4 to 18.0) | 16.9x | 5.3 (4.6 to 18.8) | 6.3x |
| long hash mixing | 38.2 (37.8 to 43.8) | 38.9 (38.0 to 41.7) | 1.0x | 42.2 (38.5 to 44.9) | 1.1x |
| ArrayList<Integer> fill+sum | 21.6 (15.9 to 187.9) | 23.5 (18.6 to 32.1) | 1.1x | 24.9 (18.5 to 51.4) | 1.2x |
| HashMap put/get | 25.9 (17.1 to 167.0) | 143.1 (136.2 to 178.7) | 5.5x | 134.3 (122.0 to 168.9) | 5.2x |
| HashMap<String> merge | 8.2 (4.1 to 23.3) | 26.7 (23.8 to 41.0) | 3.3x | 24.2 (23.1 to 25.8) | 2.9x |
| TreeMap put/navigate | 3.2 (2.9 to 8.2) | 38.5 (34.3 to 41.5) | 12.1x | 31.4 (30.7 to 37.6) | 9.9x |
| sort 200k objects | 62.3 (44.3 to 195.6) | 179.8 (116.5 to 204.8) | 2.9x | 189.0 (151.9 to 199.9) | 3.0x |
| StringBuilder append | 6.9 (2.9 to 13.6) | 10.2 (4.9 to 17.7) | 1.5x | 7.9 (6.5 to 9.3) | 1.1x |
| StringBuilder charAt scan | 1.4 (1.3 to 6.8) | 1.7 (1.3 to 6.6) | 1.2x | 1.7 (1.5 to 2.1) | 1.2x |
| String concat+hash+split | 5.1 (5.0 to 8.7) | 45.0 (38.6 to 55.9) | 8.9x | 34.9 (32.0 to 50.4) | 6.9x |
| String.format | 11.1 (6.3 to 18.7) | 55.8 (49.8 to 70.3) | 5.0x | 50.7 (48.7 to 53.9) | 4.6x |
| lambda calls | 0.0 (0.0 to 0.0) | 64.8 (35.0 to 70.1) | n/a | 51.1 (50.7 to 53.4) | n/a |
| stream filter/map/sum | 0.9 (0.9 to 1.1) | 1.8 (1.8 to 2.0) | 1.9x | 10.3 (10.2 to 10.8) | 11.1x |
| stream groupingBy | 2.6 (2.4 to 6.5) | 5.5 (5.2 to 8.9) | 2.1x | 8.8 (8.5 to 10.3) | 3.4x |
| throw/catch depth 10 | 2.1 (1.8 to 7.6) | 14.6 (12.5 to 21.6) | 6.9x | 18.2 (17.9 to 19.8) | 8.6x |
| try region without throw | 6.8 (6.3 to 10.5) | 54.1 (48.9 to 59.3) | 7.9x | 53.4 (52.5 to 55.2) | 7.8x |
| allocate small records | 3.3 (3.1 to 3.6) | 57.9 (48.5 to 82.7) | 17.8x | 46.0 (45.5 to 48.1) | 14.1x |
| linked nodes (GC) | 20.3 (16.7 to 39.4) | 38.8 (36.2 to 55.8) | 1.9x | 34.5 (34.1 to 93.1) | 1.7x |
| pattern switch | 1.3 (1.3 to 2.2) | 30.6 (29.1 to 44.1) | 24.1x | 28.4 (27.9 to 31.6) | 22.4x |
| Gson parse+write | 2.7 (2.4 to 6.7) | 60.0 (32.6 to 127.6) | 22.2x | 39.2 (34.8 to 75.9) | 14.5x |

"vs JVM" is time divided by the JVM's time: below 1 is faster, above 1 is slower.

## Start-up

A hello-world program, 15 process starts each, wall time in milliseconds:

| | median | fastest | slowest |
|---|---|---|---|
| JVM hello | 56 | 47 | 71 |
| J2Net JIT hello | 41 | 36 | 52 |
| J2Net AOT hello | 9 | 8 | 14 |

"J2Net JIT" is a .NET program that references a dll translated at build time.

## Run it yourself

`JDK=/path/to/jdk-25 tests/bench/run-bench.sh [rid]`, then `tests/bench/report.py`.
