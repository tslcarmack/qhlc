using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

/// <summary>用原表已核实样本锁定字段宽度、偏移和不同 ID 空间。</summary>
[Trait("TraceId", "TEST-0020")]
public sealed class TemplateTableTests
{
    [Fact]
    public void NpcFieldsSeparateFactionElementSkillsAndItems()
    {
        var rows = NtsTemplates.Default.Npcs;
        Assert.Equal(5999, rows.Count);
        var zhang = rows.Single(n => n.Id == 10001);
        Assert.Equal((1, 1051, 120, 30, 44), (zhang.Kind, zhang.ModelId, zhang.Level, zhang.Constitution, zhang.Energy));
        Assert.Equal((4, 2760, 1), (zhang.Faction, zhang.FactionValue, zhang.Element));
        Assert.Equal((10006, 10008, 10013), (zhang.Skill1, zhang.Skill2, zhang.Skill3));
        Assert.Equal((0, 0, 0, 0, 0, 0), (zhang.ItemRef1, zhang.ItemRef2, zhang.ItemRef3,
            zhang.ItemRef4, zhang.ItemRef5, zhang.ItemRef6));
        Assert.False(zhang.NoCapture);
        var qiao = rows.Single(n => n.Id == 45275);
        Assert.True(qiao.NoCapture && qiao.CanEnhance);
        Assert.Equal((21001, 2, 14038, 3), (qiao.ExtraSkillA, qiao.RebirthStage, qiao.ExtraSkillB, qiao.ExtraSkillBLevel));
        Assert.Equal(3035, rows.Count(n => n.NoCapture));
        Assert.Equal(191, rows.Count(n => n.CanEnhance));
    }

    [Fact]
    public void ItemIconsIgnoreRestrictionBitsAndSpecialValuesStayRaw()
    {
        var rows = NtsTemplates.Default.Items;
        Assert.Equal(8984, rows.Count);
        var item = rows.Single(r => r.Id == 10036);
        Assert.Equal((8, 1013), (item.RestrictionFlags, item.IconId));
        Assert.True(new ItemIconResolver(NtsPaths.ResolveAssetsRoot()).TryDecode(item.IconId, out var image));
        Assert.NotEmpty(image.Rgba);
        var pill = rows.Single(r => r.Id == 25087);
        Assert.Equal((14057, 2, 30), (pill.SkillOrParam, pill.ExtraFlags, pill.MiasmaParam));
        var piece = rows.Single(r => r.Id == 47001);
        Assert.Equal((65, 14169, 65, 41001), (piece.Effect1Code, piece.Effect1Value, piece.Effect2Code, piece.Effect2Value));
        var drug = rows.Single(r => r.Id == 27007);
        Assert.Equal((20, 4, 0), (drug.BuyPrice, drug.SellPrice, drug.UseAction));
        Assert.Contains("補血", drug.Description);
    }

    /// <summary>同图多个出口分开索引；奇数长度、前导空格和满槽文本均不能截错。</summary>
    [Fact]
    public void SceneNamesUseDestinationKeyAndBig5ByteLength()
    {
        var rows = SceneTable.Load(NtsPaths.ResolveAssetsRoot()).ToDictionary(s => (s.AreaId, (int)s.Seq));
        Assert.Equal(7046, rows.Count);
        Assert.Equal("涿郡", rows[(10851, 3)].Name);
        Assert.Equal("盧龍口", rows[(12000, 14)].Name);
        Assert.Equal("端午賽龍舟競技報名處", rows[(12000, 43)].Name);
        Assert.Equal(" 西寧", rows[(31506, 2)].Name);
        Assert.Equal("官府2", rows[(25005, 1)].Name);
        Assert.Equal(5, rows[(25005, 1)].NameByteLength);
        Assert.Equal(24, rows.Values.Count(r => r.NameByteLength % 2 != 0));
    }

    /// <summary>原表的空填充无法区分按长度读取与扫到零；构造带尾部旧字节的短字符串。</summary>
    [Fact]
    public void SceneIgnoresStaleBytesAndRejectsOverflow()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.CreateSubdirectory("data").FullName, "Scene.Dat");
            var blob = new byte[SceneTable.RecordSize * 2];
            blob[0] = 1;
            blob[SceneTable.RecordSize + 3] = 1;
            "AB"u8.CopyTo(blob.AsSpan(SceneTable.RecordSize + 4));
            File.WriteAllBytes(path, blob);
            Assert.Equal("A", Assert.Single(SceneTable.Load(root.FullName)).Name);
            blob[SceneTable.RecordSize + 3] = 21;
            File.WriteAllBytes(path, blob);
            Assert.Throws<InvalidDataException>(() => SceneTable.Load(root.FullName));
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>武器零行零列不是普通编码格；对调行列会使裴元绍的武器消失。</summary>
    [Fact]
    public void WeaponGridPreservesSentinelsAndNpcAxisOrder()
    {
        var grid = WeapBodyTable.Load(NtsPaths.ResolveAssetsRoot());
        for (var i = 0; i < WeapBodyTable.Dim; i++)
        {
            Assert.Equal(0, grid.GetModel(0, i));
            Assert.Equal(0, grid.GetModel(i, 0));
        }
        Assert.Equal(0, grid.GetModel(41, 1));
        Assert.Equal(0, grid.GetModel(1, -1));
        Assert.Equal(1026, grid.GetModel(15, 1));
        Assert.Equal(0, grid.GetModel(1, 15));
        var armed = NtsTemplates.Default.Npcs.Where(n => n.WeaponRow > 0 && n.WeaponColumn > 0).ToArray();
        Assert.Equal(3970, armed.Length);
        Assert.Equal(46150, Assert.Single(armed.Where(n => grid.GetModel(n.WeaponRow, n.WeaponColumn) == 0)).Id);
    }

    /// <summary>用冰封、召唤和特殊事件行区分家族、属性、效果、范围和研习字段。</summary>
    [Fact]
    public void SkillMetadataSeparatesRequirementsFromEffects()
    {
        var rows = SkillTable.Load(NtsPaths.ResolveAssetsRoot()).ToDictionary(s => s.Id);
        Assert.Equal(352, rows.Count);
        var ice = rows[11014];
        Assert.Equal(("冰封", 40, 2, 3, 1), (ice.Name, ice.Mp, ice.AttributeCode, ice.EffectCode, ice.TargetParam));
        Assert.Equal("快速凍結水氣讓敵無法動彈", ice.Description);
        Assert.Equal((16, 1, 10, 11011), (ice.LearnPoints, ice.RankUpPoints, ice.MaxLevel, ice.PrerequisiteSkillId));
        Assert.Equal((5, 0, 20), (rows[14055].Kind, rows[14055].AttributeCode, rows[14055].TargetParam));
        Assert.Equal(6, rows.Values.Count(s => s.Param39 == 245));
        Assert.Equal(79, rows.Values.Count(s => s.Mp == 0));
        Assert.All(rows.Values, s => Assert.Equal((0u, 0, 0), (s.Data27, s.SecondPrerequisiteSkillId, s.Param53)));
        var children = rows.Values.Where(s => s.PrerequisiteSkillId != 0).ToArray();
        Assert.Equal(148, children.Length);
        Assert.All(children, s => Assert.Equal(s.Kind, rows[s.PrerequisiteSkillId].Kind));
        Assert.Equal(10024, rows[10023].PrerequisiteSkillId);
    }
}
