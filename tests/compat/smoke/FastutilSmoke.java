// jars: fastutil-8.5.12
import it.unimi.dsi.fastutil.ints.*; import it.unimi.dsi.fastutil.longs.*; import it.unimi.dsi.fastutil.objects.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class FastutilSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var m = new Int2ObjectOpenHashMap<String>(); for (int i = 0; i < 20; i++) m.put(i * 31, "v" + i); p(m); var l = new IntArrayList(new int[] {5, 1, 3}); l.sort(null); p(l); var s = new LongOpenHashSet(); for (long i = 0; i < 10; i++) s.add(i * i * 1000003); p(s); var r = new Object2IntLinkedOpenHashMap<String>(); r.addTo("a", 5); r.addTo("a", 2); p(r);
    }
}
