# Full JDK mode (experimental)

By default J2Net uses its own C# implementation of a JDK subset. With `--jdk <path>` it takes everything it does not
implement from **the JDK installed on your own machine**, by translating that JDK's class files.

```sh
j2net run app.jar --jdk /usr/lib/jvm/java-25-openjdk-amd64
```

It is opt-in and experimental. It works with `j2net run`, `call` and `scan` on a JIT runtime (desktop, server).

## How it works

| Layer | What it is | Where it comes from |
|---|---|---|
| Core | `java.lang.Object`/`String`/`Class`/boxes, exceptions, `Thread`, `java.lang.ref`, reflection, `java.lang.invoke`, native methods | C# in this repository |
| Glue | own replacements for `System`, `ServiceLoader`, `ProcessImpl` and a few JDK-internal entry points | Java in `src/jdkglue` (MIT), embedded compiled |
| JDK | everything else: `java.util`, `java.time`, `java.text`, streams, `java.util.concurrent`, regex, NIO, crypto, XML, ... | translated from your JDK's `jmods` folder |

- A class resolves in that order. A class nobody has gives `NoClassDefFoundError` when it is used.
- Translation is **per module**: the first use of anything translates all of `java.base`; other modules follow when a
  class refers to them. The result is cached (`J2NET_JDKCACHE`, default: your user cache folder).
- In this mode `java.util.HashMap` and the other collections are the JDK's own, not J2Net's C# versions.
- `java.lang.String` stays `System.String`. JDK code that looks inside a String gets small replacements.

## Results

Measured with OpenJDK 25.0.5.1 on Linux x64, .NET 10 (JIT), on a shared 2-vCPU machine under load, so wall times are noisy.

| What | Result |
|---|---|
| Classes of `java.base` translated | 6,098 (including glue), all load |
| Left out of `java.base` on purpose | the `java.lang.invoke` implementation, the class-file API, the foreign-memory implementation |
| Unresolved call sites or methods in `java.base` | 1,331, of which 246 are native methods without a C# body; each throws only when it is reached |
| Behaviour probes identical to the JVM | 125 of 126 (`tests/fulljdk/JdkCheck.java`) |
| Library programs identical to the JVM | 59 of 59, against 13 of 59 in default mode ([COMPATIBILITY.md](COMPATIBILITY.md)) |
| First use (translate `java.base`) | 10 to 16 s, once |
| Later starts | about 0.7 s for hello world; 1.2 to 2.4 s for a `java.time` program that the JVM runs in 0.5 to 0.7 s |
| Size | `java.base` 11 MB + 5 MB metadata; `jdk.localedata` (non-English locales) 28 MB; `java.xml` 4.6 MB + 2.6 MB |

**How to read the 126 probes.** They were written by the J2Net project itself, and failures they showed were fixed. Most
classes get one or two calls. The library programs run third-party code, but the programs themselves were also written by
the project. Both show that the approach works across the JDK; they are not a measure of how much of the
JDK is correct.

## What does not work

- **Networking is IPv4 on Linux only.** `Socket`, `ServerSocket`, `DatagramSocket`, NIO channels and selectors, asynchronous channels,
  `HttpURLConnection`, `HttpClient` and TLS 1.3 were tested over loopback, alone and against a JVM in both directions
  (`tests/fulljdk/net/run.sh`). IPv6, Unix domain sockets and other systems are missing. Multicast and real networks are untested.
- **AWT, Swing, JNI**, and anything else that needs a native library of the JDK.
- **Deserializing objects that contain boxed values** (`Integer`, `Long`, ...).
- **Native AOT** is a feasibility result, not a supported path yet: see below.
- **The MSBuild integration** (`JavaReference`) does not use this mode yet.
- **Windows JDKs**: `java.nio.file` needs the native methods of the Windows provider, which are missing. macOS is untested.
- **JDKs without a `jmods` folder** are not read. JDKs other than 25 are untested.
- Compressed output of `Deflater`/`GZIPOutputStream` is valid but can differ from the JVM's bytes (.NET ships another zlib).
- Modules are not modelled: every class reports one unnamed module. Virtual threads are not available.

## Native AOT: feasibility check

`j2net build app.jar -o dir --jdk <path> [--modules jdk.localedata,...]` writes the application and the JDK modules as
dlls. A project can reference them and publish with `PublishAot`. Trimming then removes the JDK code nothing refers to.
Results on Linux x64, 23 December 2026:

| Program | Native executable | Output against the JVM |
|---|---|---|
| 20-line `java.time` program (time zones, German and Japanese formats) | 21 MB | identical |
| the 126 probes (crypto, XML, regex, streams, files, ...) | 28 MB | 123 of 126 identical |

The three differences: `Proxy` (its class is generated at run time) and both serialization probes.

What stands between this and a phone:

- **Never run on iOS or Android.** Native AOT on Linux has the same "no run-time code generation" rule as iOS, which is
  why this result is encouraging, but nothing more than that was tested.
- **The executable still reads the JDK folder at run time** (time zone data, resources inside `jmods`). Shipping means
  packing the needed files with the application. That is not built.
- **Classes reached by name need a keep list.** A JIT run with `J2NET_TRACE_REFLECTION=keep.xml` writes one, to be used as
  `TrimmerRootDescriptor`. Paths the run did not take are not in it.
- The size is the whole executable. An application that ships this ships translated OpenJDK code (see below).

## Licence position, in plain words

This is a description, not legal advice.

- J2Net contains no JDK class, translated or not. Its own code, including the glue, is MIT.
- OpenJDK is licensed under the GPL version 2 with the Classpath Exception. Translating its classes produces a derived
  form of them, so the files in the cache folder are under **that** licence, not under MIT.
- Using them on your own machine is simply using your JDK.
- If you **distribute** those translated files with a program, you distribute GPLv2+CE code and have its obligations
  (licence text, source offer). The Classpath Exception is meant to let your own code keep its own licence. Vendor JDKs
  can have other terms: check yours.
