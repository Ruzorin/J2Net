# Library compatibility

One small program per library, run on the JVM (OpenJDK 25) and through J2Net. "Identical" means the program's output is
byte-identical to the JVM's.

| Mode | Identical |
|---|---|
| Default mode (J2Net's own JDK subset, C#) | 14 of 59 |
| Full JDK mode (`--jdk`, experimental, see [FULL_JDK.md](FULL_JDK.md)) | 59 of 59 |

**What this shows and what it does not**

- The libraries are real, unmodified jars. The programs were written by the J2Net project, and failures they showed were
  fixed where possible. Each one calls a few functions of its library, so "identical" is not a promise for the rest of it.
- The jars are the ones that were on the test machine (a Maven cache), not a ranking of the most popular libraries.
  Missing from it, and therefore untested: Jackson, SnakeYAML, picocli and many others.
- A failure in default mode is nearly always a JDK class that the C# subset does not have. The jar itself still
  translates; the call throws when it runs.
- All 59 programs ran in one pass on 23 December 2026. Linux x64, JIT. Neither mode was run on Windows or macOS.

Run it yourself: `JDK=/path/to/jdk-25 tests/compat/run-compat.sh`, then `tests/compat/report.py`. The programs are in
[tests/compat/smoke](../tests/compat/smoke).

| Library | Default mode | Full JDK mode | First problem |
|---|---|---|---|
| aircompressor-0.27 | fails | identical | default: NoClassDefFoundError: sun/misc/Unsafe |
| asm-9.9.1 | identical | identical |   |
| bcprov-jdk18on-1.84 | fails | identical | default: NoClassDefFoundError: java/util/logging/Logger |
| bson-5.6.2 | fails | identical | default: NoSuchMethodError: 'int java.lang.Character.getType(char)' |
| caffeine-3.1.8 | fails | identical | default: NoSuchMethodError: 'java.lang.System$Logger java.lang.System.getLogger(java.lang.String)' |
| commonmark-0.24.0 | fails | identical | default: NoClassDefFoundError: java/util/BitSet |
| commons-beanutils-1.9.4 | fails | identical | default: NoClassDefFoundError: java/security/AccessController |
| commons-cli-1.5.0 | fails | identical | default: NoSuchMethodError: 'boolean java.lang.Character.isJavaIdentifierPart(char)' |
| commons-codec-1.19.0 | fails | identical | default: NoSuchFieldError: Class java.nio.charset.StandardCharsets does not have member field 'java.nio.charset.Charset |
| commons-collections-3.2.2 | identical | identical |   |
| commons-collections4-4.5.0 | identical | identical |   |
| commons-compress-1.28.0 | fails | identical | default: NoSuchFieldError: Class java.nio.charset.StandardCharsets does not have member field 'java.nio.charset.Charset |
| commons-csv-1.10.0 | fails | identical | default: java.io.IOException: mark() not supported |
| commons-io-2.21.0 | fails | identical | default: NoSuchFieldError: Class java.nio.charset.StandardCharsets does not have member field 'java.nio.charset.Charset |
| commons-lang3-3.20.0 | fails | identical | default: java.util.regex.PatternSyntaxException: Invalid pattern '\p{InCombiningDiacriticalMarks}' at offset 31. Unknown |
| commons-math3-3.6.1 | fails | identical | default: NoClassDefFoundError: java/text/NumberFormat |
| commons-text-1.12.0 | fails | identical | default: java.util.regex.PatternSyntaxException: Invalid pattern '\p{InCombiningDiacriticalMarks}' at offset 31. Unknown |
| curvesapi-1.08 | identical | identical |   |
| fastdoubleparser-2.0.1 | fails | identical | default: NoSuchMethodError: 'java.math.BigDecimal java.math.BigDecimal.scaleByPowerOfTen(int)' |
| fastutil-8.5.12 | identical | identical |   |
| freemarker-2.3.34 | fails | identical | default: NoClassDefFoundError: java/util/logging/Logger |
| gson-2.13.2 | identical | identical |   |
| guava-33.5.0-jre | fails | identical | default: NoSuchMethodError: 'void java.util.Arrays.fill(java.lang.Object[], int, int, java.lang.Object)' |
| hamcrest-2.2 | identical | identical |   |
| handlebars-4.3.0 | fails | identical | default: NoSuchMethodError: 'int java.util.concurrent.LinkedBlockingQueue.drainTo(java.util.Collection, int)' |
| httpcore-4.4.16 | fails | identical | default: NoClassDefFoundError: java/util/BitSet |
| java-diff-utils-4.12 | identical | identical |   |
| java-ordered-properties-1.0.4 | fails | identical | default: NoClassDefFoundError: java/util/Properties |
| JavaEWAH-1.1.7 | identical | identical |   |
| javax.json-1.1.4 | fails | identical | default: NoClassDefFoundError: java/util/ServiceLoader |
| jdom2-2.0.6.1 | fails | identical | default: NoClassDefFoundError: org/xml/sax/helpers/DefaultHandler |
| jimfs-1.3.0 | fails | identical | default: NoClassDefFoundError: java/util/logging/Logger |
| joda-time-2.10.10 | fails | identical | default: NoClassDefFoundError: java/security/AccessController |
| joml-1.10.8 | fails | identical | default: NoClassDefFoundError: java/text/DecimalFormat |
| jopt-simple-5.0.4 | fails | identical | default: NoClassDefFoundError: java/util/ResourceBundle |
| json-20231013 | identical | identical |   |
| json-simple-3.0.2 | identical | identical |   |
| junit-4.13.2 | fails | identical | default: NoClassDefFoundError: java/io/ObjectStreamClass |
| jzlib-1.1.1 | fails | identical | default: NoSuchMethodError: 'void java.lang.String.&lt;init>(byte[], int, int)' |
| maven-artifact-3.0 | fails | identical | default: NoClassDefFoundError: java/util/Stack |
| maven-model-3.0 | fails | identical | default: NoClassDefFoundError: java/lang/Runtime |
| minimal-json-0.9.5 | identical | identical |   |
| netty-buffer-4.2.9.Final | fails | identical | default: NoClassDefFoundError: java/util/logging/Logger |
| netty-codec-http-4.2.9.Final | fails | identical | default: NoClassDefFoundError: java/util/logging/Logger |
| nimbus-jose-jwt-10.6 | fails | identical | default: NoClassDefFoundError: java/util/Date |
| org.eclipse.jgit-5.12.0.202106070339-r | fails | identical | default: NoSuchMethodError: 'int java.util.concurrent.LinkedBlockingQueue.drainTo(java.util.Collection, int)' |
| pcollections-4.0.1 | fails | identical | default: NoClassDefFoundError: java/util/AbstractSequentialList |
| plexus-interpolation-1.29 | fails | identical | default: NoClassDefFoundError: java/util/Stack |
| plexus-utils-4.0.2 | fails | identical | default: NoSuchMethodError: 'char java.lang.Character.toTitleCase(char)' |
| plexus-xml-3.0.1 | fails | identical | default: NoClassDefFoundError: java/lang/Runtime |
| poi-5.5.1 | fails | identical | default: NoClassDefFoundError: java/lang/ThreadDeath |
| protobuf-java-4.33.2 | fails | identical | default: NoClassDefFoundError: java/util/logging/Logger |
| qdox-2.2.0 | fails | identical | default: NoClassDefFoundError: java/lang/ClassLoader |
| RoaringBitmap-1.0.0 | identical | identical |   |
| slf4j-simple-1.7.36 | fails | identical | default: NoSuchMethodError: 'int java.util.concurrent.LinkedBlockingQueue.drainTo(java.util.Collection, int)' |
| SparseBitSet-1.3 | identical | identical |   |
| velocity-engine-core-2.4 | fails | identical | default: NoSuchMethodError: 'int java.util.concurrent.LinkedBlockingQueue.drainTo(java.util.Collection, int)' |
| xercesImpl-2.12.2 | fails | identical | default: NoClassDefFoundError: java/security/AccessController |
| xz-1.10 | fails | identical | default: NoClassDefFoundError: java/util/zip/CRC32 |

## Does it translate at all?

This part was measured with version 0.1 and not repeated for 0.2.

`tests/compat/scan-all.sh` translates every jar of the same Maven cache on its own, in default mode and without its
dependencies, and lets the JIT compile every method. This says nothing about correct behaviour.

- 275 jars contain classes. **272 translated**, 73,149 classes in total.
- Not finished: fastutil-8.5.12 (timeout), fastutil-8.5.2 (timeout), poi-ooxml-lite-5.5.1 (timeout). The limit was 120 seconds per jar.
- Five jars were scanned again after fixes that the first scan led to; the numbers are from the later scan.
- The JIT rejected 11 methods, in 1 jar (org.eclipse.jgit-5.12.0.202106070339-r). Such a method throws when it is called.
- Only 16 jars have no unsupported place at all: most name some JDK class that default mode lacks.
