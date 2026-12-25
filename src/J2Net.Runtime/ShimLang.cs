// JDK shim, java.lang part: Throwable hierarchy (Java names, Java toString/message rules), .NET fault -> Java
// exception mapping, StringBuilder/StringBuffer, Enum, Class helpers, MatchException. Behaviour follows the JDK 25 class
// library specification (javadoc); the conformance tests (tests/conformance) check it against the JVM byte for byte.
using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using J2Net;

namespace java.lang
{
    public interface Runnable { void run(); }
    public interface Comparable { int compareTo(object? o); }
    public interface AutoCloseable { void close(); }
    public interface Cloneable { }
    public interface Iterable
    {
        java.util.Iterator iterator();
        void forEach(java.util.function.Consumer action) { Rt.Nn(action); var it = iterator(); while (it.hasNext()) action.accept(it.next()); }
    }

    /// java.lang.Record: base class of records (toString/equals/hashCode come from the ObjectMethods indy bootstrap)
    public abstract class Record { protected Record() { } }

    public sealed class StackTraceElement : java.io.Serializable
    {
        readonly string _c, _m; readonly string? _f; readonly int _l;
        public StackTraceElement(string declaringClass, string methodName, string? fileName, int lineNumber) { _c = declaringClass; _m = methodName; _f = fileName; _l = lineNumber; }
        public StackTraceElement(string? loader, string? module, string? moduleVersion, string declaringClass, string methodName, string? fileName, int lineNumber) : this(declaringClass, methodName, fileName, lineNumber) { }
        public string getClassName() => _c; public string getMethodName() => _m; public string? getFileName() => _f; public int getLineNumber() => _l; public bool isNativeMethod() => _l == -2;
        public string? getModuleName() => null; public string? getModuleVersion() => null; public string? getClassLoaderName() => null;
        public bool equals(object? o) => o is StackTraceElement e && e._c == _c && e._m == _m && e._f == _f && e._l == _l;
        public int hashCode() => unchecked(31 * (31 * (31 * Rt.Hash(_c) + Rt.Hash(_m)) + Rt.Hash(_f)) + _l);
        public string toString() => _c + "." + _m + (_l == -2 ? "(Native Method)" : _f is null ? "(Unknown Source)" : _l >= 0 ? "(" + _f + ":" + _l + ")" : "(" + _f + ")");
        public override bool Equals(object? o) => equals(o); public override int GetHashCode() => hashCode(); public override string ToString() => toString();
    }

    /// java.lang.Throwable -> a .NET exception, so athrow / catch map onto .NET exception handling.
    /// detailMessage is kept separately (Java null vs "" matters for toString; .NET Message is never null).
    public class Throwable : System.Exception
    {
        /// J2NET_STACKTRACES=1 (or Rt.StackTraces = true): record the Java stack at construction, as the JVM does (off by default: it costs
        /// tens of microseconds per exception)
        internal System.Diagnostics.StackTrace? _st = Rt.StackTraces ? new System.Diagnostics.StackTrace(1, false) : null; StackTraceElement[]? _ste;
        string? _detail;
        Throwable? _cause; bool _causeSet;
        System.Collections.Generic.List<Throwable>? _suppressed;
        public Throwable() : base("") { }
        public Throwable(string? message) : base(message ?? "") { _detail = message; }
        public Throwable(string? message, Throwable? cause) : base(message ?? "") { _detail = message; _cause = cause; _causeSet = true; }
        public Throwable(Throwable? cause) : base(cause?.toString() ?? "") { _detail = cause?.toString(); _cause = cause; _causeSet = true; }
        protected Throwable(string? message, Throwable? cause, bool enableSuppression, bool writableStackTrace) : this(message, cause) { }
        internal Throwable(string? message, System.Exception host) : base(message ?? "", host) { _detail = message; }
        public virtual string? getMessage() => _detail;
        public virtual string? getLocalizedMessage() => getMessage();
        public virtual Throwable? getCause() => _cause;
        public virtual Throwable initCause(Throwable? cause)
        {
            if (_causeSet) throw new IllegalStateException("Can't overwrite cause with " + Rt.Str(cause), this);
            if (ReferenceEquals(cause, this)) throw new IllegalArgumentException("Self-causation not permitted", this);
            _cause = cause; _causeSet = true; return this;
        }
        public void addSuppressed(Throwable? exception)
        {
            if (ReferenceEquals(exception, this)) throw new IllegalArgumentException("Self-suppression not permitted", exception);
            Rt.Nn(exception, "Cannot suppress a null exception.");
            (_suppressed ??= new()).Add(exception!);
        }
        public Throwable[] getSuppressed() => _suppressed?.ToArray() ?? Array.Empty<Throwable>();
        public virtual Throwable fillInStackTrace() => this;
        public virtual StackTraceElement[] getStackTrace() => (StackTraceElement[])(_ste ??= Rt.JavaFrames(_st ?? new System.Diagnostics.StackTrace(this, false))).Clone();
        public virtual void setStackTrace(StackTraceElement[] st) => _ste = (StackTraceElement[])st.Clone();
        /// NOTE: no stack frames (the JVM prints "\tat ..." lines that cannot exist here); toString + suppressed + cause chain
        public virtual void printStackTrace() => printStackTrace(Rt.JSystem.err);
        public void printStackTrace(java.io.PrintStream s)
        {
            s.println(toString()); if (Rt.StackTraces) foreach (var f in getStackTrace()) s.println("\tat " + f);
            foreach (var x in getSuppressed()) s.println("\tSuppressed: " + x.toString());
            var seen = new System.Collections.Generic.HashSet<Throwable>(ReferenceEqualityComparer.Instance) { this };
            for (var c = getCause(); c is not null && seen.Add(c); c = c.getCause()) { s.println("Caused by: " + c.toString()); if (Rt.StackTraces) foreach (var f in c.getStackTrace()) s.println("\tat " + f); }
        }
        public virtual string toString()
        {
            var m = getLocalizedMessage();
            var n = Rt.JClass.getName(GetType());
            return m is not null ? n + ": " + m : n;
        }
        public override string ToString() => toString();
        public override string Message => getMessage() ?? "";
    }

