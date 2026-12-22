using Magehelper.Models;
using NUnit.Framework;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class PersistenceAndCollectionTests
{
    [SetUp]
    public void SetUp()
    {
        Core.Instance.ResetTool();
    }

    [TearDown]
    public void TearDown()
    {
        Core.Instance.ResetTool();
    }

    [Test]
    public void BulkCountdownUpdatesEligibleTimersAndDeletesExpiredOnes()
    {
        Timers timers = new();
        Timer first = timers.Add("First", 100);
        Timer second = timers.Add("Second", 200);
        Timer third = timers.Add("Third", 10);
        timers.CountDownAll(100, 100);

        Assert.That(timers.Count, Is.EqualTo(2));
        Assert.That(timers[second.Guid].Duration, Is.EqualTo(100));
        Assert.That(timers[third.Guid].Duration, Is.EqualTo(10));
        Assert.That(timers.Any(timer => timer.Guid == first.Guid), Is.False);
    }

    [TestCase("NORMAL", "", ArtifactType.Single, null, null)]
    [TestCase("RECHARGE", "<loads>5</loads>", ArtifactType.Rechargeable, 5, null)]
    [TestCase("SEMI", "<semi_typ>MONAT</semi_typ>", ArtifactType.Semipermanent, null, ArtifactInterval.Month)]
    public void ArtifactImportReadsTypeChargesIntervalAndDescription(string code, string extra, ArtifactType type,
        int? charges, ArtifactInterval? interval)
    {
        Artifacts artifacts = new();
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, $"<DasArtefakt><typ>{code}</typ>{extra}<zauber><spell><name>Test</name>" +
                "<other/><staple>2</staple><asp>4</asp></spell></zauber><spezial_apport>true</spezial_apport></DasArtefakt>");

            Artifact artifact = artifacts.LoadArtifactFromFile(path);

            Assert.That(artifact.Type, Is.EqualTo(type));
            Assert.That(artifact.CurrentCharges, Is.EqualTo(charges));
            Assert.That(artifact.Interval, Is.EqualTo(interval));
            Assert.That(artifact.Description, Does.Contain("Test (2 Stapel; 4 AsP)"));
            Assert.That(artifact.Description, Does.Contain("Apport"));
            Assert.That(artifacts, Is.Empty);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void SaveAndLoadPreservesUnknownSpellPoints()
    {
        Core core = Core.Instance;
        SpellStorage storage = new();
        storage.EnableStorage([10]);
        StoragedSpell spell = storage.AddSpell("Spell", "", "A", 3, null, 0);
        string path = Path.GetTempFileName();

        try
        {
            core.FileName = path;
            core.WriteFile();
            core.ReadFileVersionSelector(path);

            Assert.That(storage.Spells.Single(), Is.EqualTo(spell));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestCase("<magehelper versionCreated='4.0.0'/>", "4.0.0")]
    [TestCase("<magehelper versionCreated='3.0.0'/>", "3.0.0")]
    [TestCase("<magehelper />", "0")]
    public void SaveVersionHandlesCurrentAndLegacyDocuments(string xml, string version)
    {
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, xml);

            Assert.That(Core.Instance.GetFileVersion(path), Is.EqualTo(version));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void InvalidSaveClearsPreviouslyLoadedState()
    {
        Core core = Core.Instance;
        Timers timers = new();
        timers.Add("Old", 10);
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, "<invalid />");

            Assert.That(() => core.ReadFileVersionSelector(path), Throws.Exception);
            Assert.That(timers, Is.Empty);
            Assert.That(core.FileName, Is.Empty);
            Assert.That(core.FileChanged, Is.False);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
