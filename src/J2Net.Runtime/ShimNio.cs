// java.nio.file and java.nio.charset. A Java Path is a UnixPath: its string
// form is normalized (no repeated or trailing '/'), relative paths resolve against the process working directory (as on the
// JVM). Files operations run on the real file system with
// the JDK's exception types and messages (NoSuchFileException(path), FileAlreadyExistsException, DirectoryNotEmptyException,
// NotDirectoryException). Directory listings come in readdir order, as Java's UnixDirectoryStream.
using System.Text;
using J2Net;

namespace java.nio.charset
{
    public sealed class Charset : java.lang.Comparable
    {
        internal readonly Encoding E; readonly string _name;
        Charset(string name, Encoding e) { _name = name; E = e; }
        public static readonly Charset UTF8 = new("UTF-8", new UTF8Encoding(false)), ISO = new("ISO-8859-1", Encoding.Latin1), ASCII = new("US-ASCII", Encoding.ASCII), UTF16 = new("UTF-16", new UnicodeEncoding(true, true));
        public static Charset defaultCharset() => UTF8;
        public static Charset forName(string n) => n.ToUpperInvariant() switch { "UTF-8" or "UTF8" => UTF8, "ISO-8859-1" or "LATIN1" => ISO, "US-ASCII" or "ASCII" => ASCII, "UTF-16" => UTF16, _ => throw new UnsupportedCharsetException(n) };
        public static bool isSupported(string n) { try { forName(n); return true; } catch (UnsupportedCharsetException) { return false; } }
        public string name() => _name;
        public string displayName() => _name;
        public override string ToString() => _name;
        public string toString() => _name;
        public int compareTo(object? o) => Rt.JString.compareToIgnoreCase(_name, ((Charset)Rt.Nn(o)!)._name);
    }
    public class UnsupportedCharsetException : java.lang.IllegalArgumentException { public UnsupportedCharsetException(string? n) : base(n) { } public string? getCharsetName() => getMessage(); }
    public static class StandardCharsets
    {
        public static readonly Charset UTF_8 = Charset.UTF8, ISO_8859_1 = Charset.ISO, US_ASCII = Charset.ASCII, UTF_16 = Charset.UTF16;
    }
}

namespace java.nio.file.attribute
{
    public interface FileAttribute { string name(); object? value(); }
    public sealed class FileTime : java.lang.Comparable
    {
        readonly long _ms;
        FileTime(long ms) { _ms = ms; }
        public static FileTime fromMillis(long ms) => new(ms);
        public long toMillis() => _ms;
        public int compareTo(object? o) => _ms.CompareTo(((FileTime)Rt.Nn(o)!)._ms);
        public override bool Equals(object? o) => o is FileTime f && f._ms == _ms;
        public override int GetHashCode() => _ms.GetHashCode();
        public override string ToString() => DateTimeOffset.FromUnixTimeMilliseconds(_ms).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFF'Z'").Replace(".Z", "Z");
    }
}

namespace java.nio.file
{
    public interface OpenOption { }
    public interface CopyOption { }
    public sealed class LinkOption : java.lang.Enum, OpenOption, CopyOption
    {
        LinkOption(string n, int o) : base(n, o) { }
        public static readonly LinkOption NOFOLLOW_LINKS = new("NOFOLLOW_LINKS", 0);
        public static LinkOption[] values() => new[] { NOFOLLOW_LINKS };
    }
    public sealed class StandardOpenOption : java.lang.Enum, OpenOption
    {
        StandardOpenOption(string n, int o) : base(n, o) { }
        public static readonly StandardOpenOption READ = new("READ", 0), WRITE = new("WRITE", 1), APPEND = new("APPEND", 2), TRUNCATE_EXISTING = new("TRUNCATE_EXISTING", 3),
            CREATE = new("CREATE", 4), CREATE_NEW = new("CREATE_NEW", 5), DELETE_ON_CLOSE = new("DELETE_ON_CLOSE", 6), SPARSE = new("SPARSE", 7), SYNC = new("SYNC", 8), DSYNC = new("DSYNC", 9);
        public static StandardOpenOption[] values() => new[] { READ, WRITE, APPEND, TRUNCATE_EXISTING, CREATE, CREATE_NEW, DELETE_ON_CLOSE, SPARSE, SYNC, DSYNC };
    }
    public sealed class StandardCopyOption : java.lang.Enum, CopyOption
    {
        StandardCopyOption(string n, int o) : base(n, o) { }
        public static readonly StandardCopyOption REPLACE_EXISTING = new("REPLACE_EXISTING", 0), COPY_ATTRIBUTES = new("COPY_ATTRIBUTES", 1), ATOMIC_MOVE = new("ATOMIC_MOVE", 2);
        public static StandardCopyOption[] values() => new[] { REPLACE_EXISTING, COPY_ATTRIBUTES, ATOMIC_MOVE };
    }