    public class Exception : Throwable
    {
        public Exception() { } public Exception(string? m) : base(m) { } public Exception(string? m, Throwable? c) : base(m, c) { } public Exception(Throwable? c) : base(c) { }
        protected Exception(string? m, Throwable? c, bool a, bool b) : base(m, c) { }
        internal Exception(string? m, System.Exception host) : base(m, host) { }
    }
    public class RuntimeException : Exception
    {
        public RuntimeException() { } public RuntimeException(string? m) : base(m) { } public RuntimeException(string? m, Throwable? c) : base(m, c) { } public RuntimeException(Throwable? c) : base(c) { }
        protected RuntimeException(string? m, Throwable? c, bool a, bool b) : base(m, c) { }
        internal RuntimeException(string? m, System.Exception host) : base(m, host) { }
    }
    public class Error : Throwable
    {
        public Error() { } public Error(string? m) : base(m) { } public Error(string? m, Throwable? c) : base(m, c) { } public Error(Throwable? c) : base(c) { }
        protected Error(string? m, Throwable? c, bool a, bool b) : base(m, c) { }
    }
    public class IllegalArgumentException : RuntimeException { public IllegalArgumentException() { } public IllegalArgumentException(string? m) : base(m) { } public IllegalArgumentException(string? m, Throwable? c) : base(m, c) { } public IllegalArgumentException(Throwable? c) : base(c) { } }
    public class IllegalStateException : RuntimeException { public IllegalStateException() { } public IllegalStateException(string? m) : base(m) { } public IllegalStateException(string? m, Throwable? c) : base(m, c) { } public IllegalStateException(Throwable? c) : base(c) { } }
    public class NumberFormatException : IllegalArgumentException
    {
        public NumberFormatException() { } public NumberFormatException(string? m) : base(m) { }
        internal static NumberFormatException forInputString(string s, int radix) => new("For input string: \"" + s + "\"" + (radix == 10 ? "" : " under radix " + radix));
    }
    public class NullPointerException : RuntimeException { public NullPointerException() { } public NullPointerException(string? m) : base(m) { } }
    public class ArithmeticException : RuntimeException { public ArithmeticException() { } public ArithmeticException(string? m) : base(m) { } }
    public class ClassCastException : RuntimeException { public ClassCastException() { } public ClassCastException(string? m) : base(m) { } }
    public class ArrayStoreException : RuntimeException { public ArrayStoreException() { } public ArrayStoreException(string? m) : base(m) { } }
    public class NegativeArraySizeException : RuntimeException { public NegativeArraySizeException() { } public NegativeArraySizeException(string? m) : base(m) { } }
    public class IndexOutOfBoundsException : RuntimeException
    {
        public IndexOutOfBoundsException() { } public IndexOutOfBoundsException(string? m) : base(m) { }
        public IndexOutOfBoundsException(int index) : base("Index out of range: " + index) { }
        public IndexOutOfBoundsException(long index) : base("Index out of range: " + index) { }
    }
    public class ArrayIndexOutOfBoundsException : IndexOutOfBoundsException
    {
        public ArrayIndexOutOfBoundsException() { } public ArrayIndexOutOfBoundsException(string? m) : base(m) { }
        public ArrayIndexOutOfBoundsException(int index) : base("Array index out of range: " + index) { }
    }
    public class StringIndexOutOfBoundsException : IndexOutOfBoundsException
    {
        public StringIndexOutOfBoundsException() { } public StringIndexOutOfBoundsException(string? m) : base(m) { }
        public StringIndexOutOfBoundsException(int index) : base("String index out of range: " + index) { }
    }
    public class UnsupportedOperationException : RuntimeException { public UnsupportedOperationException() { } public UnsupportedOperationException(string? m) : base(m) { } public UnsupportedOperationException(string? m, Throwable? c) : base(m, c) { } public UnsupportedOperationException(Throwable? c) : base(c) { } }
    public class IllegalMonitorStateException : RuntimeException { public IllegalMonitorStateException() { } public IllegalMonitorStateException(string? m) : base(m) { } }
    public class CloneNotSupportedException : Exception { public CloneNotSupportedException() { } public CloneNotSupportedException(string? m) : base(m) { } }
    public class InterruptedException : Exception { public InterruptedException() { } public InterruptedException(string? m) : base(m) { } }
    /// JDK: java.lang.ThreadLocal (withInitial / get / set / remove)
    public class ThreadLocal
    {
        readonly System.Threading.ThreadLocal<(bool set, object? v)> _v = new();
        readonly java.util.function.Supplier? _init;
        public ThreadLocal() { }
        ThreadLocal(java.util.function.Supplier init) { _init = init; }
        public static ThreadLocal withInitial(java.util.function.Supplier supplier) => new(supplier ?? throw new NullPointerException());
        protected virtual object? initialValue() => _init?.get();
        public object? get() { var x = _v.Value; if (x.set) return x.v; var iv = initialValue(); _v.Value = (true, iv); return iv; }
        public void set(object? v) => _v.Value = (true, v);
        public void remove() => _v.Value = (false, null);
    }
    /// java.lang.ClassValue (lazily computed per-class value; the first value installed wins, like the JDK under races)
    public abstract class ClassValue
    {
        readonly System.Collections.Generic.Dictionary<System.Type, object?> _t = new();
        protected ClassValue() { }
        protected abstract object? computeValue(System.Type type);
        public object? get(System.Type type)
        {
            if (type is null) throw new NullPointerException();
            lock (_t) if (_t.TryGetValue(type, out var v)) return v;
            var nv = computeValue(type);
            lock (_t) { if (_t.TryGetValue(type, out var v2)) return v2; _t[type] = nv; }
            return nv;
        }
        public void remove(System.Type type) { if (type is null) throw new NullPointerException(); lock (_t) _t.Remove(type); }
    }
    public class ReflectiveOperationException : Exception { public ReflectiveOperationException() { } public ReflectiveOperationException(string? m) : base(m) { } public ReflectiveOperationException(string? m, Throwable? c) : base(m, c) { } public ReflectiveOperationException(Throwable? c) : base(c) { } }
    public class ClassNotFoundException : ReflectiveOperationException { public ClassNotFoundException() { } public ClassNotFoundException(string? m) : base(m) { } public ClassNotFoundException(string? m, Throwable? c) : base(m, c) { } }
    public class SecurityException : RuntimeException { public SecurityException() { } public SecurityException(string? m) : base(m) { } public SecurityException(string? m, Throwable? c) : base(m, c) { } }
    /// JDK: java.lang.MatchException (Java 21): thrown by exhaustive pattern switches / record pattern accessor failures
    public sealed class MatchException : RuntimeException { public MatchException(string? m, Throwable? c) : base(m, c) { } }
    public class LinkageError : Error { public LinkageError() { } public LinkageError(string? m) : base(m) { } public LinkageError(string? m, Throwable? c) : base(m, c) { } }
    public class IncompatibleClassChangeError : LinkageError { public IncompatibleClassChangeError() { } public IncompatibleClassChangeError(string? m) : base(m) { } }
    public class AbstractMethodError : IncompatibleClassChangeError { public AbstractMethodError() { } public AbstractMethodError(string? m) : base(m) { } }   // v3
    public class VerifyError : LinkageError { public VerifyError() { } public VerifyError(string? m) : base(m) { } }   // v3
    public class NoSuchFieldError : IncompatibleClassChangeError { public NoSuchFieldError() { } public NoSuchFieldError(string? m) : base(m) { } }
    public class NoSuchMethodError : IncompatibleClassChangeError { public NoSuchMethodError() { } public NoSuchMethodError(string? m) : base(m) { } }
    public class NoClassDefFoundError : LinkageError { public NoClassDefFoundError() { } public NoClassDefFoundError(string? m) : base(m) { } }
    public class ExceptionInInitializerError : LinkageError
    {
        readonly Throwable? _ex;
        public ExceptionInInitializerError() { } public ExceptionInInitializerError(string? m) : base(m) { }
        public ExceptionInInitializerError(Throwable? thrown) : base(null, thrown) { _ex = thrown; }
        public Throwable? getException() => _ex;
    }
    public class UnsatisfiedLinkError : LinkageError { public UnsatisfiedLinkError() { } public UnsatisfiedLinkError(string? m) : base(m) { } }
    public class AssertionError : Error
    {
        public AssertionError() { }
        public AssertionError(object? detail) : base(Rt.Str(detail)) { if (detail is Throwable t) initCause(t); }
        public AssertionError(string? m, Throwable? c) : base(m, c) { }
        public AssertionError(bool d) : base(d ? "true" : "false") { }
        public AssertionError(char d) : base(d.ToString()) { }
        public AssertionError(int d) : base(Rt.Str(d)) { }
        public AssertionError(long d) : base(Rt.Str(d)) { }
        public AssertionError(float d) : base(Rt.Str(d)) { }
        public AssertionError(double d) : base(Rt.Str(d)) { }
    }
    public class VirtualMachineError : Error { public VirtualMachineError() { } public VirtualMachineError(string? m) : base(m) { } }
    public class OutOfMemoryError : VirtualMachineError { public OutOfMemoryError() { } public OutOfMemoryError(string? m) : base(m) { } }
    public class StackOverflowError : VirtualMachineError { public StackOverflowError() { } public StackOverflowError(string? m) : base(m) { } }
    public class InternalError : VirtualMachineError { public InternalError() { } public InternalError(string? m) : base(m) { } public InternalError(string? m, Throwable? c) : base(m) { initCause(c); } public InternalError(Throwable? c) : base(c?.toString()) { initCause(c); } }

