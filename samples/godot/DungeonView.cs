using System;
using System.IO;
using System.Linq;
using Godot;

/// Draws the cave of demo.Dungeon, a Java class (samples/java/demo/Dungeon.java) that was translated to a .NET dll.
/// "-- --check <file> [picture]" writes the text report of 20 caves to a file (to compare it with the JVM's) and ends.
public partial class DungeonView : Node2D
{
    const int Cell = 16;
    demo.Dungeon _cave = new demo.Dungeon(1, 64, 36);
    long _seed = 1;

    public override void _Ready()
    {
        var a = OS.GetCmdlineUserArgs(); int i = Array.IndexOf(a, "--check");
        if (i < 0) return;
        File.WriteAllText(a[i + 1], demo.Dungeon.reports(20));
        GD.Print($"Godot {Engine.GetVersionInfo()["string"]}, .NET {System.Environment.Version}, runtime dll for {typeof(J2Net.Rt).Assembly.GetCustomAttributes(typeof(System.Runtime.Versioning.TargetFrameworkAttribute), false).Cast<System.Runtime.Versioning.TargetFrameworkAttribute>().First().FrameworkName}");
        Finish(a.Length > i + 2 ? a[i + 2] : null);
    }
    async void Finish(string? picture)
    {
        if (picture is not null)
        {
            for (int k = 0; k < 3; k++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(picture);
        }
        GetTree().Quit();
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false }) { _cave = new demo.Dungeon(++_seed, 64, 36); QueueRedraw(); }   // any key: next cave
    }

    public override void _Draw()
    {
        for (int y = 0; y < _cave.height(); y++)
            for (int x = 0; x < _cave.width(); x++)
            {
                var c = _cave.at(x, y);
                var color = c switch { '#' => new Color("2b2d42"), '*' => new Color("ef8354"), '$' => new Color("ffd166"), 'M' => new Color("d62246"), _ => new Color("8d99ae") };
                DrawRect(new Rect2(x * Cell, y * Cell, Cell - 1, Cell - 1), color);
            }
        DrawString(ThemeDB.FallbackFont, new Vector2(8, _cave.height() * Cell + 22), $"Java library in Godot, seed {_seed}: {_cave.monsterLine()}", fontSize: 14);
    }
}