    /// JDK: java.nio.file.FileSystemException message: file [-> other][: reason]
    public class FileSystemException : java.io.IOException
    {
        readonly string? _file, _other, _reason;
        public FileSystemException(string? file) : base((string?)null) { _file = file; }
        public FileSystemException(string? file, string? other, string? reason) : base(reason) { _file = file; _other = other; _reason = reason; }
        public string? getFile() => _file;
        public string? getOtherFile() => _other;
        public string? getReason() => _reason;
        public override string? getMessage()
        {
            if (_file is null && _other is null) return _reason;
            var sb = new StringBuilder();
            if (_file is not null) sb.Append(_file);
            if (_other is not null) sb.Append(" -> ").Append(_other);
            if (_reason is not null) sb.Append(": ").Append(_reason);
            return sb.ToString();
        }
    }
    public class NoSuchFileException : FileSystemException { public NoSuchFileException(string? f) : base(f) { } public NoSuchFileException(string? f, string? o, string? r) : base(f, o, r) { } }
    public class FileAlreadyExistsException : FileSystemException { public FileAlreadyExistsException(string? f) : base(f) { } public FileAlreadyExistsException(string? f, string? o, string? r) : base(f, o, r) { } }
    public class DirectoryNotEmptyException : FileSystemException { public DirectoryNotEmptyException(string? d) : base(d) { } }
    public class NotDirectoryException : FileSystemException { public NotDirectoryException(string? f) : base(f) { } }
    public class AccessDeniedException : FileSystemException { public AccessDeniedException(string? f) : base(f) { } public AccessDeniedException(string? f, string? o, string? r) : base(f, o, r) { } }
    public class InvalidPathException : java.lang.IllegalArgumentException
    {
        public InvalidPathException(string input, string reason) : base(reason + ": " + input) { }
    }

    public interface DirectoryStream : java.lang.Iterable, java.io.Closeable
    {
        public interface Filter { bool accept(object? entry); }
    }

