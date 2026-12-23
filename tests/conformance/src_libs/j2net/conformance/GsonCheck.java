package j2net.conformance;

import java.io.*;
import java.lang.reflect.Type;
import java.math.*;
import java.util.*;
import com.google.gson.*;
import com.google.gson.reflect.TypeToken;
import com.google.gson.stream.*;

/** Library jar test (Gson 2.13.2 translated as a library assembly via --lib, plus the reflection/generics shim):
 *  tree model, reflective (de)serialization of application classes and records, TypeToken generics, builder options, streaming. */
public class GsonCheck {
    static class Item { String name; int count; double weight; boolean rare; Long big; List<String> tags = new ArrayList<>(); transient int skip = 7; Item() {} Item(String n, int c) { name = n; count = c; weight = c * 1.5; } }
    static class Bag { String owner; List<Item> items = new ArrayList<>(); Map<String, Integer> totals = new LinkedHashMap<>(); int[] slots = {1, 2}; Item best; Kind kind = Kind.RARE; }
    enum Kind { COMMON, RARE }
    record Pt(int x, int y, String label) {}
    static class Holder<T> { T value; List<T> list; }

    public static String run() {
        StringBuilder sb = new StringBuilder();
        JsonObject o = null, o2 = null; Gson g = new Gson(); Bag bag = null;
        // tree model
        try {
        o = JsonParser.parseString("{\"a\":1,\"b\":[true,null,2.50,\"s\"],\"c\":{\"d\":-3e2},\"big\":12345678901234567890}").getAsJsonObject();
        sb.append("tree ").append(o).append(' ').append(o.size()).append(' ').append(o.has("c")).append(' ').append(o.keySet()).append('\n');
        sb.append("prims ").append(o.get("a").getAsInt()).append(' ').append(o.getAsJsonArray("b").get(2).getAsDouble()).append(' ')
          .append(o.getAsJsonObject("c").get("d").getAsLong()).append(' ').append(o.get("big").getAsBigDecimal()).append(' ').append(o.get("big").getAsString()).append('\n');
        JsonArray arr = new JsonArray(); arr.add(1); arr.add("x"); arr.add(new JsonPrimitive(true)); arr.add(JsonNull.INSTANCE); arr.add(2.0);
        o2 = new JsonObject(); o2.add("arr", arr); o2.addProperty("n", 42); o2.addProperty("s", "q\"<>&"); o2.addProperty("f", false); o2.addProperty("d", 0.1 + 0.2);
        sb.append("built ").append(o2).append(' ').append(o2.deepCopy().equals(o2)).append(' ').append(o2.hashCode() == o2.deepCopy().hashCode()).append('\n');
        o2.remove("f"); arr.set(0, new JsonPrimitive(9)); arr.remove(3);
        sb.append("mut ").append(o2).append(' ').append(arr.size()).append(' ').append(new JsonPrimitive(1).equals(new JsonPrimitive(1L))).append(' ').append(new JsonPrimitive(1.0).equals(new JsonPrimitive(1))).append('\n');
        for (Map.Entry<String, JsonElement> e : o.entrySet()) sb.append(e.getKey()).append(':').append(e.getValue().isJsonPrimitive() ? "P" : e.getValue().isJsonArray() ? "A" : "O").append(' ');
        sb.append('\n');
        } catch (Throwable t) { sb.append("SECTION tree FAILED ").append(t).append('\n'); }
        // reflective
        try {
        bag = new Bag(); bag.owner = "Batu"; bag.items.add(new Item("sword", 1)); bag.items.add(new Item("ore", 64)); bag.items.get(1).tags.add("shiny"); bag.items.get(1).big = 1L << 40;
        bag.totals.put("ore", 64); bag.totals.put("sword", 1); bag.best = bag.items.get(0);
        String js = g.toJson(bag);
        sb.append("toJson ").append(js).append('\n');
        Bag back = g.fromJson(js, Bag.class);
        sb.append("fromJson ").append(back.owner).append(' ').append(back.items.size()).append(' ').append(back.items.get(1).tags).append(' ').append(back.items.get(1).big)
          .append(' ').append(back.totals).append(' ').append(back.totals.getClass().getSimpleName()).append(' ').append(Arrays.toString(back.slots)).append(' ').append(back.kind).append(' ').append(back.items.get(0).skip).append('\n');
        Gson pretty = new GsonBuilder().setPrettyPrinting().serializeNulls().disableHtmlEscaping().create();
        Item it = new Item("<b>", 2); it.tags = null;
        sb.append("pretty ").append(pretty.toJson(it)).append('\n');
        sb.append("escaped ").append(g.toJson(it)).append('\n');
        Gson upper = new GsonBuilder().setFieldNamingPolicy(FieldNamingPolicy.UPPER_CAMEL_CASE).create();
        sb.append("upper ").append(upper.toJson(new Item("a", 3))).append('\n');
        } catch (Throwable t) { sb.append("SECTION reflective FAILED ").append(t).append('\n'); }
        // generics through TypeToken
        try {
        Type lt = new TypeToken<List<Item>>() {}.getType();
        sb.append("token ").append(lt).append(' ').append(new TypeToken<Map<String, List<Integer>>>() {}.getType()).append('\n');
        List<Item> items = g.fromJson("[{\"name\":\"a\",\"count\":2},{\"name\":\"b\",\"count\":3,\"tags\":[\"t\"]}]", lt);
        sb.append("list ").append(items.size()).append(' ').append(items.get(1).name).append(items.get(1).count).append(items.get(1).tags).append(' ').append(items.getClass().getSimpleName()).append('\n');
        Map<String, List<Integer>> m = g.fromJson("{\"k\":[1,2,3],\"z\":[]}", new TypeToken<Map<String, List<Integer>>>() {}.getType());
        sb.append("map ").append(m).append(' ').append(m.getClass().getSimpleName()).append('\n');
        Holder<Pt> h = g.fromJson("{\"value\":{\"x\":1,\"y\":2,\"label\":\"p\"},\"list\":[{\"x\":3,\"y\":4,\"label\":null}]}", new TypeToken<Holder<Pt>>() {}.getType());
        sb.append("record ").append(h.value).append(' ').append(h.list).append(' ').append(g.toJson(new Pt(5, 6, "q"))).append('\n');
        Map<String, Object> raw = g.fromJson("{\"i\":1,\"f\":1.5,\"s\":\"x\",\"l\":[1,{\"a\":null}],\"n\":null}", new TypeToken<Map<String, Object>>() {}.getType());
        sb.append("objects ").append(raw).append(' ').append(raw.get("i").getClass().getSimpleName()).append('\n');
        JsonElement tree = g.toJsonTree(bag);
        sb.append("toJsonTree ").append(tree.getAsJsonObject().get("items").getAsJsonArray().size()).append(' ').append(g.fromJson(tree, Bag.class).owner).append('\n');
        StringWriter sw = new StringWriter(); g.toJson(o2, sw); StringBuilder ab = new StringBuilder(); g.toJson(List.of(1, 2), ab);
        sb.append("appendable ").append(sw).append(' ').append(ab).append('\n');
        } catch (Throwable t) { sb.append("SECTION generics FAILED ").append(t).append('\n'); }
        // streaming
        try {
        try (JsonReader r = new JsonReader(new StringReader("{\"a\": [1, 2.5, \"x\", true, null], \"b\": {}}"))) {
            r.beginObject();
            while (r.hasNext()) {
                String n = r.nextName(); sb.append(n).append('=');
                if (r.peek() == JsonToken.BEGIN_ARRAY) { r.beginArray(); while (r.hasNext()) { JsonToken t = r.peek(); sb.append(t).append(','); r.skipValue(); } r.endArray(); }
                else r.skipValue();
                sb.append(' ');
            }
            r.endObject();
        } catch (IOException e) { sb.append("IOE ").append(e); }
        sb.append('\n');
        StringWriter w2 = new StringWriter();
        try (JsonWriter w = new JsonWriter(w2)) { w.setIndent("  "); w.beginObject().name("x").value(1.25).name("y").nullValue().name("z").beginArray().value("a").value(false).value(7L).endArray().endObject(); }
        catch (IOException e) { sb.append("IOE"); }
        sb.append("writer ").append(w2).append('\n');
        } catch (Throwable t) { sb.append("SECTION streaming FAILED ").append(t).append('\n'); }
        // errors
        try {
        try { JsonParser.parseString("{\"a\":"); } catch (JsonParseException e) { sb.append("err1 ").append(e.getClass().getSimpleName()).append(' ').append(e.getMessage()).append('\n'); }
        try { g.fromJson("{\"count\":\"x\"}", Item.class); } catch (JsonParseException e) { sb.append("err2 ").append(e.getClass().getSimpleName()).append(' ').append(e.getMessage()).append('\n'); }
        try { o.get("b").getAsInt(); } catch (IllegalStateException e) { sb.append("err3 ").append(e.getMessage()).append('\n'); }
        sb.append("lenient ").append(new GsonBuilder().setStrictness(Strictness.LENIENT).create().fromJson("{a:1,'b':'c'}", JsonObject.class)).append('\n');
        } catch (Throwable t) { sb.append("SECTION errors FAILED ").append(t).append('\n'); }
        // numbers
        try {
        BigDecimal bd = new BigDecimal("123.4500"); BigInteger bi = new BigInteger("-98765432109876543210");
        sb.append("big ").append(bd).append(' ').append(bd.stripTrailingZeros()).append(' ').append(bd.scale()).append(' ').append(bd.hashCode()).append(' ').append(bi).append(' ').append(bi.hashCode())
          .append(' ').append(new BigDecimal("1E+3")).append(' ').append(new BigDecimal("0.000000123")).append(' ').append(new BigDecimal(0.1)).append(' ').append(bd.compareTo(new BigDecimal("123.45"))).append(' ').append(bd.equals(new BigDecimal("123.45"))).append('\n');
        JsonPrimitive lazy = g.fromJson("3.000", JsonPrimitive.class);
        sb.append("lazy ").append(lazy.getAsNumber()).append(' ').append(lazy.getAsInt()).append(' ').append(lazy.getAsNumber() instanceof Number).append(' ').append(lazy.getAsNumber().getClass().getSimpleName()).append('\n');
        } catch (Throwable t) { sb.append("SECTION numbers FAILED ").append(t).append('\n'); }
        return sb.toString();
    }
    public static void main(String[] a) { System.out.print(run()); }
}