    /// java.lang.Enum: name/ordinal; values() / valueOf come from the translated enum class (javac: $VALUES + $values())
    public abstract class Enum : Comparable
    {
        readonly string _name; readonly int _ordinal;
        protected Enum(string name, int ordinal) { _name = name; _ordinal = ordinal; if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported) lock (Made) { var t = getDeclaringClass(); if (!Made.TryGetValue(t, out var l)) Made[t] = l = new(); l.Add(this); } }
        // native AOT: values() may be trimmed away; the constants register themselves instead
        static readonly System.Collections.Generic.Dictionary<Type, System.Collections.Generic.List<Enum>> Made = new();
        public string name() => _name;
        public int ordinal() => _ordinal;
        public virtual string toString() => _name;
        public override string ToString() => toString();
        public sealed override bool Equals(object? o) => ReferenceEquals(this, o);
        /// NOTE: Java uses the identity hash (differs per JVM run, so it has no parity target); stable per object here
        public sealed override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
        public bool equals(object? o) => ReferenceEquals(this, o);
        public int hashCode() => RuntimeHelpers.GetHashCode(this);
        public int compareTo(object? o)
        {
            var e = (Enum)Rt.Nn(o)!;
            if (e.getDeclaringClass() != getDeclaringClass()) throw new ClassCastException();
            return _ordinal - e._ordinal;
        }
        /// JDK: Enum.getDeclaringClass: constant-specific class bodies are subclasses of the enum class
        public Type getDeclaringClass() { var t = GetType(); return t.BaseType == typeof(Enum) ? t : t.BaseType!; }

