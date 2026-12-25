import java.io.*;
import java.util.zip.*;

/** java Restamp.java in.jar out.jar major minor: the same classes with another class file version */
public class Restamp {
    public static void main(String[] a) throws IOException {
        int major = Integer.parseInt(a[2]), minor = Integer.parseInt(a[3]);
        try (var in = new ZipInputStream(new FileInputStream(a[0])); var out = new ZipOutputStream(new FileOutputStream(a[1]))) {
            for (ZipEntry e; (e = in.getNextEntry()) != null; ) {
                byte[] b = in.readAllBytes();
                if (e.getName().endsWith(".class")) { b[4] = (byte) (minor >> 8); b[5] = (byte) minor; b[6] = (byte) (major >> 8); b[7] = (byte) major; }
                out.putNextEntry(new ZipEntry(e.getName())); out.write(b); out.closeEntry();
            }
        }
    }
}
