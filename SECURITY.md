# Security

## Supported versions

Only the latest version gets fixes.

## Reporting a vulnerability

Please do not open a public issue. Use GitHub's private reporting: the repository's **Security** tab, then **Report a
vulnerability**. This is a small project, so there is no guaranteed response time.

## What J2Net does and does not protect against

- **J2Net is not a sandbox.** Translated Java code runs with all rights of the .NET process. Do not translate or run jars
  you do not trust.
- The translator reads class files without the JVM's bytecode verifier. A damaged or hostile class file can produce
  invalid IL.
- In full JDK mode, cryptography comes from the local JDK's Java code and random numbers from .NET. J2Net has had no
  security audit.