        static readonly ConcurrentDictionary<Type, Enum[]> Universe = new();
        /// all constants of an enum class in ordinal order (via the translated static values())
        public static Enum[] ConstantsOf(Type t)
            => Universe.GetOrAdd(t, static t =>
            {
                if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported && t.BaseType == typeof(Enum))
                {
                    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(t.TypeHandle);
                    lock (Made) if (Made.TryGetValue(t, out var l)) return l.OrderBy(e => e._ordinal).ToArray();
                }
                var m = t.GetMethod("values", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, Type.EmptyTypes)
                    ?? throw new IllegalArgumentException(Rt.JClass.getName(t) + " is not an enum class");
                return ((Array)m.Invoke(null, null)!).Cast<Enum>().ToArray();
            });
        public static Enum valueOf(Type enumClass, string? name)
        {
            if (name is null) throw new NullPointerException("Name is null");
            foreach (var e in ConstantsOf(enumClass)) if (e._name == name) return e;
            throw new IllegalArgumentException("No enum constant " + Rt.JClass.getCanonicalName(enumClass) + "." + name);
        }
    }

    /// java.lang.StringBuilder (Java semantics: Java toString of appended values, SIOOBE on bad indexes)
    /// java.lang.CharSequence as an interface of translated classes (a CharSequence value is 'object': String has no such interface in .NET)
    public interface CharSequence { int length(); char charAt(int i); object subSequence(int a, int b); string toString(); }

    public sealed partial class StringBuilder : Comparable, Appendable, CharSequence
    {
        object CharSequence.subSequence(int a, int b) => substring(a, b);
        Appendable Appendable.append(object? c) => append(c);
        Appendable Appendable.append(object? c, int s, int e) => append(c, s, e);
        Appendable Appendable.append(char c) => append(c);
        internal readonly CharBuf B;
        public StringBuilder() { B = new(16); }
        public StringBuilder(int capacity) { if (capacity < 0) throw new NegativeArraySizeException(Rt.Str(capacity)); B = new(capacity); }
        public StringBuilder(string s) { B = new((string)Rt.Nn(s)!); }
        public StringBuilder(object cs) { B = new(Rt.Str(Rt.Nn(cs))); }
        public StringBuilder append(object? o) { B.Append(Rt.Str(o)); return this; }
        public StringBuilder append(string? s) { B.Append(s ?? "null"); return this; }
        public StringBuilder append(object? cs, int start, int end) { var s = cs is null ? "null" : Rt.Str(cs); Rt.Bounds(start, end, s.Length); B.Append(s, start, end - start); return this; }
        public StringBuilder append(char[] c) { B.Append(c); return this; }
        public StringBuilder append(char[] c, int off, int len) { Rt.FromIndexSize(off, len, c.Length); B.Append(c, off, len); return this; }
        public StringBuilder append(bool b) { B.Append(b ? "true" : "false"); return this; }
        public StringBuilder append(char c) { B.Append(c); return this; }
        public StringBuilder append(int i) { B.Append((long)i); return this; }
        public StringBuilder append(long l) { B.Append(l); return this; }
        public StringBuilder append(float f) { B.Append(Rt.JFloat.toString(f)); return this; }
        public StringBuilder append(double d) { B.Append(Rt.JDouble.toString(d)); return this; }
        public StringBuilder appendCodePoint(int cp) { B.Append(char.ConvertFromUtf32(cp)); return this; }
        public StringBuilder insert(int off, string? s) { Rt.Offset(off, B.Length); B.Insert(off, s ?? "null"); return this; }
        public StringBuilder insert(int off, object? o) => insert(off, Rt.Str(o));
        public StringBuilder insert(int off, char c) => insert(off, c.ToString());
        public StringBuilder insert(int off, int i) => insert(off, Rt.Str(i));
        public StringBuilder insert(int off, long l) => insert(off, Rt.Str(l));
        public StringBuilder insert(int off, bool b) => insert(off, b ? "true" : "false");
        public StringBuilder insert(int off, double d) => insert(off, Rt.JDouble.toString(d));
        public StringBuilder insert(int off, float f) => insert(off, Rt.JFloat.toString(f));
        public StringBuilder insert(int off, char[] c) => insert(off, new string(c));
        public StringBuilder delete(int start, int end)
        {
            int len = B.Length; if (end > len) end = len;
            if (start < 0 || start > end) throw new StringIndexOutOfBoundsException("start " + start + ", end " + end + ", length " + len);
            B.Remove(start, end - start); return this;
        }
        public StringBuilder deleteCharAt(int i) { Rt.CheckIndex(i, B.Length, true); B.Remove(i, 1); return this; }
        public StringBuilder replace(int start, int end, string str)
        {
            int len = B.Length; if (end > len) end = len;
            if (start < 0 || start > len || start > end) throw new StringIndexOutOfBoundsException("start " + start + ", end " + end + ", length " + len);
            B.Remove(start, end - start).Insert(start, str); return this;
        }
        public StringBuilder reverse()
        {
            var a = B.ToString().ToCharArray(); Array.Reverse(a);
            for (int i = 0; i < a.Length - 1; i++) if (char.IsLowSurrogate(a[i]) && char.IsHighSurrogate(a[i + 1])) { (a[i], a[i + 1]) = (a[i + 1], a[i]); i++; }
            B.Clear().Append(a); return this;
        }
        public void setLength(int n)
        {
            if (n < 0) throw new StringIndexOutOfBoundsException("String index out of range: " + n);
            if (n <= B.Length) B.Length = n; else B.Length = n;
        }
        public void setCharAt(int i, char c) { Rt.CheckIndex(i, B.Length, true); B[i] = c; }
        public char charAt(int i) { Rt.CheckIndex(i, B.Length, true); return B[i]; }
        public int length() => B.Length;
        public bool isEmpty() => B.Length == 0;
        public int capacity() => B.Capacity;
        public void ensureCapacity(int n) => B.EnsureCapacity(Math.Max(0, n));
        public void trimToSize() { }
        public int indexOf(string s) => Rt.JString.indexOf(B.ToString(), s);
        public int indexOf(string s, int from) => Rt.JString.indexOf(B.ToString(), s, from);
        public int lastIndexOf(string s) => Rt.JString.lastIndexOf(B.ToString(), s);
        public int lastIndexOf(string s, int from) => Rt.JString.lastIndexOf(B.ToString(), s, from);
        public string substring(int start) => substring(start, B.Length);
        public string substring(int start, int end) { Rt.Bounds(start, end, B.Length); return B.ToString(start, end - start); }
        public object subSequence(int start, int end) => substring(start, end);
        public void getChars(int sb, int se, char[] dst, int db) { Rt.Bounds(sb, se, B.Length); B.CopyTo(sb, dst, db, se - sb); }
        public int compareTo(object? o) => Rt.JString.compareTo(B.ToString(), ((StringBuilder)Rt.Nn(o)!).B.ToString());
        public string toString() => B.ToString();
        public override string ToString() => B.ToString();
    }

    /// java.lang.StringBuffer (synchronized in Java; same observable results single-threaded)
    public sealed class StringBuffer : Appendable
    {
        Appendable Appendable.append(object? c) => append(c);
        Appendable Appendable.append(object? c, int s, int e) => append(c, s, e);
        Appendable Appendable.append(char c) => append(c);
        public StringBuffer append(object? cs, int start, int end) { lock (S) S.append(cs, start, end); return this; }
        readonly StringBuilder S;
        public StringBuffer() { S = new(); }
        public StringBuffer(int capacity) { S = new(capacity); }
        public StringBuffer(string s) { S = new(s); }
        public StringBuffer append(object? o) { lock (S) S.append(o); return this; }
        public StringBuffer append(string? s) { lock (S) S.append(s); return this; }
        public StringBuffer append(char[] c, int off, int n) { lock (S) S.append(c, off, n); return this; }
        public StringBuffer append(char[] c) { lock (S) S.append(c); return this; }
        public StringBuffer append(bool b) { lock (S) S.append(b); return this; }
        public StringBuffer append(char c) { lock (S) S.append(c); return this; }
        public StringBuffer append(int i) { lock (S) S.append(i); return this; }
        public StringBuffer append(long l) { lock (S) S.append(l); return this; }
        public StringBuffer append(float f) { lock (S) S.append(f); return this; }
        public StringBuffer append(double d) { lock (S) S.append(d); return this; }
        public StringBuffer insert(int off, string? s) { lock (S) S.insert(off, s); return this; }
        public StringBuffer insert(int off, object? o) { lock (S) S.insert(off, o); return this; }
        public StringBuffer insert(int off, char c) { lock (S) S.insert(off, c); return this; }
        public StringBuffer insert(int off, int i) { lock (S) S.insert(off, i); return this; }
        public StringBuffer delete(int a, int b) { lock (S) S.delete(a, b); return this; }
        public StringBuffer deleteCharAt(int i) { lock (S) S.deleteCharAt(i); return this; }
        public StringBuffer replace(int a, int b, string s) { lock (S) S.replace(a, b, s); return this; }
        public StringBuffer reverse() { lock (S) S.reverse(); return this; }
        public void setLength(int n) { lock (S) S.setLength(n); }
        public void setCharAt(int i, char c) { lock (S) S.setCharAt(i, c); }
        public char charAt(int i) { lock (S) return S.charAt(i); }
        public int length() { lock (S) return S.length(); }
        public bool isEmpty() { lock (S) return S.isEmpty(); }
        public int indexOf(string s) { lock (S) return S.indexOf(s); }
        public string substring(int a) { lock (S) return S.substring(a); }
        public string substring(int a, int b) { lock (S) return S.substring(a, b); }
        public string toString() { lock (S) return S.toString(); }
        public override string ToString() => toString();
    }

    /// java.lang.Thread on a .NET thread (platform threads; virtual threads are platform threads here)
    public partial class Thread : Runnable
    {
        static int _n;
        [ThreadStatic] static Thread? _current;
        static readonly Thread Main = new("main", true);
        readonly Runnable? _target; string _name; bool _daemon; System.Threading.Thread? _t; volatile bool _interrupted;
        Thread(string name, bool main) { _name = name; }
        public Thread() : this((Runnable?)null) { }
        public Thread(Runnable? target) { _target = target; _name = "Thread-" + (Interlocked.Increment(ref _n) - 1); }
        public Thread(Runnable? target, string name) { _target = target; _name = name; }
        public Thread(string name) { _name = name; }
        // full JDK mode: constructors and members that name JDK types (declared as object, see Translator.Loose)
        public Thread(object? group, Runnable? target) : this(target) { _group = group; }
        public Thread(object? group, string name) : this(name) { _group = group; }
        public Thread(object? group, Runnable? target, string name) : this(target, name) { _group = group; }
        public Thread(object? group, Runnable? target, string name, long stackSize) : this(target, name) { _group = group; }
        public Thread(object? group, Runnable? target, string name, long stackSize, bool inherit) : this(target, name) { _group = group; }
        object? _group, contextClassLoader; int _prio = 5; UncaughtExceptionHandler? _ueh; static UncaughtExceptionHandler? _dueh;
        internal long threadLocalRandomSeed; internal int threadLocalRandomProbe, threadLocalRandomSecondarySeed; internal volatile object? parkBlocker; internal object? threadLocals, inheritableThreadLocals, inheritedAccessControlContext;
        public interface UncaughtExceptionHandler { void uncaughtException(Thread t, Throwable e); }
        public object? getThreadGroup() => _group;
        public object? getContextClassLoader() => contextClassLoader; public void setContextClassLoader(object? l) => contextClassLoader = l;
        public int getPriority() => _prio; public void setPriority(int p) { if (p is < 1 or > 10) throw new IllegalArgumentException(); _prio = p; }
        public UncaughtExceptionHandler? getUncaughtExceptionHandler() => _ueh; public void setUncaughtExceptionHandler(UncaughtExceptionHandler? h) => _ueh = h;
        public static UncaughtExceptionHandler? getDefaultUncaughtExceptionHandler() => _dueh; public static void setDefaultUncaughtExceptionHandler(UncaughtExceptionHandler? h) => _dueh = h;
        public static bool holdsLock(object o) => System.Threading.Monitor.IsEntered(Rt.Nn(o)!);
        public static Thread currentCarrierThread() => currentThread();
        public void blockedOn(object? b) { }
        public static object[]? scopedValueCache() => null; public static void setScopedValueCache(object[]? c) { }
        public StackTraceElement[] getStackTrace() => System.Array.Empty<StackTraceElement>();
        public static void sleep(long ms, int nanos) => sleep(ms + (nanos > 0 && ms < long.MaxValue ? 1 : 0));
        readonly object _permitLock = new(); bool _permit;
        internal void Unpark() { lock (_permitLock) { _permit = true; System.Threading.Monitor.PulseAll(_permitLock); } }
        /// LockSupport.park: until unpark, interrupt, or the time (relative nanoseconds / absolute epoch milliseconds)
        internal static void Park(bool absolute, long time)
        {
            var t = currentThread();
            if (t._interrupted) return;
            var ts = !absolute && time == 0 ? System.Threading.Timeout.InfiniteTimeSpan : absolute ? DateTimeOffset.FromUnixTimeMilliseconds(Math.Min(time, 253402300799999)) - DateTimeOffset.UtcNow : TimeSpan.FromTicks(Math.Max(1, time / 100));
            if (absolute && ts <= TimeSpan.Zero) return;
            if (ts.TotalMilliseconds > int.MaxValue - 1) ts = TimeSpan.FromMilliseconds(int.MaxValue - 1);
            try { lock (t._permitLock) { if (!t._permit) System.Threading.Monitor.Wait(t._permitLock, ts); t._permit = false; } } catch (ThreadInterruptedException) { }
        }
        public virtual void run() => _target?.run();
        public void start()
        {
            if (_t is not null) throw new IllegalStateException();
            _t = new System.Threading.Thread(() => { _current = this; Rt.BgThread = true; try { run(); } catch (System.Exception e) { Died(e); } }) { IsBackground = _daemon, Name = _name };
            _t.IsBackground = _daemon; _group ??= currentThread()._group; contextClassLoader ??= currentThread().contextClassLoader;
            _t.Start();
        }
        /// reports an uncaught exception. .NET throws a pending interrupt out of the first wait, even out of the wait for the lock of
        /// System.err; here, at the end of the thread, nothing could catch it and the whole process would end. Java's lock waits ignore interrupts.
        void Died(System.Exception e)
        {
            var text = "Exception in thread \"" + _name + "\" " + Rt.Exc.J(e);
            // an interrupted wait in a synchronized .NET method can surface as another exception, so any failure is tried again
            for (int n = 0; n < 1000; n++) try { TakeInterrupt(); Rt.JSystem.err.println(text); return; } catch (System.Exception) { }
        }
        /// a wait that ends with InterruptedException clears the interrupt status
        internal static void Woken() { if (_current is { } t) t._interrupted = false; }
        /// consumes an interrupt that is pending in .NET. Sleep(0) would not notice it; Sleep(1) throws at once if there is one.
        static void TakeInterrupt() { try { System.Threading.Thread.Sleep(1); } catch (ThreadInterruptedException) { } }
        public void join() => _t?.Join();
        public void join(long ms) => _t?.Join(TimeSpan.FromMilliseconds(ms));
        public bool isAlive() => _t is { IsAlive: true };
        public string getName() => _name;
        public void setName(string n) => _name = n;
        public bool isDaemon() => _daemon;
        public void setDaemon(bool d) => _daemon = d;
        public void interrupt() { _interrupted = true; try { _t?.Interrupt(); } catch (System.Exception) { } }
        public bool isInterrupted() => _interrupted;
        public bool isVirtual() => false;
        public long threadId() => _t?.ManagedThreadId ?? 1;
        public long getId() => threadId();
        public static Thread currentThread() => _current ??= new Thread(System.Threading.Thread.CurrentThread.Name ?? ("Thread-" + System.Threading.Thread.CurrentThread.ManagedThreadId), true);
        public static bool interrupted() { var t = currentThread(); bool r = t._interrupted; t._interrupted = false; if (r) TakeInterrupt(); return r; }
        public static void sleep(long ms)
        {
            if (ms < 0) throw new IllegalArgumentException("timeout value is negative");
            try { System.Threading.Thread.Sleep(TimeSpan.FromMilliseconds(ms)); } catch (ThreadInterruptedException) { Woken(); throw new InterruptedException("sleep interrupted"); }
        }
        public static void onSpinWait() => System.Threading.Thread.SpinWait(1);
        public static void yield() => System.Threading.Thread.Yield();
        public override string ToString() => "Thread[#" + threadId() + "," + _name + ",5,main]";
    }
}

