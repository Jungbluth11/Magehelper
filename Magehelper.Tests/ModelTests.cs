using System.Collections.ObjectModel;
using Magehelper.Models;
using NUnit.Framework;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class ModelTests
{
    [SetUp]
    public void SetUp()
    {
        Core.Instance.ResetTool();
        Core.Instance.SettingsPath = Path.Combine(AppContext.BaseDirectory, "BaseSettings");
    }

    [TearDown]
    public void TearDown()
    {
        Core.Instance.ResetTool();
    }

    [TestCase(0, "0 KR")]
    [TestCase(99, "99 KR")]
    [TestCase(100, "1 SR")]
    [TestCase(28799, "287 SR")]
    [TestCase(28800, "1 Tage")]
    [TestCase(57600, "2 Tage")]
    public void TimerDurationStringUsesLargestApplicableUnit(int duration, string expected)
    {
        Timer timer = new() { Duration = duration };

        Assert.That(timer.DurationString, Is.EqualTo(expected));
    }

    [Test]
    public void TimerCountdownRemovesExpiredTimer()
    {
        Timers timers = new();
        Timer first = timers.Add("First", 10);
        Timer second = timers.Add("Second", 20);

        timers.CountDown(first.Guid, 4);

        Assert.That(timers[first.Guid].Duration, Is.EqualTo(6));

        timers.CountDown(first.Guid, 6);

        Assert.That(timers, Is.EqualTo(new[] {second}));
        Assert.That(Core.Instance.FileChanged, Is.True);
    }

    [Test]
    public void TimerRemovalUsesGuid()
    {
        Timers timers = new();
        Timer first = timers.Add("Same", 10, "first");
        Timer second = timers.Add("Same", 20, "second");

        timers.Remove(first.Guid);

        Assert.That(timers[0], Is.EqualTo(second));

        timers.RemoveAll();

        Assert.That(timers, Is.Empty);
    }

    [TestCase(ArtifactType.Single, 1, 1, null)]
    [TestCase(ArtifactType.Rechargeable, 2, 5, null)]
    [TestCase(ArtifactType.Semipermanent, null, null, ArtifactInterval.Week)]
    [TestCase(ArtifactType.Permanent, null, null, null)]
    public void ArtifactCreationUsesTypeSpecificFields(ArtifactType type, int? charges, int? maximum, ArtifactInterval? interval)
    {
        Artifacts artifacts = new();
        Artifact artifact = artifacts.CreateArtifact("Amulet", "Description", type, 2, 5, ArtifactInterval.Week);

        Assert.That(artifact.Type, Is.EqualTo(type));
        Assert.That(artifact.CurrentCharges, Is.EqualTo(charges));
        Assert.That(artifact.MaxCharges, Is.EqualTo(maximum));
        Assert.That(artifact.Interval, Is.EqualTo(interval));
        Assert.That(Guid.TryParse(artifact.Guid, out _), Is.True);
        Assert.That(artifacts[artifact.Guid], Is.EqualTo(artifact));
    }

    [Test]
    public void RechargeRestoresMaximumCharges()
    {
        Artifacts artifacts = new();
        Artifact artifact = artifacts.CreateArtifact("Amulet", "", ArtifactType.Rechargeable, 3, 5);

        artifacts.ActivateArtifact(artifact.Guid);

        Assert.That(artifacts[artifact.Guid].CurrentCharges, Is.EqualTo(2));

        artifacts.RechargeArtifact(artifact.Guid);

        Assert.That(artifacts[artifact.Guid].CurrentCharges, Is.EqualTo(5));

        artifacts.DeleteArtifact(artifact.Guid);

        Assert.That(artifacts, Is.Empty);
    }

    [Test]
    public void FlameSwordAllocationsReplaceExistingPointsAndReset()
    {
        FlameSword sword = new() { PointsTotal = 20 };

        sword.ModifyAttack(4);
        sword.ModifyParry(5);
        sword.ModifyGs(2);
        sword.ModifyTp(6);

        Assert.That(sword.Attack, Is.EqualTo(new[] {16, 4}));
        Assert.That(sword.Parry, Is.EqualTo(new[] {5, 5}));
        Assert.That(sword.Gs, Is.EqualTo(new[] {4, 2}));
        Assert.That(sword.Tp, Is.EqualTo(new[] {7, 6}));
        Assert.That(sword.PointsRemain, Is.EqualTo(3));

        sword.ModifyAttack(1);

        Assert.That(sword.PointsRemain, Is.EqualTo(6));

        sword.ResetTool();

        Assert.That(sword.PointsRemain, Is.Zero);
        Assert.That(sword.Attack, Is.EqualTo(new[] {12, 0}));
        Assert.That(sword.Parry, Is.EqualTo(new[] {3, 0}));
        Assert.That(sword.Gs, Is.EqualTo(new[] {3, 0}));
        Assert.That(sword.Tp, Is.EqualTo(new[] {4, 0}));
    }

    [Test]
    public void SpellStorageTracksCostsIndependently()
    {
        SpellStorage storage = new();
        storage.EnableStorage([10, 20]);
        StoragedSpell first = storage.AddSpell("First", "", "A", 4, null, 0);
        StoragedSpell second = storage.AddSpell("Second", "", "B", 7, 3, 1);
        storage.AddSpell("Third", "", "A", 3, null, 0);

        Assert.That(storage.PointsUsed, Is.EqualTo(new[] {7, 7}));
        Assert.That(storage.PointsRemain, Is.EqualTo(new[] {3, 13}));

        storage.RemoveSpell(first.Guid);

        Assert.That(storage.Spells, Does.Contain(second));
        Assert.That(storage.PointsUsed, Is.EqualTo(new[] {3, 7}));
        Assert.That(storage.PointsRemain, Is.EqualTo(new[] {7, 13}));
    }

    [Test]
    public void SpellStorageRejectsSpellsBeforeEnabling()
    {
        SpellStorage storage = new();

        Assert.That(() => storage.AddSpell("Spell", "", "A", 3, null, 0), Throws.Exception);
        Assert.That(storage.Spells, Is.Empty);
    }

    [TestCase(null, "Spell")]
    [TestCase(0, "Spell (0 ZfP)")]
    [TestCase(8, "Spell (8 ZfP)")]
    public void StoredSpellDisplayIncludesKnownRemainingPoints(int? points, string expected)
    {
        StoragedSpell spell = new("id", "Spell", "", "A", 3, points, 0);

        Assert.That(spell.DisplayText, Is.EqualTo(expected));
    }

    [TestCase(CrystalBallMaterial.Glass, 4)]
    [TestCase(CrystalBallMaterial.ArtificialCrystal, 6)]
    [TestCase(CrystalBallMaterial.NaturalCrystal, 7)]
    public void CrystalBallCapacityDependsOnMaterial(CrystalBallMaterial material, int maximum)
    {
        CrystalBall ball = new() { Material = material };

        Assert.That(ball.MaxSpells, Is.EqualTo(maximum));

        ArtifactSpell spell = ball.AddSpell("Bilderspiel", variant: null);

        Assert.That(ball.SpellsRemain, Is.EqualTo(maximum - 1));
        Assert.That(spell.IsNew, Is.True);
        Assert.That(() => ball.AddSpell("Bilderspiel", variant: null), Throws.TypeOf<InvalidOperationException>());
        Assert.That(ball.BoundSpells, Has.Count.EqualTo(1));

        ball.RemoveSpell(spell.Guid);

        Assert.That(ball.SpellsRemain, Is.EqualTo(maximum));

        ball.HasApport = true;

        Assert.That(ball.SpellsRemain, Is.Zero);
    }

    [TestCase(1, 2, 2.0, 6)]
    [TestCase(2, 3, 1.0, 9)]
    [TestCase(3, 4, 0.5, 12)]
    public void GlyphReductionChangesComplexitySizeAndCost(int level, int complexity, double size, int cost)
    {
        ArcaneGlyphs glyphs = new() { Rkw = 8 };
        AdditionalGlyph[] additionalGlyphs = [new("Zusatzzeichen Verkleinerung", level.ToString())];

        Assert.That(glyphs.Calculate("Leuchtendes Zeichen", additionalGlyphs), Is.EqualTo((complexity, size, cost, (int?) 4)));
    }

    [TestCase(1, 30)]
    [TestCase(2, 90)]
    [TestCase(3, null)]
    public void GlyphSealSetsDuration(int level, int? duration)
    {
        ArcaneGlyphs glyphs = new();
        AdditionalGlyph[] additionalGlyphs = [new("Zusatzzeichen Satinavs Siegel", level.ToString())];

        Assert.That(glyphs.Calculate("Leuchtendes Zeichen", additionalGlyphs).duration, Is.EqualTo(duration));
    }

    [Test]
    public void GlyphReactivationRestoresOriginalDuration()
    {
        ArcaneGlyphs glyphs = new();
        ArcaneGlyph glyph = glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, 10, 10);

        Assert.That(glyphs.DecreaseDuration(glyph.Guid, 3), Is.EqualTo(7));
        Assert.That(glyphs[glyph.Guid].RemainingDuration, Is.EqualTo(7));

        glyphs.Reactivate(glyph.Guid);

        Assert.That(glyphs[glyph.Guid].RemainingDuration, Is.EqualTo(10));

        glyphs.Remove(glyph.Guid);

        Assert.That(glyphs, Is.Empty);
    }

    [Test]
    public void CollectionExtensionsAppendAndSortItems()
    {
        ObservableCollection<string> items = ["Charlie", "A"];

        items.AddRange(new[] {"BB", "D"});

        Assert.That(items, Is.EqualTo(new[] {"Charlie", "A", "BB", "D"}));

        items.Sort(item => item.Length);

        Assert.That(items, Is.EqualTo(new[] {"A", "D", "BB", "Charlie"}));
    }
}
