// One probe per commonly used JDK class: "class: observed value". Runs on the JVM and in full JDK mode (j2net run --jdk).
import java.io.*;
import java.math.*;
import java.net.*;
import java.nio.*;
import java.nio.charset.*;
import java.nio.file.*;
import java.nio.file.attribute.*;
import java.security.*;
import java.text.*;
import java.time.*;
import java.time.chrono.*;
import java.time.format.*;
import java.time.temporal.*;
import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.*;
import java.util.concurrent.locks.*;
import java.util.function.*;
import java.util.regex.*;
import java.util.stream.*;
import java.util.zip.*;

public class JdkCheck {
    static int n;
    static void p(String name, Callable<Object> c) {
        n++;
        String r;
        try { Object v = c.call(); r = v instanceof Object[] a ? Arrays.deepToString(a) : String.valueOf(v); } catch (Throwable t) { r = "threw " + t; if (System.getenv("TR") != null) t.printStackTrace(); }
        System.out.println(name + ": " + r);
    }
    static String hex(byte[] b) { return HexFormat.of().formatHex(b); }
    enum E { A, B, C }
    record R(int x, String y) implements Serializable { }
    static class Ser implements Serializable { int a = 3; String s = "hi"; List<Integer> l = new ArrayList<>(List.of(1, 2)); transient int t = 9; public String toString() { return a + s + l + t; } }