namespace java.io
{
    public interface Serializable { }
    public interface Closeable : java.lang.AutoCloseable { }
    public class IOException : java.lang.Exception { public IOException() { } public IOException(string? m) : base(m) { } public IOException(string? m, java.lang.Throwable? c) : base(m, c) { } public IOException(java.lang.Throwable? c) : base(c) { } }
    public class FileNotFoundException : IOException { public FileNotFoundException() { } public FileNotFoundException(string? m) : base(m) { } }
    public class UncheckedIOException : java.lang.RuntimeException { public UncheckedIOException(string? m, IOException c) : base(m, c) { } public UncheckedIOException(IOException c) : base(c) { } }

    /// System.out / System.err
    public sealed class PrintStream(TextWriter w)
    {
        public PrintStream(OutputStream o) : this(o, false) { }
        public PrintStream(OutputStream o, bool autoFlush) : this(new StreamWriter(new NetStream(null, o), new System.Text.UTF8Encoding(false), 1024) { AutoFlush = true }) { }
        public PrintStream(OutputStream o, bool autoFlush, java.nio.charset.Charset cs) : this(new StreamWriter(new NetStream(null, o), cs.E, 1024) { AutoFlush = true }) { }
        public void print(string? s) => w.Write(s ?? "null");
        public void print(object? o) => w.Write(Rt.Str(o));
        public void print(int i) => w.Write(Rt.Str(i));
        public void print(long l) => w.Write(Rt.Str(l));
        public void print(char c) => w.Write(c);
        public void print(bool b) => w.Write(b ? "true" : "false");
        public void print(double d) => w.Write(Rt.JDouble.toString(d));
        public void print(float f) => w.Write(Rt.JFloat.toString(f));
        public void print(char[] c) => w.Write(c);
        public void println(string? s) => w.Write((s ?? "null") + Rt.JSystem.NL);
        public void println(object? o) => w.Write(Rt.Str(o) + Rt.JSystem.NL);
        public void println(int i) => w.Write(Rt.Str(i) + Rt.JSystem.NL);
        public void println(long l) => w.Write(Rt.Str(l) + Rt.JSystem.NL);
        public void println(char c) => w.Write(c + Rt.JSystem.NL);
        public void println(bool b) => w.Write((b ? "true" : "false") + Rt.JSystem.NL);
        public void println(double d) => w.Write(Rt.JDouble.toString(d) + Rt.JSystem.NL);
        public void println(float f) => w.Write(Rt.JFloat.toString(f) + Rt.JSystem.NL);
        public void println(char[] c) => w.Write(new string(c) + Rt.JSystem.NL);
        public void println() => w.Write(Rt.JSystem.NL);
        public PrintStream printf(java.util.Locale? l, string fmt, object?[] args) { w.Write(Rt.JFormat.Format(l, fmt, args)); return this; }
        public PrintStream format(java.util.Locale? l, string fmt, object?[] args) => printf(l, fmt, args);
        public PrintStream printf(string fmt, object?[] args) { w.Write(Rt.JFormat.Format(fmt, args)); return this; }
        public PrintStream format(string fmt, object?[] args) => printf(fmt, args);
        public void flush() => w.Flush();
    }
}

