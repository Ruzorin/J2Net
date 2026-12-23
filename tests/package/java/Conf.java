package demo;
import com.google.gson.*; import java.util.*;
public class Conf {
  public record Item(String name, int qty) {}
  public String title = "t"; public List<Integer> nums = List.of(1, 2, 3);
  public static String roundTrip(String json) { return new Gson().toJson(JsonParser.parseString(json)); }
  /** reflective serialisation: needs the Java metadata at run time */
  public static String reflective() { return new GsonBuilder().create().toJson(new Conf()) + new Gson().toJson(new Item("x", 2)); }
  public static int back() { return new Gson().fromJson("{\"title\":\"zz\",\"nums\":[4]}", Conf.class).title.length(); }
}
