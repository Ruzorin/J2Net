using Godot;

public partial class JavaLabel : Label
{
    // demo.Greeter is a Java class from libs/greeter.jar
    public override void _Ready() => Text = new demo.Greeter().greet("Godot");
}
