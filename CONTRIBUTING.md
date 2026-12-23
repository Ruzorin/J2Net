# Contributing

Thanks for your interest. J2Net's bar for a change is **JVM-identical behaviour, proved by a test**.

## Build and test

```sh
dotnet build -c Release src/J2Net.Cli/J2Net.Cli.csproj   # .NET 10 SDK
JDK=/path/to/jdk-25 tests/run-conformance.sh              # all tests; or: tests/run-conformance.sh MapCheck FmtCheck
tests/run-fuzz.sh                                         # heavy differential fuzzing (millions of operations)
```

Each test class in `tests/conformance/src/j2net/conformance` has `public static String run()` and
`main(String[])` that prints it. The script runs it on the JVM and through `j2net run`, and compares stdout byte for
byte. `tests/out/<Class>.jvm.txt` and `.net.txt` hold both outputs.

## Adding a feature or fixing a difference

1. Write or extend a conformance test that shows the JVM's behaviour, including edge cases and exception messages.
2. Make it pass. If exactness is impossible, document the difference in the README's "Known limitations".
3. Keep translator changes deterministic: the same jar must produce the same assembly. Bump `Translator.Version`
   when the output of the translation changes, because it is part of the cache key.

## Clean-room rule for the JDK shim

Implement JDK behaviour from the Java SE API specification (Javadoc) and from observing a real JVM. Do **not** copy,
translate or paraphrase OpenJDK source code (GPLv2 + Classpath Exception) or any other implementation whose licence is
incompatible. If a behaviour depends on an internal algorithm (iteration order, growth points), describe it from JVM
observations first. `docs/clean-room/SPEC.md` and its probes show how: black-box output, or reflection on the live JDK
objects with `--add-opens`. Then implement from that description, and prove it with a differential fuzz test.
`PROVENANCE.md` records the origin of every file; keep it current.

## AI-assisted contributions

They are welcome. Say so in the pull request, review the code as if you had written it yourself, and apply the same
clean-room rule. Do not ask a model to reproduce JDK source.

## Licence

By contributing, you agree that your contribution is licensed under the repository's licence (see `LICENSE`).
