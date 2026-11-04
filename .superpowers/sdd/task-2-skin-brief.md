### Task 2: SkinUiMath（纵向切片 + 拖拽钳制）TDD

**Files:**
- Create: `scenes/ui/SkinUiMath.cs`
- Create: `tests/Qhlc.Core.Tests/SkinUiMathTests.cs`
- Modify: `Qhlc.Game.csproj`（Compile `SkinUiMath.cs`）
- Modify: `tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj`（若需引用 Game 则**避免**——把 `SkinUiMath` 放到可被 Core.Tests 引用的位置）

**Interfaces:**
- Produces:
  - `static class SkinUiMath`
  - `static Rect2I VerticalStripFrame(int textureWidth, int textureHeight, int frameCount, int frameIndex)`
  - `static Vector2 ClampPosition(Vector2 desired, Vector2 windowSize, Vector2 parentSize)`

**放置说明：** 为避免 Game→测试循环引用，将 `SkinUiMath.cs` 放在 `src/Qhlc.Core/Public/SkinUiMath.cs`（纯数学、无 Godot API；用 `int` 返回值元组代替 `Rect2I`/`Vector2`）。若坚持放 `scenes/ui`，则测试放在能引用 Game 的工程——**本期采用 Core 纯数学**，Godot 脚本再包装。

更正后的文件：

- Create: `src/Qhlc.Core/Public/SkinUiMath.cs`
- Create: `tests/Qhlc.Core.Tests/SkinUiMathTests.cs`

- [ ] **Step 1: 写失败测试**

```csharp
using Qhlc.Core.Public;

public class SkinUiMathTests
{
    [Fact]
    [Trait("TraceId", "TEST-0007")]
    public void Vertical_strip_splits_equal_rows()
    {
        var (x, y, w, h) = SkinUiMath.VerticalStripFrame(
            textureWidth: 40, textureHeight: 90, frameCount: 3, frameIndex: 1);
        Assert.Equal(0, x);
        Assert.Equal(30, y);
        Assert.Equal(40, w);
        Assert.Equal(30, h);
    }

    [Fact]
    [Trait("TraceId", "TEST-0007")]
    public void Clamp_keeps_window_inside_parent()
    {
        var (x, y) = SkinUiMath.ClampPosition(
            desiredX: -50, desiredY: 900,
            windowW: 100, windowH: 80,
            parentW: 800, parentH: 600);
        Assert.Equal(0, x);
        Assert.Equal(520, y);
    }
}
```

- [ ] **Step 2: Run 确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter FullyQualifiedName~SkinUiMathTests`  
Expected: FAIL（类型不存在）

- [ ] **Step 3: 实现**

```csharp
namespace Qhlc.Core.Public;

/// <summary>Skin UI pure helpers (vertical btn strips + window clamp).</summary>
public static class SkinUiMath
{
    public static (int X, int Y, int W, int H) VerticalStripFrame(
        int textureWidth, int textureHeight, int frameCount, int frameIndex)
    {
        if (textureWidth <= 0 || textureHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(textureWidth));
        if (frameCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(frameCount));
        frameIndex = Math.Clamp(frameIndex, 0, frameCount - 1);
        var h = textureHeight / frameCount;
        return (0, h * frameIndex, textureWidth, h);
    }

    public static (float X, float Y) ClampPosition(
        float desiredX, float desiredY,
        float windowW, float windowH,
        float parentW, float parentH)
    {
        var maxX = Math.Max(0, parentW - windowW);
        var maxY = Math.Max(0, parentH - windowH);
        return (Math.Clamp(desiredX, 0, maxX), Math.Clamp(desiredY, 0, maxY));
    }
}
```

- [ ] **Step 4: Run 确认通过**

Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/Qhlc.Core/Public/SkinUiMath.cs tests/Qhlc.Core.Tests/SkinUiMathTests.cs
git commit -m "feat(core): SkinUiMath vertical strip and clamp helpers"
```

---