    public static void main(String[] x) throws Exception {
        Path tmp = Files.createTempDirectory("jdkcheck");
        // --- java.time
        p("java.time.LocalDate", () -> LocalDate.of(2024, 2, 29).plusYears(1).datesUntil(LocalDate.of(2025, 3, 3)).toList());
        p("java.time.LocalTime", () -> LocalTime.parse("10:15:30").minusNanos(1));
        p("java.time.LocalDateTime", () -> LocalDateTime.of(2024, 12, 31, 23, 59).plusMinutes(2));
        p("java.time.ZonedDateTime", () -> ZonedDateTime.of(2024, 10, 27, 1, 30, 0, 0, ZoneId.of("Europe/Berlin")).plusHours(1).plusHours(1));
        p("java.time.OffsetDateTime", () -> OffsetDateTime.parse("2024-01-01T00:00:00+02:00").withOffsetSameInstant(ZoneOffset.UTC));
        p("java.time.Instant", () -> Instant.parse("2024-01-01T00:00:00Z").plus(1, ChronoUnit.DAYS).toEpochMilli());
        p("java.time.Duration", () -> Duration.ofSeconds(3725, 5000000).dividedBy(7));
        p("java.time.Period", () -> Period.parse("P1Y15M3D").normalized());
        p("java.time.ZoneId", () -> ZoneId.of("Asia/Tokyo").getRules().getOffset(Instant.EPOCH));
        p("java.time.YearMonth", () -> YearMonth.of(2024, 2).lengthOfMonth());
        p("java.time.Clock", () -> Clock.fixed(Instant.EPOCH, ZoneOffset.UTC).millis());
        p("java.time.format.DateTimeFormatter", () -> DateTimeFormatter.ofPattern("EEEE, d MMM uuuu h:mm a zzz", Locale.US).format(ZonedDateTime.of(2024, 7, 4, 15, 5, 0, 0, ZoneId.of("America/New_York"))));
        p("java.time.format.DateTimeFormatterBuilder", () -> new DateTimeFormatterBuilder().appendPattern("dd/MM").parseDefaulting(ChronoField.YEAR, 2020).toFormatter().parse("05/06", LocalDate::from));
        p("java.time.format.DateTimeParseException", () -> LocalDate.parse("2024-02-30"));
        p("java.time.temporal.WeekFields", () -> LocalDate.of(2024, 1, 1).get(WeekFields.of(Locale.US).weekOfYear()));
        p("java.time.temporal.TemporalAdjusters", () -> LocalDate.of(2024, 5, 15).with(TemporalAdjusters.lastInMonth(DayOfWeek.FRIDAY)));
        p("java.time.chrono.JapaneseDate", () -> JapaneseDate.of(2024, 2, 29));
        p("java.time.chrono.ThaiBuddhistDate", () -> ThaiBuddhistDate.from(LocalDate.of(2024, 2, 29)));
        // --- java.text
        p("java.text.SimpleDateFormat", () -> { var f = new SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss.SSSZ EEE", Locale.US); f.setTimeZone(TimeZone.getTimeZone("GMT+3")); return f.format(new Date(1700000000123L)) + f.parse("2024-01-02T03:04:05.006+0000 Tue").getTime(); });
        p("java.text.DecimalFormat", () -> new DecimalFormat("#,##0.00;(#)", DecimalFormatSymbols.getInstance(Locale.US)).format(-1234567.891));
        p("java.text.NumberFormat", () -> NumberFormat.getCurrencyInstance(Locale.US).format(1234.5) + NumberFormat.getPercentInstance(Locale.GERMANY).format(0.25) + NumberFormat.getInstance(Locale.FRANCE).format(1234567.891));
        p("java.text.CompactNumberFormat", () -> NumberFormat.getCompactNumberInstance(Locale.US, NumberFormat.Style.SHORT).format(1234567));
        p("java.text.MessageFormat", () -> MessageFormat.format("{0} has {1,number,integer} items, {2,choice,0#none|1#one|1<many {2}}", "Bob", 1234, 5));
        p("java.text.ChoiceFormat", () -> new ChoiceFormat("0#zero|1#one|2#two").format(1.5));
        p("java.text.Normalizer", () -> Normalizer.normalize("\u00e9\ufb01", Normalizer.Form.NFKD).length());
        p("java.text.Collator", () -> { var l = new ArrayList<>(List.of("z", "\u00e4", "a", "Z", "A")); l.sort(Collator.getInstance(Locale.GERMAN)); return l; });
        p("java.text.BreakIterator", () -> { var b = BreakIterator.getWordInstance(Locale.US); b.setText("Hello, big world."); var s = new StringBuilder(); for (int i = b.first(); i != BreakIterator.DONE; i = b.next()) s.append(i).append(' '); return s; });
        // --- java.util.regex
        p("java.util.regex.Pattern", () -> Pattern.compile("(?<k>\\w++)=(?<v>[^;]*+);?").matcher("a=1;b=2").results().map(m -> m.group(1) + m.group(2)).toList());
        p("java.util.regex.Matcher", () -> Pattern.compile("(a)(b)?").matcher("ab a").replaceAll(m -> "<" + m.group(2) + ">"));
        p("java.util.regex.PatternSyntaxException", () -> Pattern.compile("a(b"));
        // --- java.math
        p("java.math.BigInteger", () -> new BigInteger("123456789012345678901234567890").modPow(BigInteger.valueOf(65537), BigInteger.ONE.shiftLeft(127).subtract(BigInteger.ONE)) + " " + BigInteger.TWO.pow(200).toString(36));
        p("java.math.BigDecimal", () -> new BigDecimal("10").divide(new BigDecimal("3"), 20, RoundingMode.HALF_EVEN).stripTrailingZeros().toPlainString() + new BigDecimal("2").sqrt(MathContext.DECIMAL64));
        // --- java.util
        p("java.util.HashMap", () -> { var m = new HashMap<String, Integer>(); for (int i = 0; i < 40; i++) m.merge("k" + i * 7 % 23, i, Integer::sum); return m; });
        p("java.util.LinkedHashMap", () -> { var m = new LinkedHashMap<Integer, Integer>(16, .75f, true) { protected boolean removeEldestEntry(Map.Entry<Integer, Integer> e) { return size() > 3; } }; for (int i = 0; i < 5; i++) m.put(i, i); m.get(2); return m.reversed(); });
        p("java.util.TreeMap", () -> { var m = new TreeMap<Integer, String>(Comparator.reverseOrder()); for (int i = 0; i < 9; i++) m.put(i, "v" + i); var s = m.subMap(7, true, 3, false); s.remove(5); m.put(4, "x"); return s + "" + m.floorKey(100) + m.descendingMap().firstEntry(); });
        p("java.util.TreeSet", () -> new TreeSet<>(List.of("b", "a", "C")).headSet("b", true));
        p("java.util.ArrayList", () -> { var l = new ArrayList<>(List.of(5, 3, 1)); l.subList(0, 2).clear(); l.addAll(0, List.of(9, 8)); l.sort(null); return l; });
        p("java.util.ConcurrentModificationException", () -> { var l = new ArrayList<>(List.of(1, 2, 3)); for (var i : l) l.remove(i); return l; });
        p("java.util.LinkedList", () -> { var l = new LinkedList<>(List.of(1, 2, 3)); l.addFirst(0); l.removeLastOccurrence(2); return l; });
        p("java.util.ArrayDeque", () -> { var d = new ArrayDeque<Integer>(); for (int i = 0; i < 20; i++) d.offerFirst(i); d.pollLast(); return d; });
        p("java.util.PriorityQueue", () -> { var q = new PriorityQueue<>(List.of(5, 1, 4, 2, 3)); q.poll(); return q; });
        p("java.util.BitSet", () -> { var b = new BitSet(); b.set(1, 70); b.flip(5); return b.cardinality() + " " + b.nextClearBit(1) + b.toLongArray().length; });
        p("java.util.EnumMap", () -> { var m = new EnumMap<E, Integer>(E.class); m.put(E.C, 1); m.put(E.A, 2); return m + "" + EnumSet.complementOf(EnumSet.of(E.B)); });
        p("java.util.IdentityHashMap", () -> { var m = new IdentityHashMap<Object, Integer>(); m.put(new String("a"), 1); m.put(new String("a"), 2); return m.size(); });
        p("java.util.WeakHashMap", () -> { var m = new WeakHashMap<String, Integer>(); for (int i = 0; i < 20; i++) m.put(("w" + i).intern(), i); return m; });
        p("java.util.Collections", () -> { var l = new ArrayList<>(IntStream.range(0, 10).boxed().toList()); Collections.shuffle(l, new Random(42)); Collections.rotate(l, 3); return l + "" + Collections.frequency(l, 3) + Collections.nCopies(2, "z"); });
        p("java.util.Arrays", () -> { int[] a = {5, 2, 9, 1}; Arrays.sort(a); return Arrays.toString(a) + Arrays.binarySearch(a, 5) + Arrays.hashCode(a) + Arrays.asList(1, 2) + Arrays.stream(a).sum(); });
        p("java.util.Optional", () -> Optional.of(3).map(i -> i * 2).filter(i -> i > 5).or(() -> Optional.of(1)));
        p("java.util.StringTokenizer", () -> { var t = new StringTokenizer("a,b;c", ",;", true); return t.countTokens() + t.nextToken() + t.nextToken(); });
        p("java.util.StringJoiner", () -> new StringJoiner(",", "[", "]").add("x").add("y"));
        p("java.util.Scanner", () -> { var s = new Scanner("12 abc 3.5\nline two\n").useLocale(Locale.US); return s.nextInt() + s.next() + s.nextDouble() + s.nextLine() + "|" + s.nextLine() + s.hasNext(); });
        p("java.util.Properties", () -> { var q = new Properties(); q.load(new StringReader("a=1\nb : two\\u0041\n# c\nlong=x\\\n  y\n")); var w = new StringWriter(); q.store(w, null); return new TreeMap<>(q) + "" + w.toString().lines().filter(s -> !s.startsWith("#")).sorted().toList(); });
        p("java.util.Formatter", () -> String.format(Locale.US, "%08.3f|%-6s|%+,d|%x|%e|%b|%c|%5.1f%%|%s", 3.14159, "ab", 1234567, 255, 12345.678, true, 'c', 99.55, new BigDecimal("1.10")));
        p("java.util.Formatter %t", () -> String.format(Locale.US, "%1$tY-%1$tm-%1$td %1$tH:%1$tM %1$tA %1$tB", LocalDateTime.of(2024, 2, 29, 5, 6)));
        p("java.util.Formatter %a", () -> String.format("%a %s", 1.0, String.format(Locale.GERMANY, "%,.2f", 1234.5)));
        p("java.util.Random", () -> new Random(7).ints(5, 0, 100).boxed().toList() + "" + new Random(7).nextGaussian());
        p("java.util.SplittableRandom", () -> new SplittableRandom(5).nextInt(1000) + "," + new SplittableRandom(5).split().nextLong());
        p("java.util.UUID", () -> UUID.nameUUIDFromBytes("x".getBytes()) + "" + UUID.fromString("00000000-0000-0001-0000-000000000002").hashCode());
        p("java.util.Base64", () -> Base64.getEncoder().encodeToString("hello?>".getBytes()) + Base64.getUrlEncoder().withoutPadding().encodeToString("hello?>".getBytes()) + new String(Base64.getMimeDecoder().decode("aGVs\r\nbG8=")));
        p("java.util.HexFormat", () -> HexFormat.ofDelimiter(":").withUpperCase().formatHex(new byte[] {1, (byte) 0xab}));
        p("java.util.Locale", () -> Locale.forLanguageTag("de-CH").getDisplayName(Locale.ENGLISH) + Locale.of("tr", "TR").getDisplayLanguage(Locale.of("tr")));
        p("java.util.Currency", () -> Currency.getInstance("EUR").getSymbol(Locale.FRANCE) + Currency.getInstance(Locale.JAPAN).getDefaultFractionDigits());
        p("java.util.TimeZone", () -> TimeZone.getTimeZone("America/New_York").getOffset(1720000000000L));
        p("java.util.GregorianCalendar", () -> { var c = new GregorianCalendar(2024, Calendar.JANUARY, 31); c.setTimeZone(TimeZone.getTimeZone("UTC")); c.add(Calendar.MONTH, 1); return c.get(Calendar.DAY_OF_MONTH) + "/" + c.get(Calendar.WEEK_OF_YEAR) + c.getActualMaximum(Calendar.DAY_OF_MONTH); });
        p("java.util.Date", () -> { TimeZone.setDefault(TimeZone.getTimeZone("UTC")); return new Date(0) + "" + new Date(5).before(new Date(6)); });
        p("java.util.ListResourceBundle", () -> new ListResourceBundle() { protected Object[][] getContents() { return new Object[][] {{"k", "v"}}; } }.getString("k"));
        p("java.util.IntSummaryStatistics", () -> IntStream.of(1, 2, 3).summaryStatistics());
        p("java.util.Timer", () -> { var l = new CountDownLatch(2); var t = new Timer(true); t.schedule(new TimerTask() { public void run() { l.countDown(); } }, 1, 5); boolean ok = l.await(5, TimeUnit.SECONDS); t.cancel(); return ok; });
        p("java.util.Objects", () -> Objects.hash(1, "a", null) + Objects.requireNonNullElse(null, "d") + Objects.checkFromToIndex(1, 2, 3));
        p("java.util.Objects.checkIndex", () -> Objects.checkIndex(5, 3));
        // --- streams
        p("java.util.stream.Stream", () -> Stream.iterate(1, i -> i * 3).limit(8).filter(i -> i % 2 == 1).sorted(Comparator.reverseOrder()).skip(1).map(String::valueOf).collect(Collectors.joining("/")));
        p("java.util.stream.Collectors", () -> Stream.of("apple", "bob", "cat", "apricot").collect(Collectors.groupingBy(s -> s.charAt(0), TreeMap::new, Collectors.mapping(String::length, Collectors.toList()))));
        p("java.util.stream.IntStream", () -> IntStream.rangeClosed(1, 100).parallel().map(i -> i * i).sum() + " " + IntStream.range(0, 5).mapToObj(i -> "x" + i).toList());
        p("java.util.stream.Stream.gather", () -> Stream.of(1, 2, 3, 4, 5).gather(Gatherers.windowFixed(2)).toList());
        p("java.util.stream.DoubleStream", () -> DoubleStream.of(.1, .2, .3).sum() + "" + DoubleStream.of(1, 2).average());
        // --- concurrency
        p("java.util.concurrent.ConcurrentHashMap", () -> { var m = new ConcurrentHashMap<Integer, Integer>(); for (int i = 0; i < 50; i++) m.merge(i % 17 * 1000, 1, Integer::sum); return m + "" + m.reduceValues(1, Integer::sum) + m.mappingCount(); });
        p("java.util.concurrent.ConcurrentSkipListMap", () -> { var m = new ConcurrentSkipListMap<Integer, String>(); for (int i = 0; i < 30; i++) m.put(i * 13 % 31, "" + i); return m.headMap(9).descendingMap(); });
        p("java.util.concurrent.CopyOnWriteArrayList", () -> { var l = new CopyOnWriteArrayList<>(List.of(1, 2, 3)); for (var i : l) l.add(i * 10); return l; });
        p("java.util.concurrent.ArrayBlockingQueue", () -> { var q = new ArrayBlockingQueue<Integer>(2); return q.offer(1) + "" + q.offer(2) + q.offer(3) + q.poll(1, TimeUnit.MILLISECONDS) + q; });
        p("java.util.concurrent.DelayQueue", () -> new LinkedBlockingDeque<>(List.of(1, 2)).takeLast());
        p("java.util.concurrent.Executors", () -> { try (var e = Executors.newFixedThreadPool(4)) { var fs = new ArrayList<Future<Integer>>(); for (int i = 0; i < 20; i++) { int k = i; fs.add(e.submit(() -> k * k)); } int s = 0; for (var f : fs) s += f.get(); return s; } });
        p("java.util.concurrent.ScheduledThreadPoolExecutor", () -> { var e = Executors.newScheduledThreadPool(1); try { return e.schedule(() -> 5, 3, TimeUnit.MILLISECONDS).get(); } finally { e.shutdownNow(); } });
        p("java.util.concurrent.ForkJoinPool", () -> new ForkJoinPool(3).invoke(new RecursiveTask<Integer>() { protected Integer compute() { return 42; } }));
        p("java.util.concurrent.CompletableFuture", () -> CompletableFuture.supplyAsync(() -> 20).thenCombine(CompletableFuture.supplyAsync(() -> 22), Integer::sum).thenApply(i -> "r" + i).get(5, TimeUnit.SECONDS));
        p("java.util.concurrent.CompletionException", () -> CompletableFuture.supplyAsync(() -> { throw new IllegalStateException("x"); }).join());
        p("java.util.concurrent.CyclicBarrier", () -> { var b = new CyclicBarrier(3); var c = new AtomicInteger(); for (int i = 0; i < 2; i++) new Thread(() -> { try { b.await(); c.incrementAndGet(); b.await(); } catch (Exception e) { } }).start(); b.await(); b.await(); return c.get(); });
        p("java.util.concurrent.Phaser", () -> { var f = new Phaser(1); return f.arrive() + "," + f.getPhase(); });
        p("java.util.concurrent.Semaphore", () -> { var s = new Semaphore(2, true); s.acquire(); return s.tryAcquire() + "" + s.tryAcquire() + s.availablePermits(); });
        p("java.util.concurrent.locks.ReentrantLock", () -> { var l = new ReentrantLock(); var c = l.newCondition(); var d = new int[1]; var t = new Thread(() -> { l.lock(); try { d[0] = 7; c.signalAll(); } finally { l.unlock(); } }); l.lock(); try { t.start(); while (d[0] == 0) c.await(); } finally { l.unlock(); } return d[0]; });
        p("java.util.concurrent.locks.ReentrantReadWriteLock", () -> { var l = new ReentrantReadWriteLock(); l.readLock().lock(); return l.getReadLockCount() + "" + l.writeLock().tryLock(); });
        p("java.util.concurrent.locks.StampedLock", () -> { var l = new StampedLock(); long s = l.tryOptimisticRead(); return l.validate(s); });
        p("java.util.concurrent.atomic.AtomicLong", () -> new AtomicLong(5).accumulateAndGet(3, Math::max) + new AtomicInteger(1).updateAndGet(i -> i + 9));
        p("java.util.concurrent.atomic.LongAdder", () -> { var a = new LongAdder(); IntStream.range(0, 1000).parallel().forEach(i -> a.increment()); return a.sum(); });
        p("java.util.concurrent.atomic.AtomicReferenceFieldUpdater", () -> { var a = new AtomicReferenceArray<>(new String[] {"a", "b"}); return a.compareAndSet(0, "zz", "c") + "" + a; });
        // --- java.net / nio / io / zip / security
        p("java.net.URI", () -> URI.create("http://u@h:80/a/b/../c?q=1#f").normalize().resolve("../d") + URI.create("mailto:x@y").getSchemeSpecificPart());
        p("java.net.URL", () -> URI.create("https://example.com:8443/p?q").toURL().getPort());
        p("java.net.URLEncoder", () -> URLEncoder.encode("a b&\u00fc", StandardCharsets.UTF_8) + URLDecoder.decode("a%20b+c", StandardCharsets.UTF_8));
        p("java.net.InetAddress", () -> InetAddress.getByAddress(new byte[] {127, 0, 0, 1}).isLoopbackAddress());
        p("java.nio.ByteBuffer", () -> { var b = ByteBuffer.allocate(16).order(ByteOrder.LITTLE_ENDIAN); b.putInt(1).putDouble(2.5).flip(); var d = ByteBuffer.allocateDirect(8).putLong(7L); d.flip(); return b.getInt() + "" + b.getDouble() + b + d.getLong(); });
        p("java.nio.charset.Charset", () -> hex("\u00e4\u20ac".getBytes("UTF-16LE")) + hex("\u00e4\u20ac".getBytes("windows-1252")) + new String(new byte[] {(byte) 0xe4}, "ISO-8859-1") + hex("\ud83d\ude00".getBytes(StandardCharsets.UTF_8)));
        p("java.nio.file.Files", () -> { var f = tmp.resolve("a.txt"); Files.writeString(f, "l1\nl2\n"); Files.write(f, List.of("l3"), StandardOpenOption.APPEND); var r = Files.readAllLines(f) + "" + Files.size(f) + Files.exists(tmp.resolve("no")); Files.copy(f, tmp.resolve("b.txt")); try (var s = Files.list(tmp)) { r += s.map(q -> q.getFileName().toString()).sorted().toList(); } return r; });
        p("java.nio.file.NoSuchFileException", () -> { try { return Files.readString(tmp.resolve("zz")); } catch (NoSuchFileException e) { return e.getClass() + e.getFile().substring(tmp.toString().length()); } });
        p("java.nio.file.Path", () -> Path.of("/a/b/../c").normalize() + "" + Path.of("/a").relativize(Path.of("/a/x/y")) + Path.of("x.tar.gz").getFileName());
        p("java.nio.file.attribute.BasicFileAttributes", () -> { var a = Files.readAttributes(tmp, BasicFileAttributes.class); return a.isDirectory() + "" + a.isRegularFile(); });
        p("java.nio.channels.FileChannel", () -> { var f = tmp.resolve("c.bin"); try (var c = java.nio.channels.FileChannel.open(f, StandardOpenOption.CREATE, StandardOpenOption.WRITE, StandardOpenOption.READ)) { c.write(ByteBuffer.wrap(new byte[] {1, 2, 3, 4})); c.position(1); var b = ByteBuffer.allocate(2); c.read(b); return Arrays.toString(b.array()) + c.size(); } });
        p("java.io.File", () -> { var d = new File(tmp.toFile(), "sub"); return d.mkdir() + "" + d.isDirectory() + new File("/x/../y").getName() + d.delete(); });
        p("java.io.BufferedReader", () -> { try (var r = new BufferedReader(new FileReader(tmp.resolve("a.txt").toFile()))) { return r.readLine() + r.lines().toList(); } });
        p("java.io.RandomAccessFile", () -> { try (var r = new RandomAccessFile(tmp.resolve("r").toFile(), "rw")) { r.writeInt(5); r.writeUTF("\u00e9"); r.seek(0); return r.readInt() + r.readUTF() + r.length(); } });
        p("java.io.DataOutputStream", () -> { var b = new ByteArrayOutputStream(); var d = new DataOutputStream(b); d.writeLong(1); d.writeUTF("a\u0000"); return hex(b.toByteArray()); });
        p("java.io.ObjectOutputStream", () -> { var b = new ByteArrayOutputStream(); new ObjectOutputStream(b).writeObject(new Ser()); return new ObjectInputStream(new ByteArrayInputStream(b.toByteArray())).readObject(); });
        p("java.io.ObjectOutputStream(record)", () -> { var b = new ByteArrayOutputStream(); new ObjectOutputStream(b).writeObject(new HashMap<>(Map.of("k", new R(1, "z")))); return b.size() + "" + new ObjectInputStream(new ByteArrayInputStream(b.toByteArray())).readObject(); });
        p("java.io.PrintWriter", () -> { var w = new StringWriter(); new PrintWriter(w, true).printf("%d-%s", 1, "x").println(); return w.toString().length(); });
        p("java.io.PushbackReader", () -> { var r = new PushbackReader(new StringReader("ab")); int c = r.read(); r.unread(c); return (char) r.read() + "" + new StreamTokenizer(new StringReader("12 x")).nextToken(); });
        p("java.util.zip.CRC32", () -> { var c = new CRC32(); c.update("hello".getBytes()); var a = new Adler32(); a.update("hello".getBytes()); return c.getValue() + "," + a.getValue(); });
        p("java.util.zip.GZIPOutputStream", () -> { var b = new ByteArrayOutputStream(); try (var g = new GZIPOutputStream(b)) { g.write("aaaaaaaaaaaaaaaaaaaaaaaaaaaaa".getBytes()); } return new String(new GZIPInputStream(new ByteArrayInputStream(b.toByteArray())).readAllBytes()); });
        p("java.util.zip.ZipOutputStream", () -> { var f = tmp.resolve("z.zip"); try (var z = new ZipOutputStream(Files.newOutputStream(f))) { z.putNextEntry(new ZipEntry("e.txt")); z.write("zip!".getBytes()); z.closeEntry(); } try (var z = new ZipFile(f.toFile())) { return z.size() + new String(z.getInputStream(z.getEntry("e.txt")).readAllBytes()); } });
        p("java.security.MessageDigest", () -> hex(MessageDigest.getInstance("SHA-256").digest("abc".getBytes())) + hex(MessageDigest.getInstance("MD5").digest(new byte[0])));
        p("java.security.SecureRandom", () -> new SecureRandom().generateSeed(4).length);
        p("javax.crypto.Mac", () -> { var m = javax.crypto.Mac.getInstance("HmacSHA1"); m.init(new javax.crypto.spec.SecretKeySpec("k".getBytes(), "HmacSHA1")); return hex(m.doFinal("d".getBytes())); });
        p("javax.crypto.Cipher", () -> { var c = javax.crypto.Cipher.getInstance("AES/CBC/PKCS5Padding"); c.init(1, new javax.crypto.spec.SecretKeySpec(new byte[16], "AES"), new javax.crypto.spec.IvParameterSpec(new byte[16])); return hex(c.doFinal("hello".getBytes())); });
        p("java.util.logging.Logger", () -> { var l = java.util.logging.Logger.getLogger("t"); l.setUseParentHandlers(false); var s = new ArrayList<String>(); l.addHandler(new java.util.logging.Handler() { public void publish(java.util.logging.LogRecord r) { s.add(r.getLevel() + r.getMessage()); } public void flush() { } public void close() { } }); l.info("m"); l.fine("no"); return s; });
        p("javax.xml.parsers.DocumentBuilder", () -> javax.xml.parsers.DocumentBuilderFactory.newInstance().newDocumentBuilder().parse(new ByteArrayInputStream("<a b='1'><c>t</c></a>".getBytes())).getDocumentElement().getElementsByTagName("c").item(0).getTextContent());
        p("java.lang.StrictMath", () -> StrictMath.sin(1) + "" + StrictMath.pow(1.1, 10.5) + StrictMath.cbrt(2));
        p("java.lang.Character", () -> Character.getName('A') + Character.isLetter('\u00df') + Character.getNumericValue('\u0665') + Character.UnicodeBlock.of('\u0416') + Character.getType('$'));
        p("java.lang.reflect.Proxy", () -> ((Supplier<?>) java.lang.reflect.Proxy.newProxyInstance(JdkCheck.class.getClassLoader(), new Class<?>[] {Supplier.class}, (o, m, a) -> m.getName())).get());
        p("java.lang.ProcessBuilder", () -> new String(new ProcessBuilder("echo", "hi").start().getInputStream().readAllBytes()));
        try (var s = Files.walk(tmp)) { s.sorted(Comparator.reverseOrder()).forEach(q -> q.toFile().delete()); }
        System.out.println(n + " probes");
        System.exit(0);
    }
}
