package j2net.patch;
/** Translated classes are all reachable: access checks inside the JDK always pass. */
public final class jdk_internal_reflect_Reflection {
    public static void ensureMemberAccess(Class<?> caller, Class<?> member, Class<?> target, int modifiers) { }
    public static void ensureNativeAccess(Class<?> caller, Class<?> owner, String method, boolean jni) { }
    public static boolean verifyMemberAccess(Class<?> caller, Class<?> member, Class<?> target, int modifiers) { return true; }
    public static boolean verifyPublicMemberAccess(Class<?> member, int modifiers) { return true; }
    public static boolean verifyModuleAccess(Module m, Class<?> member) { return true; }
}
