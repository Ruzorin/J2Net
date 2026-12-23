package j2net.conformance;

/** top-level enum used from another class: javac compiles switches on it to $SwitchMap$ synthetic classes */
public enum Shade {
    LIGHT, DARK, NONE;
    public String code() { return name().substring(0, 1); }
}
