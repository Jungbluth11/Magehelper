using Magehelper.Models;
using NUnit.Framework;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class SaveFileTests
{
    [SetUp]
    public void SetUp()
    {
        Core.Instance.ResetTool();
        Core.Instance.CrystalBall = null;
    }

    [TearDown]
    public void TearDown()
    {
        Core.Instance.ResetTool();
    }

    [Test]
    public void SaveAndLoadRestoresCollectionsAndStorageBalances()
    {
        Core core = Core.Instance;
        Timers timers = new();
        Artifacts artifacts = new();
        ArcaneGlyphs glyphs = new();
        SpellStorage storage = new();
        Timer timer = timers.Add("Timer & text", 123);
        Artifact artifact = artifacts.CreateArtifact("Amulet", "Description", ArtifactType.Rechargeable, 2, 5);
        AdditionalGlyph[] additionalGlyphs = [new("Zusatzzeichen Verkleinerung", "2")];
        ArcaneGlyph glyph = glyphs.Add("Leuchtendes Zeichen", "Door", additionalGlyphs, 1.5, 8, 3, 9, 10, 4);
        storage.EnableStorage([10, 20]);
        StoragedSpell spell = storage.AddSpell("Spell", "", "A", 4, 3, 1);
        string path = Path.GetTempFileName();

        try
        {
            core.FileName = path;
            core.WriteFile();

            Assert.That(core.FileChanged, Is.False);

            core.ReadFileVersionSelector(path);

            Assert.That(timers.Single(), Is.EqualTo(timer));
            Assert.That(artifacts.Single(), Is.EqualTo(artifact));
            Assert.That(glyphs.Single(), Is.EqualTo(glyph with { AdditionalGlyphs = glyphs.Single().AdditionalGlyphs }));
            Assert.That(glyphs.Single().AdditionalGlyphs, Is.EqualTo(additionalGlyphs));
            Assert.That(storage.Spells.Single(), Is.EqualTo(spell));
            Assert.That(storage.PointsRemain, Is.EqualTo(new[] {10, 16}));
            Assert.That(core.FileChanged, Is.False);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
