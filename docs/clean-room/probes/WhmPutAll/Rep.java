package rep;
import java.util.*;
public class Rep { public static void main(String[] a) { List<Object> hold = new ArrayList<>();
  for (float lf : new float[]{0.75f, 0.5f, 1f}) for (int c : new int[]{16, 4, 40}) for (int pre = 0; pre < 14; pre += 1) for (int s = 0; s < 60; s += 3) {
    WeakHashMap<Object,Object> m = new WeakHashMap<>(c, lf); for (int i=0;i<pre;i++){ Integer k = 1 + i*16; hold.add(k); m.put(k,i);}
    Map<Object,Object> src = new LinkedHashMap<>(); for (int i=0;i<s;i++){ Integer k=1000+i*7; hold.add(k); src.put(k,i);}
    m.putAll(src);
    System.out.println(lf+" "+c+" "+pre+" "+s+" "+m.keySet().hashCode()+" "+m.keySet().toString().hashCode());
  }}}
