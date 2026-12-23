using Godot;

namespace Qhlc.Game;

// TFireBall_A and TFireBall_B share the same five paths and arrival gates.
/// <summary>两种火球共用五条飞行曲线和到达时序，图集与爆炎编号由技能入口传入。</summary>
internal abstract class FireballVolleyPlayback(SkillContext cast, string atlas, int burst) : SkillPlayback(cast)
{
    private const double Launch = 0.8;
    private const double Tick = 1.0 / 30;
    private const int Samples = 20, Spacing = 5, Tail = 3;
    private readonly List<(Sprite2D Sprite, Vector2[] Path, int Delay)> _trails = [];

    protected override double Schedule()
    {
        Emit(Cast.Strip(10078) with { X = 5 }, Cast.Caster, 0);
        var texture = Cast.Player.NamedTexture(atlas);
        var from = Cast.Caster + Vector2.Up * 35 * Cast.Scale;
        var to = Cast.Primary + Vector2.Up * 35 * Cast.Scale;
        PlayImpactSound = false;
        for (var i = 0; i < 5; i++)
        {
            // 0x623a60 chooses a control point in absolute 800x600 field coordinates.
            var control = Cast.Field(600 - Random.Shared.Next(3) * 100, Random.Shared.Next(7) * 100);
            if (texture != null)
            {
                var path = new Vector2[Samples];
                for (var j = 0; j < Samples; j++)
                {
                    var t = j / (Samples - 1f);
                    path[j] = from.Lerp(control, t).Lerp(control.Lerp(to, t), t).Round();
                }
                for (var j = 0; j <= Tail; j++)
                {
                    // Both atlases have eight directions across and three animation phases down.
                    var sprite = new Sprite2D
                    {
                        Texture = texture,
                        Hframes = 8,
                        Vframes = 3,
                        Visible = false,
                        Material = Cast.Player.LightMaterial,
                        Scale = Vector2.One * Cast.Scale,
                        Modulate = new Color(1, 1, 1, (Tail + 1 - j) / (Tail + 1f))
                    };
                    Cast.Player.AddChild(sprite);
                    _trails.Add((sprite, path, i * Spacing + j));
                }
            }
            var arrival = Launch + (i * Spacing + Samples - 1) * Tick;
            ImpactSounds.Add(arrival);
            Emit(Cast.Strip(burst) with { X = -16, Y = Random.Shared.Next(40) }, Cast.Primary, arrival);
        }
        return ImpactSounds[0];
    }

    protected override void Update()
    {
        var frame = (int)Math.Floor((Elapsed - Launch) / Tick);
        foreach (var (sprite, path, delay) in _trails)
        {
            var index = frame - delay;
            sprite.Visible = index >= 0 && index < Samples - 1;
            if (!sprite.Visible) continue;
            sprite.Position = path[index];
            var delta = path[index + 1] - path[index];
            var direction = Mathf.PosMod(Mathf.RoundToInt(delta.Angle() / (Mathf.Pi / 4)) + 2, 8);
            sprite.FrameCoords = new Vector2I(direction, index % sprite.Vframes);
        }
        if (Cast.Views.Count == 0) return;
        var last = ImpactSounds.FindLastIndex(t => t <= Elapsed);
        if (last < 0) return;
        var t = (float)Math.Clamp((Elapsed - ImpactSounds[last]) / (Spacing * Tick), 0, 1);
        Cast.Views[0].SkillMotion.Position = Cast.Forward * (5 * Cast.Scale * Mathf.Sin(Mathf.Pi * t));
    }

    internal override void Cleanup()
    {
        foreach (var (sprite, _, _) in _trails)
            if (GodotObject.IsInstanceValid(sprite)) sprite.QueueFree();
        base.Cleanup();
    }
}
