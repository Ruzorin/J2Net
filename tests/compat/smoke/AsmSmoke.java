// jars: asm-9.9.1 asm-tree-9.9.1
import org.objectweb.asm.*; import org.objectweb.asm.tree.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class AsmSmoke {
    static void p(Object o) { System.out.println(o); }
    static final int V17 = 61;
    public static void main(String[] args) throws Exception {
        var cw = new ClassWriter(ClassWriter.COMPUTE_FRAMES);
        cw.visit(V17, 1, "X", null, "java/lang/Object", null);
        var mv = cw.visitMethod(9, "f", "(I)I", null, null);
        mv.visitCode();
        mv.visitVarInsn(21, 0);
        var l = new Label();
        mv.visitJumpInsn(154, l);
        mv.visitInsn(4);
        mv.visitInsn(172);
        mv.visitLabel(l);
        mv.visitVarInsn(21, 0);
        mv.visitInsn(172);
        mv.visitMaxs(0, 0);
        mv.visitEnd();
        cw.visitEnd();
        byte[] b = cw.toByteArray();
        p(b.length + "," + java.util.Arrays.hashCode(b));
        var cn = new ClassNode();
        new ClassReader(b).accept(cn, 0);
        p(cn.name + cn.methods.get(0).name + cn.methods.get(0).instructions.size());
    }
}
