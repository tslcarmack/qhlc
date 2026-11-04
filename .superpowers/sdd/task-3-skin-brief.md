### Task 3: SkinWindow + SkinButton 场景与脚本

**Files:**
- Create: `scenes/ui/SkinWindow.cs`
- Create: `scenes/ui/SkinWindow.tscn`
- Create: `scenes/ui/SkinButton.cs`
- Modify: `Qhlc.Game.csproj`

**Interfaces:**
- Consumes: `SkinUiMath`
- Produces:
  - `partial class SkinWindow : Control` — 导出 `TitleBarHeight`、`EnableDrag`、`EnableClose`；信号 `Closed`
  - `partial class SkinButton : Button` — 导出源纹理与 `FrameCount`；`_Ready` 用纵向切片设 StyleBox

- [ ] **Step 1: 实现 SkinWindow.cs（要点）**

```csharp
namespace Qhlc.Game;

public partial class SkinWindow : Control
{
    [Export] public float TitleBarHeight { get; set; } = 28f;
    [Export] public bool EnableDrag { get; set; } = true;
    [Export] public bool EnableClose { get; set; } = true;

    [Signal] public delegate void ClosedEventHandler();

    private bool _dragging;
    private Vector2 _dragOffset;

    public override void _Ready()
    {
        var title = GetNode<Control>("TitleBarHit");
        title.GuiInput += OnTitleGuiInput;
        title.CustomMinimumSize = new Vector2(0, TitleBarHeight);
        // size flags: expand horizontal; fixed height via offset or min size

        var close = GetNodeOrNull<Button>("CloseButton");
        if (close is not null)
        {
            close.Visible = EnableClose;
            close.Pressed += () =>
            {
                Hide();
                EmitSignal(SignalName.Closed);
            };
        }
    }

    private void OnTitleGuiInput(InputEvent e)
    {
        if (!EnableDrag) return;
        if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            if (mb.Pressed)
            {
                _dragging = true;
                _dragOffset = GetGlobalMousePosition() - GlobalPosition;
                MoveToFront();
            }
            else _dragging = false;
        }
        else if (e is InputEventMouseMotion && _dragging)
        {
            var parent = GetParent() as Control;
            var parentSize = parent?.Size ?? GetViewport().GetVisibleRect().Size;
            var desired = GetGlobalMousePosition() - _dragOffset;
            var local = parent is null ? desired : parent.GetGlobalTransformWithCanvas().AffineInverse() * desired;
            // Prefer setting Position in parent space:
            var (cx, cy) = Qhlc.Core.Public.SkinUiMath.ClampPosition(
                local.X, local.Y, Size.X, Size.Y, parentSize.X, parentSize.Y);
            Position = new Vector2(cx, cy);
        }
    }
}
```

（实现时按 Godot 坐标系微调：以父 `Control` 本地坐标为准；TitleBarHit 锚在顶部全宽。）

- [ ] **Step 2: 写 SkinWindow.tscn 节点树**

```
SkinWindow (Control) [script SkinWindow.cs]
  Background (TextureRect) — 全铺
  TitleBarHit (Control) — 顶栏
  CloseButton (Button) — 右上
  Content (Control) — 标题栏以下区域
```

- [ ] **Step 3: 实现 SkinButton.cs**

```csharp
namespace Qhlc.Game;

public partial class SkinButton : Button
{
    [Export] public Texture2D? StripTexture { get; set; }
    [Export] public int FrameCount { get; set; } = 3;

    public override void _Ready()
    {
        if (StripTexture is null || FrameCount <= 0) return;
        var tw = StripTexture.GetWidth();
        var th = StripTexture.GetHeight();
        ApplyStyle(StyleBox.StyleboxNormal, 0, tw, th);
        ApplyStyle(StyleBox.StyleboxHover, Math.Min(1, FrameCount - 1), tw, th);
        ApplyStyle(StyleBox.StyleboxPressed, Math.Min(2, FrameCount - 1), tw, th);
    }

    private void ApplyStyle(StringName styleName, int frame, int tw, int th)
    {
        var (x, y, w, h) = Qhlc.Core.Public.SkinUiMath.VerticalStripFrame(tw, th, FrameCount, frame);
        var atlas = new AtlasTexture { Atlas = StripTexture, Region = new Rect2(x, y, w, h) };
        var box = new StyleBoxTexture { Texture = atlas };
        AddThemeStyleboxOverride(styleName, box);
        CustomMinimumSize = new Vector2(w, h);
    }
}
```

（`StyleboxNormal` 等常量名以实现时 Godot 4 C# API 为准：`"normal"` / `"hover"` / `"pressed"`。）

- [ ] **Step 4: 更新 csproj + 编辑器打开场景无报错**

```xml
<Compile Include="scenes\ui\SkinWindow.cs" />
<Compile Include="scenes\ui\SkinButton.cs" />
```

Run: `dotnet build Qhlc.Game.csproj -c Debug`  
Expected: 0 errors

- [ ] **Step 5: Commit**

```bash
git add scenes/ui/SkinWindow.cs scenes/ui/SkinWindow.tscn scenes/ui/SkinButton.cs Qhlc.Game.csproj
git commit -m "feat(ui): SkinWindow drag/close and SkinButton strip styles"
```

---


