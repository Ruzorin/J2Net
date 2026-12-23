/** Interfaces of String and the boxed types, and calls of their methods through reflection. */
import java.util.*;
public class ItfCheck { public static void main(String[] a) throws Exception {
 System.out.println(Arrays.toString(String.class.getInterfaces())); System.out.println(Arrays.toString(Integer.class.getInterfaces()));
 for (Object o : new Object[] { "abc", 5, new StringBuilder("xy"), 2.5 }) for (Class<?> i : o.getClass().getInterfaces()) for (String n : new String[] { "length", "compareTo", "charAt" }) for (var m : i.getMethods()) if (m.getName().equals(n) && !m.isBridge()) { try { System.out.println(i.getSimpleName() + "." + n + " " + (m.getParameterCount() == 0 ? m.invoke(o) : n.equals("charAt") ? m.invoke(o, 1) : m.invoke(o, o))); } catch (Throwable e) { System.out.println(i.getSimpleName() + "." + n + " " + e); } }
}}