namespace J2Net
{
    public static partial class Rt
    {
        // ------------------------------------------------------------------ null-tolerant Java helpers
        /// String.valueOf(Object): Java string form of any value (boxed primitives use Java formatting)
        public static string Str(object? o) => o switch
        {
            null => "null",
            string s => s,
            bool b => b ? "true" : "false",
            int i => i.ToString(CultureInfo.InvariantCulture),
            long l => l.ToString(CultureInfo.InvariantCulture),
            double d => JDouble.toString(d),
            float f => JFloat.toString(f),
            char c => c.ToString(),
            short s => s.ToString(CultureInfo.InvariantCulture),
            sbyte s => s.ToString(CultureInfo.InvariantCulture),
            Type t => JClass.toString(t),
            Array a => JClass.getName(a.GetType()) + "@" + ((uint)RuntimeHelpers.GetHashCode(a)).ToString("x"),
            _ => o.ToString() is var r && r is not null && ReferenceEquals(r, o.GetType().ToString()) ? BaseString(o) : r ?? "null",   // no toString(): Class@hash
        };
        /// Objects.equals
        public static bool Eq(object? a, object? b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a is int ia) return b is int ib && ia == ib;
            if (a is null) return false;
            if (b is null) return a.Equals(null);   // an overridden equals may accept null (org.json JSONObject.NULL)
            switch (a)
            {
                case string sa: return b is string sb && string.Equals(sa, sb, StringComparison.Ordinal);
                case double da: return b is double db && BitConverter.DoubleToInt64Bits(da == da ? da : double.NaN) == BitConverter.DoubleToInt64Bits(db == db ? db : double.NaN);
                case float fa: return b is float fb && BitConverter.SingleToInt32Bits(fa == fa ? fa : float.NaN) == BitConverter.SingleToInt32Bits(fb == fb ? fb : float.NaN);
            }
            return a.Equals(b);
        }
        /// Objects.hashCode (Java hashCode of each boxed type; String.hashCode)
        public static int Hash(object? o) => o switch
        {
            null => 0,
            string s => JString.hashCode(s),
            int i => i,
            long l => (int)(l ^ (long)((ulong)l >> 32)),
            bool b => b ? 1231 : 1237,
            char c => c,
            short s => s, sbyte s => s,
            double d => JDouble.hashCode(d),
            float f => JFloat.floatToIntBits(f),
            _ => o.GetHashCode(),
        };
        public static object? Nn(object? o) => o ?? throw new java.lang.NullPointerException();
        public static object? Nn(object? o, string msg) => o ?? throw new java.lang.NullPointerException(msg);