    /// JDK: sun.nio.fs.UnixPath (string-based)
    public sealed class Path : java.lang.Comparable, java.lang.Iterable
    {
        internal readonly string P;   // normalized: no "//", no trailing '/', "" for the empty path
        internal Path(string s) { P = Norm(s); }
        static string Norm(string s)
        {
            if (s.IndexOf('\0') >= 0) throw new InvalidPathException(s, "Nul character not allowed");
            var sb = new StringBuilder(s.Length); char prev = '\0';
            foreach (var c in s) { if (c == '/' && prev == '/') continue; sb.Append(c); prev = c; }
            if (sb.Length > 1 && sb[^1] == '/') sb.Length--;
            return sb.ToString();
        }
        public static Path of(string first, string[] more)
        {
            var sb = new StringBuilder(first ?? throw new java.lang.NullPointerException());
            foreach (var m in more ?? Array.Empty<string>()) if (m.Length > 0) { if (sb.Length > 0) sb.Append('/'); sb.Append(m); }
            return new Path(sb.ToString());
        }
        string[] Names() => P.Length == 0 ? new[] { "" } : P.Split('/', StringSplitOptions.RemoveEmptyEntries);
        public bool isAbsolute() => P.StartsWith('/');
        public Path? getRoot() => isAbsolute() ? new Path("/") : null;
        public Path? getFileName()
        {
            if (P.Length == 0) return this;
            if (P == "/") return null;
            int i = P.LastIndexOf('/'); return i < 0 ? this : new Path(P[(i + 1)..]);
        }
        public Path? getParent()
        {
            int i = P.LastIndexOf('/');
            if (i < 0) return null;
            if (i == 0) return P.Length > 1 ? new Path("/") : null;
            return new Path(P[..i]);
        }
        public int getNameCount() => P == "/" ? 0 : Names().Length;
        public Path getName(int i) { var n = Names(); if (i < 0 || i >= n.Length || P == "/") throw new java.lang.IllegalArgumentException(); return new Path(n[i]); }
        public Path subpath(int a, int b) { var n = Names(); if (a < 0 || b > n.Length || a >= b) throw new java.lang.IllegalArgumentException(); return new Path(string.Join('/', n[a..b])); }
        public bool startsWith(Path o)
        {
            if (o.isAbsolute() != isAbsolute()) return false;
            if (o.P == "/" ) return isAbsolute();
            var a = Names(); var b = o.Names(); if (b.Length > a.Length || o.P.Length == 0 && P.Length != 0) return false;
            for (int i = 0; i < b.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
        public bool startsWith(string o) => startsWith(new Path(o));
        public bool endsWith(Path o)
        {
            if (o.isAbsolute()) return o.P == P;
            var a = Names(); var b = o.Names(); if (b.Length > a.Length) return false;
            if (o.P.Length == 0) return P.Length == 0;
            for (int i = 1; i <= b.Length; i++) if (a[^i] != b[^i]) return false;
            return true;
        }
        public bool endsWith(string o) => endsWith(new Path(o));
        public Path resolve(Path o) => o.isAbsolute() ? o : o.P.Length == 0 ? this : P.Length == 0 ? o : new Path(P == "/" ? "/" + o.P : P + "/" + o.P);
        public Path resolve(string o) => resolve(new Path(o));
        public Path resolveSibling(Path o) => getParent() is { } p ? p.resolve(o) : o;
        public Path resolveSibling(string o) => resolveSibling(new Path(o));
        public Path normalize()
        {
            var st = new List<string>(); bool abs = isAbsolute();
            foreach (var n in P.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                if (n == ".") continue;
                if (n == "..") { if (st.Count > 0 && st[^1] != "..") { st.RemoveAt(st.Count - 1); continue; } if (abs) continue; }
                st.Add(n);
            }
            return new Path((abs ? "/" : "") + string.Join('/', st));
        }
        public Path relativize(Path o)
        {
            if (o.isAbsolute() != isAbsolute()) throw new java.lang.IllegalArgumentException("'other' is different type of Path");
            if (o.P == P) return new Path("");
            var a = P.Length == 0 || P == "/" ? Array.Empty<string>() : P.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var b = o.P.Length == 0 || o.P == "/" ? Array.Empty<string>() : o.P.Split('/', StringSplitOptions.RemoveEmptyEntries);
            int k = 0; while (k < a.Length && k < b.Length && a[k] == b[k]) k++;
            var parts = Enumerable.Repeat("..", a.Length - k).Concat(b.Skip(k));
            return new Path(string.Join('/', parts));
        }
        public Path toAbsolutePath() => isAbsolute() ? this : new Path(Rt.JFiles.Cwd() + (P.Length == 0 ? "" : "/" + P));
        public Path toRealPath(LinkOption[] opts)
        {
            var abs = toAbsolutePath().normalize().P;
            if (!File.Exists(abs) && !Directory.Exists(abs)) throw new NoSuchFileException(P);
            return new Path(abs);
        }
        public java.io.File toFile() => new(P);
        public java.net.URI toUri() => new("file://" + toAbsolutePath().P + (Directory.Exists(Rt.JFiles.Os(this)) ? "/" : ""));
        public object getFileSystem() => FileSystems.getDefault();
        public java.util.Iterator iterator()
        {
            var l = new java.util.ArrayList();
            if (P != "/") foreach (var n in Names()) l.add(new Path(n));
            return l.iterator();
        }
        public int compareTo(object? o) => Rt.JString.compareTo(P, ((Path)Rt.Nn(o)!).P);
        public override bool Equals(object? o) => o is Path p && p.P == P;
        public override int GetHashCode() => Rt.JString.hashCode(P);
        public override string ToString() => P;
        public string toString() => P;
    }

    public static class Paths
    {
        public static Path get(string first, string[] more) => Path.of(first, more);
        public static Path get(java.net.URI uri) => new(uri.getPath() ?? "");
    }

    public sealed class FileSystems
    {
        static readonly FileSystems _d = new();
        public static FileSystems getDefault() => _d;
        public Path getPath(string first, string[] more) => Path.of(first, more);
        public string getSeparator() => "/";
    }

    public static class Files
    {
        static string Os(Path p) => Rt.JFiles.Os(p);
        static bool Has(object?[]? opts, object o) => opts is not null && Array.IndexOf(opts, o) >= 0;
        public static bool exists(Path p, LinkOption[] o) => File.Exists(Os(p)) || Directory.Exists(Os(p));
        public static bool notExists(Path p, LinkOption[] o) => !exists(p, o);
        public static bool isDirectory(Path p, LinkOption[] o) => Directory.Exists(Os(p));
        public static bool isRegularFile(Path p, LinkOption[] o) => File.Exists(Os(p));
        public static bool isReadable(Path p) => exists(p, Array.Empty<LinkOption>());
        public static bool isWritable(Path p) => exists(p, Array.Empty<LinkOption>());
        public static bool isHidden(Path p) => p.getFileName()?.P.StartsWith('.') == true;
        public static bool isSameFile(Path a, Path b) => a.Equals(b) || a.toAbsolutePath().normalize().Equals(b.toAbsolutePath().normalize());
        public static long size(Path p) { var f = new FileInfo(Os(p)); if (f.Exists) return f.Length; if (Directory.Exists(Os(p))) return 4096; throw new NoSuchFileException(p.P); }
        public static Path createDirectory(Path p, java.nio.file.attribute.FileAttribute[] a)
        {
            var s = Os(p);
            if (File.Exists(s) || Directory.Exists(s)) throw new FileAlreadyExistsException(p.P);
            var par = System.IO.Path.GetDirectoryName(s);
            if (par is { Length: > 0 } && !Directory.Exists(par)) throw new NoSuchFileException(p.P);
            Directory.CreateDirectory(s); return p;
        }
        public static Path createDirectories(Path p, java.nio.file.attribute.FileAttribute[] a)
        {
            var s = Os(p);
            if (File.Exists(s)) throw new FileAlreadyExistsException(p.P);
            Directory.CreateDirectory(s); return p;
        }
        public static Path createFile(Path p, java.nio.file.attribute.FileAttribute[] a)
        {
            var s = Os(p);
            if (File.Exists(s) || Directory.Exists(s)) throw new FileAlreadyExistsException(p.P);
            Rt.JFiles.Io(p, () => { using var _ = new FileStream(s, FileMode.CreateNew); });
            return p;
        }
        public static void delete(Path p)
        {
            var s = Os(p);
            if (Directory.Exists(s)) { if (Directory.EnumerateFileSystemEntries(s).Any()) throw new DirectoryNotEmptyException(p.P); Directory.Delete(s); return; }
            if (!File.Exists(s)) throw new NoSuchFileException(p.P);
            File.Delete(s);
        }
        public static bool deleteIfExists(Path p) { if (!exists(p, Array.Empty<LinkOption>())) return false; delete(p); return true; }
        public static sbyte[] readAllBytes(Path p) => Rt.SB(Rt.JFiles.Io(p, () => File.ReadAllBytes(Os(p))))!;
        public static string readString(Path p) => readString(p, java.nio.charset.StandardCharsets.UTF_8);
        public static string readString(Path p, java.nio.charset.Charset cs) => Rt.JFiles.Io(p, () => cs.E.GetString(File.ReadAllBytes(Os(p))));
        public static java.util.List readAllLines(Path p) => readAllLines(p, java.nio.charset.StandardCharsets.UTF_8);
        public static java.util.List readAllLines(Path p, java.nio.charset.Charset cs)
        {
            var r = new java.io.BufferedReader(newBufferedReader(p, cs)); var l = new java.util.ArrayList(); string? x;
            while ((x = r.readLine()) is not null) l.add(x);
            r.close(); return l;
        }
        public static java.util.stream.Stream lines(Path p) => readAllLines(p).stream();
        public static java.util.stream.Stream lines(Path p, java.nio.charset.Charset cs) => readAllLines(p, cs).stream();
        static FileMode Mode(Path p, object?[]? o)
        {
            bool exists = File.Exists(Os(p));
            if (Has(o, StandardOpenOption.CREATE_NEW)) { if (exists || Directory.Exists(Os(p))) throw new FileAlreadyExistsException(p.P); return FileMode.CreateNew; }
            if (o is null || o.Length == 0) return FileMode.Create;
            // without TRUNCATE_EXISTING the bytes behind the written ones stay
            if (Has(o, StandardOpenOption.CREATE)) return Has(o, StandardOpenOption.APPEND) ? FileMode.Append : Has(o, StandardOpenOption.TRUNCATE_EXISTING) ? FileMode.Create : FileMode.OpenOrCreate;
            if (!exists && !Directory.Exists(Os(p))) throw new NoSuchFileException(p.P);
            return Has(o, StandardOpenOption.APPEND) ? FileMode.Append : Has(o, StandardOpenOption.TRUNCATE_EXISTING) ? FileMode.Truncate : FileMode.Open;
        }
        public static Path write(Path p, sbyte[] bytes, OpenOption[] o)
        {
            var m = Mode(p, o);
            Rt.JFiles.Io(p, () => { using var fs = new FileStream(Os(p), m, FileAccess.Write); fs.Write((byte[])(Array)bytes); });
            return p;
        }
        public static Path writeString(Path p, object csq, OpenOption[] o) => writeString(p, csq, java.nio.charset.StandardCharsets.UTF_8, o);
        public static Path writeString(Path p, object csq, java.nio.charset.Charset cs, OpenOption[] o) => write(p, (sbyte[])(Array)cs.E.GetBytes(Rt.Str(Rt.Nn(csq))), o);
        public static Path write(Path p, java.lang.Iterable lines, OpenOption[] o) => write(p, lines, java.nio.charset.StandardCharsets.UTF_8, o);
        public static Path write(Path p, java.lang.Iterable lines, java.nio.charset.Charset cs, OpenOption[] o)
        {
            var sb = new StringBuilder(); var it = lines.iterator();
            while (it.hasNext()) sb.Append(Rt.Str(it.next())).Append(Rt.JSystem.NL);
            return write(p, Rt.SB(cs.E.GetBytes(sb.ToString()))!, o);
        }
        public static java.io.BufferedReader newBufferedReader(Path p) => newBufferedReader(p, java.nio.charset.StandardCharsets.UTF_8);
        public static java.io.BufferedReader newBufferedReader(Path p, java.nio.charset.Charset cs) => new(Rt.JFiles.Io(p, () => new java.io.InputStreamReader(new StreamReader(Os(p), cs.E, false))));
        public static java.io.BufferedWriter newBufferedWriter(Path p, OpenOption[] o) => newBufferedWriter(p, java.nio.charset.StandardCharsets.UTF_8, o);
        public static java.io.BufferedWriter newBufferedWriter(Path p, java.nio.charset.Charset cs, OpenOption[] o)
        {
            var m = Mode(p, o);
            return new(Rt.JFiles.Io(p, () => new java.io.OutputStreamWriter(new StreamWriter(new FileStream(Os(p), m, FileAccess.Write), cs.E))));
        }
        /// the checks shared by copy and move; true = source and target are the same file, nothing to do
        static bool Prepare(Path a, Path b, CopyOption[] o)
        {
            if (!exists(a, Array.Empty<LinkOption>())) throw new NoSuchFileException(a.P);
            if (!exists(b, Array.Empty<LinkOption>())) return false;
            if (isSameFile(a, b)) return true;
            if (!Has(o, StandardCopyOption.REPLACE_EXISTING)) throw new FileAlreadyExistsException(b.P);
            delete(b);   // a folder that is not empty: DirectoryNotEmptyException, nothing deleted
            return false;
        }
        public static Path copy(Path a, Path b, CopyOption[] o)
        {
            if (Prepare(a, b, o)) return b;
            Rt.JFiles.Io(b, () =>
            {
                if (Directory.Exists(Os(a))) Directory.CreateDirectory(Os(b)); else File.Copy(Os(a), Os(b), false);
                if (!Has(o, StandardCopyOption.COPY_ATTRIBUTES)) { if (!Directory.Exists(Os(b))) File.SetLastWriteTimeUtc(Os(b), DateTime.UtcNow); return; }
                File.SetLastWriteTimeUtc(Os(b), File.GetLastWriteTimeUtc(Os(a)));
            });
            return b;
        }
        public static Path move(Path a, Path b, CopyOption[] o)
        {
            bool folder = Directory.Exists(Os(a));
            // an atomic move replaces a file in one step, with or without REPLACE_EXISTING
            if (Has(o, StandardCopyOption.ATOMIC_MOVE) && !folder && !Directory.Exists(Os(b))) { if (!File.Exists(Os(a))) throw new NoSuchFileException(a.P, b.P, null); }
            else if (Prepare(a, b, o)) return b;
            try { if (folder) Directory.Move(Os(a), Os(b)); else File.Move(Os(a), Os(b), true); }
            catch (System.IO.IOException e) when (e is DirectoryNotFoundException or FileNotFoundException) { throw new NoSuchFileException(a.P, b.P, null); }
            catch (UnauthorizedAccessException) { throw new AccessDeniedException(a.P, b.P, null); }
            catch (System.IO.IOException e) { throw new FileSystemException(a.P, b.P, e.Message); }
            return b;
        }
        static IEnumerable<string> Entries(Path dir)
        {
            var s = Os(dir);
            if (File.Exists(s)) throw new NotDirectoryException(dir.P);
            if (!Directory.Exists(s)) throw new NoSuchFileException(dir.P);
            return Directory.EnumerateFileSystemEntries(s);
        }
        static Path Child(Path dir, string os) => dir.resolve(System.IO.Path.GetFileName(os));
        public static java.util.stream.Stream list(Path dir) { var l = new java.util.ArrayList(); foreach (var e in Entries(dir)) l.add(Child(dir, e)); return l.stream(); }
        public static java.util.stream.Stream walk(Path start, FileVisitOption[] o) => walk(start, int.MaxValue, o);
        public static java.util.stream.Stream walk(Path start, int depth, FileVisitOption[] o)
        {
            if (!exists(start, Array.Empty<LinkOption>())) throw new NoSuchFileException(start.P);
            var l = new java.util.ArrayList();
            void W(Path p, int d) { l.add(p); if (d < depth && Directory.Exists(Os(p))) foreach (var e in Directory.EnumerateFileSystemEntries(Os(p))) W(Child(p, e), d + 1); }
            W(start, 0);
            return l.stream();
        }
        public static DirectoryStream newDirectoryStream(Path dir) => new DirStream(dir, Entries(dir).ToList(), null);
        public static DirectoryStream newDirectoryStream(Path dir, string glob) => new DirStream(dir, Entries(dir).ToList(), Glob(glob));
        public static DirectoryStream newDirectoryStream(Path dir, DirectoryStream.Filter f) => new DirStream(dir, Entries(dir).ToList(), p => f.accept(p));
        static Func<Path, bool> Glob(string g)
        {
            var rx = new StringBuilder("^");
            for (int i = 0; i < g.Length; i++)
            {
                char c = g[i];
                if (c == '*') rx.Append("[^/]*"); else if (c == '?') rx.Append("[^/]");
                else if (c == '{') rx.Append("(?:"); else if (c == '}') rx.Append(')'); else if (c == ',') rx.Append('|');
                else rx.Append(System.Text.RegularExpressions.Regex.Escape(c.ToString()));
            }
            var r = new System.Text.RegularExpressions.Regex(rx.Append('$').ToString());
            return p => r.IsMatch(p.getFileName()?.P ?? "");
        }
        sealed class DirStream(Path dir, List<string> entries, Func<Path, bool>? filter) : DirectoryStream
        {
            bool _used, _closed;
            public java.util.Iterator iterator()
            {
                if (_closed) throw new java.lang.IllegalStateException("Directory stream is closed");
                if (_used) throw new java.lang.IllegalStateException("Iterator already obtained");
                _used = true;
                var l = new java.util.ArrayList();
                foreach (var e in entries) { var p = Child(dir, e); if (filter is null || filter(p)) l.add(p); }
                return l.iterator();
            }
            public void close() => _closed = true;
        }
        public static Path setLastModifiedTime(Path p, java.nio.file.attribute.FileTime t)
        {
            if (!exists(p, Array.Empty<LinkOption>())) throw new NoSuchFileException(p.P);
            var u = DateTimeOffset.FromUnixTimeMilliseconds(t.toMillis()).UtcDateTime; if (Directory.Exists(Os(p))) Directory.SetLastWriteTimeUtc(Os(p), u); else File.SetLastWriteTimeUtc(Os(p), u);
            return p;
        }
        public static java.nio.file.attribute.FileTime getLastModifiedTime(Path p, LinkOption[] o)
        {
            if (!exists(p, o)) throw new NoSuchFileException(p.P);
            return java.nio.file.attribute.FileTime.fromMillis(new DateTimeOffset(File.GetLastWriteTimeUtc(Os(p))).ToUnixTimeMilliseconds());
        }
        public static java.io.InputStream newInputStream(Path p, OpenOption[] o) => new java.io.FileInputStream(Rt.JFiles.Io(p, () => new FileStream(Os(p), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)));
        public static java.io.OutputStream newOutputStream(Path p, OpenOption[] o) { var m = Mode(p, o); return new java.io.FileOutputStream(Rt.JFiles.Io(p, () => new FileStream(Os(p), m, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, 1))); }
        public static long copy(java.io.InputStream i, Path b, CopyOption[] o)
        {
            Rt.Nn(i); if (Has(o, StandardCopyOption.REPLACE_EXISTING)) deleteIfExists(b); else if (exists(b, Array.Empty<LinkOption>())) throw new FileAlreadyExistsException(b.P);
            using var f = Rt.JFiles.Io(b, () => new FileStream(Os(b), FileMode.CreateNew, FileAccess.Write)); return i.transferTo(new java.io.FileOutputStream(f));
        }
        public static long copy(Path a, java.io.OutputStream o) { Rt.Nn(o); var i = newInputStream(a, Array.Empty<OpenOption>()); try { return i.transferTo(o); } finally { i.close(); } }
        public static Path createTempDirectory(string? prefix, java.nio.file.attribute.FileAttribute[] a) => Path.of(Directory.CreateTempSubdirectory(prefix).FullName, Array.Empty<string>());
        public static Path createTempFile(string? prefix, string? suffix, java.nio.file.attribute.FileAttribute[] a)
        {
            var f = System.IO.Path.Combine(System.IO.Path.GetTempPath(), (prefix ?? "") + Random.Shared.NextInt64(long.MaxValue) + (suffix ?? ".tmp"));
            File.WriteAllBytes(f, Array.Empty<byte>()); return new Path(f);
        }
    }
    public sealed class FileVisitOption : java.lang.Enum
    {
        FileVisitOption(string n, int o) : base(n, o) { }
        public static readonly FileVisitOption FOLLOW_LINKS = new("FOLLOW_LINKS", 0);
        public static FileVisitOption[] values() => new[] { FOLLOW_LINKS };
    }
}

namespace java.net
{
    public sealed class URI : java.lang.Comparable
    {
        readonly string _s;
        public URI(string s) { _s = s ?? throw new java.lang.NullPointerException(); }
        public static URI create(string s) => new(s);
        public string? getScheme() { int i = _s.IndexOf(':'); return i > 0 ? _s[..i] : null; }
        public string? getPath() { var s = _s; int i = s.IndexOf("://", StringComparison.Ordinal); if (i >= 0) { int j = s.IndexOf('/', i + 3); s = j < 0 ? "" : s[j..]; } else if (getScheme() is { } sc) s = s[(sc.Length + 1)..]; int q = s.IndexOfAny(new[] { '?', '#' }); return q < 0 ? s : s[..q]; }
        public override string ToString() => _s;
        public string toString() => _s;
        public override bool Equals(object? o) => o is URI u && u._s == _s;
        public override int GetHashCode() => Rt.JString.hashCode(_s);
        public int compareTo(object? o) => Rt.JString.compareTo(_s, ((URI)Rt.Nn(o)!)._s);
    }
}

namespace java.io
{
    /// minimal java.io.File (path string + the common queries)
    public class File : java.lang.Comparable
    {
        readonly string _p;
        public File(string p) { _p = new java.nio.file.Path(p ?? throw new java.lang.NullPointerException()).P; }
        public File(string? parent, string child) : this(parent is null ? child : new java.nio.file.Path(parent).resolve(child).P) { }
        public File(File? parent, string child) : this(parent?._p, child) { }
        public static readonly string separator = "/", pathSeparator = ":";
        public static readonly char separatorChar = '/', pathSeparatorChar = ':';
        public string getPath() => _p;
        public string getName() => new java.nio.file.Path(_p).getFileName()?.P ?? "";
        public string? getParent() => new java.nio.file.Path(_p).getParent()?.P;
        public File? getParentFile() => getParent() is { } p ? new File(p) : null;
        public string getAbsolutePath() => new java.nio.file.Path(_p).toAbsolutePath().P;
        public File getAbsoluteFile() => new(getAbsolutePath());
        public bool exists() => System.IO.File.Exists(Rt.JFiles.Os(_p)) || Directory.Exists(Rt.JFiles.Os(_p));
        public bool isDirectory() => Directory.Exists(Rt.JFiles.Os(_p));
        public bool isFile() => System.IO.File.Exists(Rt.JFiles.Os(_p));
        public bool mkdirs() { if (exists()) return false; try { Directory.CreateDirectory(Rt.JFiles.Os(_p)); return true; } catch (Exception) { return false; } }
        public bool mkdir() { if (exists() || getParentFile() is { } p && !p.isDirectory()) return false; Directory.CreateDirectory(Rt.JFiles.Os(_p)); return true; }
        public bool delete() { try { if (isDirectory()) { if (Directory.EnumerateFileSystemEntries(Rt.JFiles.Os(_p)).Any()) return false; Directory.Delete(Rt.JFiles.Os(_p)); return true; } if (isFile()) { System.IO.File.Delete(Rt.JFiles.Os(_p)); return true; } } catch (Exception) { } return false; }
        // Windows never replaces a target. J2NET_TEST_RENAME=windows applies that rule elsewhere, for the tests
        static readonly bool KeepTarget = OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("J2NET_TEST_RENAME") == "windows";
        /// Linux and macOS, like rename(2): an existing file is replaced, a folder only if it is empty and the source is a folder, too.
        /// Windows: false if the target exists, whatever it is
        public bool renameTo(File to)
        {
            string a = Rt.JFiles.Os(_p), b = Rt.JFiles.Os(to._p); bool file = System.IO.File.Exists(a);
            try
            {
                if (!file && !Directory.Exists(a)) return false;
                if (getAbsolutePath() == to.getAbsolutePath()) return true;
                if (KeepTarget)
                {
                    // another spelling of the same name (a.txt, A.txt) is a rename, not an existing target
                    bool respelled = OperatingSystem.IsWindows() && getAbsolutePath().Equals(to.getAbsolutePath(), StringComparison.OrdinalIgnoreCase);
                    if (!respelled && (System.IO.File.Exists(b) || Directory.Exists(b))) return false;
                    if (file) System.IO.File.Move(a, b, false); else Directory.Move(a, b);
                    return true;
                }
                if (file) { if (Directory.Exists(b)) return false; System.IO.File.Move(a, b, true); return true; }
                if (System.IO.File.Exists(b)) return false;
                if (Directory.Exists(b)) { if (Directory.EnumerateFileSystemEntries(b).Any()) return false; Directory.Delete(b); }
                Directory.Move(a, b); return true;
            }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { return false; }
        }
        public long length() => isFile() ? new FileInfo(Rt.JFiles.Os(_p)).Length : 0;
        public string[]? list() => isDirectory() ? Directory.EnumerateFileSystemEntries(Rt.JFiles.Os(_p)).Select(System.IO.Path.GetFileName).Select(x => x!).ToArray() : null;
        public File[]? listFiles() => list()?.Select(n => new File(this, n)).ToArray();
        public java.nio.file.Path toPath() => new(_p);
        public override string ToString() => _p;
        public string toString() => _p;
        public override bool Equals(object? o) => o is File f && f._p == _p;
        public override int GetHashCode() => Rt.JString.hashCode(_p) ^ 1234321;
        public int compareTo(object? o) => Rt.JString.compareTo(_p, ((File)Rt.Nn(o)!)._p);
    }
}

namespace J2Net
{
    public static partial class Rt
    {
        public static class JFiles
        {
            public static string Cwd() => Directory.GetCurrentDirectory().Replace('\\', '/');
            internal static string Os(java.nio.file.Path p) => Os(p.P);
            internal static string Os(string p) => p.Length == 0 ? "." : p;
            public static TextReader OpenText(string name) { var p = new java.nio.file.Path(name); return Io(p, () => (TextReader)new StreamReader(Os(p), new UTF8Encoding(false))); }
            public static TextWriter CreateText(string name, bool append) { var p = new java.nio.file.Path(name); return Io(p, () => (TextWriter)new StreamWriter(Os(p), append, new UTF8Encoding(false))); }
            /// the older java.io classes: FileNotFoundException with the reason in the message
            internal static FileStream OpenOld(string name, Func<FileStream> f)
            {
                Rt.Nn(name); if (Directory.Exists(Os(name))) throw new java.io.FileNotFoundException(name + Reason(5, "Is a directory"));
                try { return f(); }
                catch (FileNotFoundException) { throw new java.io.FileNotFoundException(name + Reason(2, "No such file or directory")); }
                catch (DirectoryNotFoundException) { throw new java.io.FileNotFoundException(name + Reason(3, "No such file or directory")); }
                catch (UnauthorizedAccessException) { throw new java.io.FileNotFoundException(name + Reason(5, "Permission denied")); }
            }
            /// " (reason)": on Windows the system's own text for the error, in the language of the system
            static string Reason(int win32, string unix) => " (" + (OperatingSystem.IsWindows() ? new System.ComponentModel.Win32Exception(win32).Message.TrimEnd('.', '\r', '\n', ' ') : unix) + ")";
            /// .NET IO failures as the JDK's exceptions (UnixException.translateToIOException)
            public static T Io<T>(java.nio.file.Path p, Func<T> f)
            {
                try { return f(); }
                catch (FileNotFoundException) { throw new java.nio.file.NoSuchFileException(p.P); }
                catch (DirectoryNotFoundException) { throw new java.nio.file.NoSuchFileException(p.P); }
                catch (UnauthorizedAccessException) { if (!OperatingSystem.IsWindows() && Directory.Exists(Os(p))) throw new java.nio.file.FileSystemException(p.P, null, "Is a directory");   // Windows: access denied
                    throw new java.nio.file.AccessDeniedException(p.P); }
                catch (System.IO.IOException e) { throw new java.io.IOException(p.P + ": " + e.Message); }
            }
            public static void Io(java.nio.file.Path p, Action f) => Io(p, () => { f(); return 0; });
        }
    }
}
