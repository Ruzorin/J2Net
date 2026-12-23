package java.lang;
/** Package-private constructors of java.lang classes for the glue in other packages. */
public final class J2NetAccess {
    public static Module unnamedModule(ClassLoader l) { return new Module(l); }
}