        // ------------------------------------------------------------------ jdk.internal.util.Preconditions messages
        public static void CheckIndex(int i, int len, bool str = false)
        {
            if ((uint)i >= (uint)len)
            {
                var m = "Index " + i + " out of bounds for length " + len;
                throw str ? new java.lang.StringIndexOutOfBoundsException(m) : new java.lang.IndexOutOfBoundsException(m);
            }
        }
        /// String/StringBuilder substring style range check
        public static void Bounds(int begin, int end, int len)
        {
            if (begin < 0 || begin > end || end > len) throw new java.lang.StringIndexOutOfBoundsException("Range [" + begin + ", " + end + ") out of bounds for length " + len);
        }
        public static void Offset(int off, int len)
        {
            if (off < 0 || off > len) throw new java.lang.StringIndexOutOfBoundsException("Range [" + off + ", " + len + ") out of bounds for length " + len);
        }
        public static void FromIndexSize(int from, int size, int len)
        {
            if ((len | from | size) < 0 || size > len - from) throw new java.lang.IndexOutOfBoundsException("Range [" + from + ", " + from + " + " + size + ") out of bounds for length " + len);
        }
        public static void FromToIndex(int from, int to, int len)
        {
            if (from < 0 || from > to || to > len) throw new java.lang.IndexOutOfBoundsException("Range [" + from + ", " + to + ") out of bounds for length " + len);
        }

        /// .NET runtime faults -> Java exceptions (catch dispatcher, Translator.Body)
        public static bool StackTraces = Environment.GetEnvironmentVariable("J2NET_STACKTRACES") == "1" || Environment.GetEnvironmentVariable("J2NET_STACK") == "1";
        /// Java view of a .NET stack: translated and core frames, without the exception constructors on top
        public static java.lang.StackTraceElement[] JavaFrames(System.Diagnostics.StackTrace st)
        {
            var l = new List<java.lang.StackTraceElement>(); bool top = true;
            foreach (var f in st.GetFrames())
            {
                if (f.GetMethod() is not { DeclaringType: { } t } m) continue;
                if (top && m.IsConstructor && typeof(java.lang.Throwable).IsAssignableFrom(t)) continue;
                top = false;
                if (t.Assembly == typeof(object).Assembly || t.Namespace is "J2Net" or "J2Net.Cli" || t.FullName!.StartsWith("System.", StringComparison.Ordinal)) continue;
                var n = m.Name == ".ctor" ? "<init>" : m.Name == ".cctor" ? "<clinit>" : m.Name; int d = n.IndexOf("$j2n", StringComparison.Ordinal); if (d > 0) n = n[..d];
                l.Add(new(JClass.getName(t), n, null, -1));
            }
            return l.ToArray();
        }

        public static class Exc
        {
            static java.lang.Throwable CastError(InvalidCastException e)
            {
                // "Unable to cast object of type 'A' to type 'B'."
                var p = e.Message.Split('\'');
                return p.Length == 5 ? new java.lang.ClassCastException(CastMessage(p[1], p[3])) : new java.lang.ClassCastException();
            }
            static string J(string net) => net switch { "System.String" => "java.lang.String", "System.Object" => "java.lang.Object", "System.Int32" => "java.lang.Integer", "System.Int64" => "java.lang.Long", "System.Boolean" => "java.lang.Boolean", "System.Double" => "java.lang.Double",
                "System.Single" => "java.lang.Float", "System.Char" => "java.lang.Character", "System.Int16" => "java.lang.Short", "System.SByte" => "java.lang.Byte", "System.RuntimeType" or "System.Type" => "java.lang.Class", _ => net.Replace('+', '$') };
            public static string CastMessage(string from, string to) => "class " + J(from) + " cannot be cast to class " + J(to);
            public static java.lang.Throwable J(object e)
            {
                var t = J0(e); if (e is System.Threading.ThreadInterruptedException) java.lang.Thread.Woken();
                if (StackTraces && e is System.Exception x && !ReferenceEquals(t, e) && x is not (TypeInitializationException or System.Reflection.TargetInvocationException)) t._st = Joined(x, t._st);   // from the faulting frame, not from this handler
                return t;
            }
            /// frames from the fault up to the handler, then the handler's callers
            static System.Diagnostics.StackTrace Joined(System.Exception x, System.Diagnostics.StackTrace? here)
            {
                var a = new System.Diagnostics.StackTrace(x, false).GetFrames(); var b = (here?.GetFrames() ?? System.Array.Empty<System.Diagnostics.StackFrame>()).AsEnumerable();
                if (a.Length > 0) { var last = a[^1].GetMethod(); b = b.SkipWhile(f => f.GetMethod() != last).Skip(1); }
#if NET8_0_OR_GREATER
                return new System.Diagnostics.StackTrace(a.Concat(b));
#else
                return new System.Diagnostics.StackTrace(x, false);   // no way to join two traces there: the callers of the handler are missing
#endif
            }
            /// what J will return for this exception (exception filters: type test only)
            public static java.lang.Throwable Peek(object e) => e as java.lang.Throwable ?? J0(e);
            static java.lang.Throwable J0(object e) => e switch
            {
                java.lang.Throwable t => t,
                System.Reflection.TargetInvocationException { InnerException: { } ie } => J(ie),
                TypeInitializationException { InnerException: { } ie } => J(ie) is var x && x is java.lang.Error ? x : new java.lang.ExceptionInInitializerError(x),
                NullReferenceException => new java.lang.NullPointerException(),
                InvalidCastException ic => CastError(ic),
                IndexOutOfRangeException => new java.lang.ArrayIndexOutOfBoundsException(),
                ArrayTypeMismatchException => new java.lang.ArrayStoreException(),
                DivideByZeroException => new java.lang.ArithmeticException("/ by zero"),
                OverflowException => new java.lang.NegativeArraySizeException(),
                OutOfMemoryException => new java.lang.OutOfMemoryError(),
                InsufficientExecutionStackException => new java.lang.StackOverflowError(),
                InvalidProgramException ipe => new java.lang.VerifyError(ipe.Message),   // a body the translator could not emit (CloseFailedBody)
                System.Threading.ThreadInterruptedException => new java.lang.InterruptedException(),
                System.Exception x => new java.lang.RuntimeException(x.GetType().FullName + ": " + x.Message, x),
                _ => new java.lang.RuntimeException(e.ToString()),
            };
        }

