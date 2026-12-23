import java.util.*; import java.util.function.*;
public class DefCheck {
    static class L extends AbstractList<String> implements List<String> { public String get(int i) { return "e" + i; } public int size() { return 3; } }
    static class It implements PrimitiveIterator.OfInt { int n = 0; public int nextInt() { return n++; } public boolean hasNext() { return n < 4; } }
    static class Raw implements List<String> {
        public String toString() { return "Raw" + d; }
        final ArrayList<String> d = new ArrayList<>(List.of("a", "b", "c"));
        public int size() { return d.size(); } public boolean isEmpty() { return d.isEmpty(); } public boolean contains(Object o) { return d.contains(o); } public Iterator<String> iterator() { return d.iterator(); }
        public Object[] toArray() { return d.toArray(); } public <T> T[] toArray(T[] a) { return d.toArray(a); } public boolean add(String s) { return d.add(s); } public boolean remove(Object o) { return d.remove(o); }
        public boolean containsAll(Collection<?> c) { return d.containsAll(c); } public boolean addAll(Collection<? extends String> c) { return d.addAll(c); } public boolean addAll(int i, Collection<? extends String> c) { return d.addAll(i, c); }
        public boolean removeAll(Collection<?> c) { return d.removeAll(c); } public boolean retainAll(Collection<?> c) { return d.retainAll(c); } public void clear() { d.clear(); } public String get(int i) { return d.get(i); } public String set(int i, String s) { return d.set(i, s); }
        public void add(int i, String s) { d.add(i, s); } public String remove(int i) { return d.remove(i); } public int indexOf(Object o) { return d.indexOf(o); } public int lastIndexOf(Object o) { return d.lastIndexOf(o); }
        public ListIterator<String> listIterator() { return d.listIterator(); } public ListIterator<String> listIterator(int i) { return d.listIterator(i); } public List<String> subList(int a, int b) { return d.subList(a, b); }
    }
    public static void main(String[] a) {
        SequencedCollection<String> s = new L(); System.out.println(s.reversed()); System.out.println(((List<String>) s).reversed().get(0)); System.out.println(s.getLast());
        SequencedCollection<String> w = new Raw(); System.out.println(w.reversed()); System.out.println(w.reversed().getClass().getSimpleName()); System.out.println(w.removeFirst() + w);
        Iterator<Integer> i = new It(); StringBuilder b = new StringBuilder(); i.forEachRemaining(x -> b.append(x).append(',')); System.out.println(b);
        new It().forEachRemaining((IntConsumer) x -> System.out.print(x + " ")); System.out.println();
    }
}
