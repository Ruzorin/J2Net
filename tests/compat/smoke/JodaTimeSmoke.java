// jars: joda-time-2.10.10
import org.joda.time.*; import org.joda.time.format.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JodaTimeSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(new DateTime(2024, 3, 31, 1, 30, DateTimeZone.forID("Europe/Berlin")).plusHours(1));
        p(Days.daysBetween(new LocalDate(2024, 1, 1), new LocalDate(2024, 12, 31)).getDays() + "" + Period.parse("P1Y2M").normalizedStandard());
        p(DateTimeFormat.forPattern("yyyy-MM-dd EEEE").withLocale(java.util.Locale.US).print(new LocalDate(2024, 2, 29)) + ISODateTimeFormat.dateTime().withZoneUTC().print(0));
    }
}