        // ------------------------------------------------------------------ java.lang.Class (= System.Type)
        public static partial class JClass
        {
            static readonly Dictionary<Type, string> Prim = new()
            {
                [typeof(int)] = "java.lang.Integer", [typeof(long)] = "java.lang.Long", [typeof(bool)] = "java.lang.Boolean", [typeof(double)] = "java.lang.Double",
                [typeof(float)] = "java.lang.Float", [typeof(char)] = "java.lang.Character", [typeof(short)] = "java.lang.Short", [typeof(sbyte)] = "java.lang.Byte",
                [typeof(string)] = "java.lang.String", [typeof(object)] = "java.lang.Object", [typeof(Type)] = "java.lang.Class", [typeof(void)] = "void",
            };
            static string Desc(Type t)
            {
                if (t.IsArray) return "[" + Desc(t.GetElementType()!);
                if (t == typeof(int)) return "I"; if (t == typeof(long)) return "J"; if (t == typeof(bool)) return "Z"; if (t == typeof(double)) return "D";
                if (t == typeof(float)) return "F"; if (t == typeof(char)) return "C"; if (t == typeof(short)) return "S"; if (t == typeof(sbyte)) return "B";
                return "L" + getName(t) + ";";
            }
            public static string getName(Type t)
            {
                if (t.IsArray) return Desc(t);
                if (Refl.PrimName(t) is { } pn) return pn;   // int.class
                if (Prim.TryGetValue(t, out var n)) return n;
                return (t.FullName ?? t.Name).Replace('+', '$');
            }
            public static string getTypeName(Type t) => t.IsArray ? (PrimName(t.GetElementType()!) ?? getTypeName(t.GetElementType()!)) + "[]" : getName(t);
            static string? PrimName(Type t) => Refl.PrimName(t) is { } rp ? rp : t == typeof(int) ? "int" : t == typeof(long) ? "long" : t == typeof(bool) ? "boolean" : t == typeof(double) ? "double"
                : t == typeof(float) ? "float" : t == typeof(char) ? "char" : t == typeof(short) ? "short" : t == typeof(sbyte) ? "byte" : null;
            public static string getSimpleName(Type t)
            {
                if (t.IsArray) { var et = t.GetElementType()!; return (PrimName(et) ?? getSimpleName(et)) + "[]"; }
                var n = getName(t);
                n = n[(n.LastIndexOf('.') + 1)..];
                int d = n.LastIndexOf('$');
                if (d >= 0) { n = n[(d + 1)..]; if (n.Length > 0 && n.All(char.IsAsciiDigit)) return ""; }
                return n;
            }
            public static string? getCanonicalName(Type t)
            {
                if (t.IsArray) return (PrimName(t.GetElementType()!) ?? getCanonicalName(t.GetElementType()!)) is { } c ? c + "[]" : null;
                var n = getName(t);
                int d = n.LastIndexOf('$');
                if (d >= 0 && n[(d + 1)..].All(char.IsAsciiDigit)) return null;
                return n.Replace('$', '.');
            }
            public static string getPackageName(Type t) { var n = getName(t); int i = n.LastIndexOf('.'); return i < 0 ? "" : n[..i]; }
            public static bool isInstance(Type t, object? o) => o is not null && (t == typeof(object) || t.IsInstanceOfType(o));
            public static object? cast(Type t, object? o) => o is null || isInstance(t, o) ? o : throw new java.lang.ClassCastException("Cannot cast " + getName(o.GetType()) + " to " + getName(t));
            public static bool isAssignableFrom(Type t, Type o) => t.IsAssignableFrom(o);
            public static bool isInterface(Type t) => t.IsInterface;
            // (ShimReflect.cs)
            public static bool isPrimitive(Type t) => Refl.IsPrimitiveClass(t);
            public static Type forName(string name) => Refl.forName(name, true);
            public static Type forName(string name, bool initialize, object? loader) => Refl.forName(name, initialize);
            public static int getModifiers(Type t) => Refl.ClassModifiers(t);
            public static java.lang.reflect.Method getMethod(Type t, string name, Type[]? ps) => Refl.getMethod(t, name, ps);
            public static java.lang.reflect.Method getDeclaredMethod(Type t, string name, Type[]? ps) => Refl.getDeclaredMethod(t, name, ps);
            public static java.lang.reflect.Method[] getMethods(Type t) => Refl.getMethods(t);
            public static java.lang.reflect.Method[] getDeclaredMethods(Type t) => Refl.getDeclaredMethods(t);
            public static java.lang.reflect.Constructor getConstructor(Type t, Type[]? ps) => Refl.getConstructor(t, ps);
            public static java.lang.reflect.Constructor getDeclaredConstructor(Type t, Type[]? ps) => Refl.getDeclaredConstructor(t, ps);
            public static java.lang.reflect.Constructor[] getConstructors(Type t) => Refl.getConstructors(t);
            public static java.lang.reflect.Constructor[] getDeclaredConstructors(Type t) => Refl.getDeclaredConstructors(t);
            public static java.lang.reflect.Field getField(Type t, string name) => Refl.getField(t, name);
            public static java.lang.reflect.Field getDeclaredField(Type t, string name) => Refl.getDeclaredField(t, name);
            public static java.lang.reflect.Field[] getFields(Type t) => Refl.getFields(t);
            public static java.lang.reflect.Field[] getDeclaredFields(Type t) => Refl.getDeclaredFields(t);
            public static Type[] getInterfaces(Type t) => t.IsArray || Refl.IsPrimitiveClass(t) ? Array.Empty<Type>() : Refl.HostSig(t) is { } hs ? Generic.ClassSig(hs, t).Itfs.Select(x => x is java.lang.reflect.ParameterizedType p ? (Type)p.getRawType() : (Type)x).ToArray() : t.GetInterfaces().Except(t.BaseType?.GetInterfaces() ?? Array.Empty<Type>()).ToArray();
            public static object? getClassLoader(Type t) => null;
            public static bool isArray(Type t) => t.IsArray;
            public static bool isEnum(Type t) => t.BaseType == typeof(java.lang.Enum);
            public static bool isRecord(Type t) => t.BaseType == typeof(java.lang.Record);
            public static Type? getSuperclass(Type t) => t.IsInterface ? null : t.BaseType;
            public static Type? getComponentType(Type t) => !t.IsArray ? null : t.GetElementType() is var et && et!.IsPrimitive ? Refl.Prims.First(p => p.Value.net == et).Key : et;   // int[] -> int.class
            public static object[]? getEnumConstants(Type t) => isEnum(t) ? TypedArray(java.lang.Enum.ConstantsOf(t), t) : null;
            static object[] TypedArray(System.Collections.IEnumerable src, Type t) { var l = src.Cast<object>().ToList(); var a = (object[])Array.CreateInstance(t, l.Count); for (int i = 0; i < a.Length; i++) a[i] = l[i]; return a; }
            public static string toString(Type t) => (t.IsInterface ? "interface " : Refl.IsPrimitiveClass(t) ? "" : "class ") + getName(t);
            public static int hashCode(Type t) => RuntimeHelpers.GetHashCode(t);
            public static bool equals(Type t, object? o) => ReferenceEquals(t, o);
            public static bool desiredAssertionStatus(Type t) => false;
        }
    }
}
