using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Pages;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class EdgeCaseTests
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

    [TestCase(ArtifactType.Single, "Einmalig")]
    [TestCase(ArtifactType.Rechargeable, "Wiederaufladbar")]
    [TestCase(ArtifactType.Semipermanent, "Semipermanent")]
    [TestCase(ArtifactType.Permanent, "Permanent")]
    public void ArtifactTypeLabelMatchesItsType(ArtifactType type, string label)
    {
        Artifact artifact = new() { Type = type };

        Assert.That(artifact.TypeString, Is.EqualTo(label));
    }

    [TestCase(ArtifactInterval.Day, "Tag")]
    [TestCase(ArtifactInterval.Week, "Woche")]
    [TestCase(ArtifactInterval.Month, "Monat")]
    [TestCase(ArtifactInterval.Year, "Jahr")]
    [TestCase(null, null)]
    public void ArtifactIntervalLabelMatchesItsInterval(ArtifactInterval? interval, string? label)
    {
        Artifact artifact = new() { Interval = interval };

        Assert.That(artifact.IntervalString, Is.EqualTo(label));
    }

    [Test]
    public void AllMainGlyphsHaveUniqueNamesAndValidComplexity()
    {
        ArcaneGlyphs glyphs = new() { Rkw = 8 };
        MainGlyphData[] catalog = ArcaneGlyphs.MainGlyphs;

        Assert.That(catalog.Select(glyph => glyph.Name).Distinct().Count(), Is.EqualTo(catalog.Length));

        foreach (MainGlyphData glyph in catalog)
        {
            Assert.That(glyph.Complexity, Is.GreaterThan(0));

            (int complexity, double size, int cost, int? duration) = glyphs.Calculate(glyph.Name, []);

            Assert.That(complexity, Is.EqualTo(glyph.Complexity));
            Assert.That(size, Is.EqualTo(glyph.Complexity * 4));
            Assert.That(cost, Is.EqualTo(glyph.Complexity * 3));
            Assert.That(duration, Is.EqualTo(4));
        }
    }

    [TestCase("Zusatzzeichen Magiewiderstand", null, 3)]
    [TestCase("Zusatzzeichen Potenzierung", "4", 9)]
    [TestCase("Zusatzzeichen Zielbeschränkung", "Only friends", 3)]
    [TestCase("Zusatzzeichen Schutzsiegel", null, 4)]
    [TestCase("Zusatzzeichen Tarnung", null, 4)]
    public void GlyphComplexityIncludesAdditionalGlyphs(string name, string? value, int expected)
    {
        ArcaneGlyphs glyphs = new();
        (int complexity, double size, int cost, int? _) = glyphs.Calculate("Leuchtendes Zeichen", [new(name, value)]);

        Assert.That(complexity, Is.EqualTo(expected));
        Assert.That(size, Is.EqualTo(expected * 4));
        Assert.That(cost, Is.EqualTo(expected * 3));
    }

    [Test]
    public void GlyphWithUnknownNameIsRejected()
    {
        ArcaneGlyphs glyphs = new();

        Assert.Throws<InvalidOperationException>(() => glyphs.Calculate("Unknown", []));
        Assert.Throws<ArgumentException>(() => glyphs.DecreaseDuration("Unknown"));
    }

    [Test]
    public void GlyphGeneratorPreservesTargetDescriptionWhenAddingGlyph()
    {
        Character character = new();
        ArcaneGlyphs glyphs = new();

        ArcaneGlyphGeneratorPageViewModel page = new()
        {
            CurrentMainGlyphName = "Leuchtendes Zeichen", Rkw = 8, AppliedTo = "Door",
            CurrentAdditionalGlyphName = "Zusatzzeichen Zielbeschränkung", TargetString = "Only friends"
        };

        try
        {
            Assert.That(character.IsLoaded, Is.False);
            Assert.That(page.IsTargetStringVisible, Is.True);

            page.AddAdditionalGlyphCommand.Execute(null);
            page.AddGlyph();
            ArcaneGlyph glyph = glyphs.Single();

            Assert.That(glyph.AppliedTo, Is.EqualTo("Door"));
            Assert.That(glyph.AdditionalGlyphs.Single().Value, Is.EqualTo("Only friends"));
            Assert.That(glyph.Size, Is.EqualTo(12));
            Assert.That(glyph.Cost, Is.EqualTo(9));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(page);
        }
    }

    [Test]
    public void RemovingStoredSpellViaControlRestoresAvailablePoints()
    {
        SpellStorage storage = new();
        storage.EnableStorage([10]);
        storage.AddSpell("Spell", "", "A", 4, 3, 0);
        SpellStorageControlViewModel control = new(0, storage);

        try
        {
            control.Spells.Single().RemoveSpellCommand.Execute(null);

            Assert.That(storage.Spells, Is.Empty);
            Assert.That(control.Spells, Is.Empty);
            Assert.That(control.AspRemain, Is.EqualTo(10));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void TimerTabReloadsExistingTimersAndClearsOnNewFile()
    {
        Timers timers = new();
        Timer shortTimer = timers.Add("Short", 100);
        Timer longTimer = timers.Add("Long", 28800);
        TabTimerViewModel tab = new();

        try
        {
            Assert.That(tab.TimersLeft.Single().Guid, Is.EqualTo(shortTimer.Guid));
            Assert.That(tab.TimersRight.Single().Guid, Is.EqualTo(longTimer.Guid));

            tab.Receive(new FileActionMessage(FileAction.Loaded));

            Assert.That(tab.TimersLeft, Has.Count.EqualTo(1));
            Assert.That(tab.TimersRight, Has.Count.EqualTo(1));

            tab.Receive(new FileActionMessage(FileAction.New));

            Assert.That(tab.TimersLeft, Is.Empty);
            Assert.That(tab.TimersRight, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void FileChangeEventTracksMutationAndReset()
    {
        Core core = Core.Instance;
        List<bool> states = [];
        Core.FileChangedHandler callback = (_, _) => states.Add(core.FileChanged);
        core.OnFileChanged += callback;

        try
        {
            Timers timers = new();
            timers.Add("Timer", 3);
            core.ResetTool();

            Assert.That(states.First(), Is.True);
            Assert.That(states.Last(), Is.False);
            Assert.That(timers, Is.Empty);
        }
        finally
        {
            core.OnFileChanged -= callback;
        }
    }

    [Test]
    public void InvalidStorageIndexLeavesExistingSpellsAndBalancesUnchanged()
    {
        SpellStorage storage = new();
        storage.EnableStorage([10]);
        StoragedSpell original = storage.AddSpell("Original", "", "A", 3, 0, 0);

        Assert.That(() => storage.AddSpell("Invalid", "", "A", 2, 0, 1), Throws.Exception);
        Assert.That(storage.Spells, Is.EqualTo(new[] {original}));
        Assert.That(storage.PointsRemain, Is.EqualTo(new[] {7}));
    }

    [Test]
    public void ExpiredGlyphDurationDoesNotBecomeNegative()
    {
        ArcaneGlyphs glyphs = new();
        ArcaneGlyph glyph = glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, 4, 1);

        Assert.That(glyphs.DecreaseDuration(glyph.Guid, 2), Is.Zero);
        Assert.That(glyphs[glyph.Guid].RemainingDuration, Is.Zero);
    }

    [Test]
    public void ConsumedArtifactCannotHaveNegativeCharges()
    {
        Artifacts artifacts = new();
        Artifact artifact = artifacts.CreateArtifact("Artifact", "Description", ArtifactType.Single, null, null);
        artifacts.ActivateArtifact(artifact.Guid);

        Assert.That(artifacts[artifact.Guid].CurrentCharges, Is.Zero);

        artifacts.ActivateArtifact(artifact.Guid);

        Assert.That(artifacts[artifact.Guid].CurrentCharges, Is.Zero);
    }
}
