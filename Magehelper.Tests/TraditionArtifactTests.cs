using Magehelper.Models;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class TraditionArtifactTests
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
        Core core = Core.Instance;
        core.ResetTool();
        core.Staff = null;
        core.BoneCub = null;
        core.Bowl = null;
        core.CrystalBall = null;
        core.RingOfLife = null;
        core.ObsidianDagger = null;
    }

    [TestCase(0, 0, 0, 24)]
    [TestCase(1, 1, 6, 30)]
    [TestCase(2, 2, 0, 17)]
    [TestCase(3, 7, 5, 17)]
    [TestCase(0, 8, 0, 23)]
    public void StaffCapacityUsesLengthMaterialAndPermanentAstralPoints(int length, int material, int pasp, int capacity)
    {
        Staff staff = new() { Length = length, Material = material, Pasp = pasp };
        staff.AfvTotal();

        Assert.That(staff.AfvRemain, Is.EqualTo(capacity));

        staff.LostPoints = 2;

        Assert.That(staff.AfvRemain, Is.EqualTo(capacity - 2));

        staff.HasApport = true;

        Assert.That(staff.AfvRemain, Is.Zero);
    }

    [Test]
    public void StaffBindingAndRemovingSpellsUpdatesVolumeAndDisplay()
    {
        Staff staff = new() { HammerRkp = 4 };
        staff.AfvTotal();
        ArtifactSpell hammer = staff.AddSpell("Hammer des Magus", characteristic: null);
        staff.AddSpell("Kraftfokus", characteristic: null);
        ArtifactSpell focus = staff.AddSpell("Merkmalsfokus", characteristic: "Feuer");

        Assert.That(hammer.DisplayText, Is.EqualTo("Hammer des Magus (3W6+4)"));
        Assert.That(focus.DisplayText, Is.EqualTo("Merkmalsfokus (Feuer)"));
        Assert.That(staff.AfvRemain, Is.EqualTo(13));

        staff.RemoveSpell(hammer.Guid);

        Assert.That(staff.AfvRemain, Is.EqualTo(16));
    }

    [Test]
    public void RejectedStaffSpellDoesNotConsumeVolume()
    {
        Staff staff = new();
        staff.AfvTotal();
        staff.AddSpell("Ewige Flamme", characteristic: null);
        int remaining = staff.AfvRemain;

        Assert.Throws<InvalidOperationException>(() => staff.AddSpell("Ewige Flamme", characteristic: null));
        Assert.That(staff.AfvRemain, Is.EqualTo(remaining));
        Assert.That(staff.BoundSpells, Has.Count.EqualTo(1));
    }

    [Test]
    public void StaffFlameSwordUpdatesCoreAvailability()
    {
        Staff staff = new();
        staff.AfvTotal();
        staff.AddSpell("Ewige Flamme", characteristic: null);
        staff.AddSpell("Kraftfokus", characteristic: null);
        ArtifactSpell spell = staff.AddSpell("Flammenschwert", characteristic: null);

        Assert.That(Core.Instance.HasFlameSword, Is.True);

        staff.RemoveSpell(spell.Guid);

        Assert.That(Core.Instance.HasFlameSword, Is.False);
    }

    [TestCase("Normal", "Khomglut", 3, 3)]
    [TestCase("Normal", "Backofen", 2, 6)]
    [TestCase("Normal", "Praiossommer", 4, 0)]
    public void BowlTemperatureCostUsesDistanceAndDuration(string start, string target, int duration, int expected)
    {
        Bowl bowl = new();

        Assert.That(bowl.FireAndIce(start, target, duration), Is.EqualTo(expected));
    }

    [TestCase("Kleine Knochenkeule", 4, "1W6+8", "1W6+4")]
    [TestCase("Mittelgroße Knochenkeule", 3, "1W6+9", "1W6+5")]
    [TestCase("Große Knochenkeule", 2, "2W6+8", "2W6+4")]
    [TestCase("Sägefischschwert", 5, "1W6+8", "1W6+4")]
    [TestCase("echsisches Szepter", 4, "1W6+9", "1W6+5")]
    public void BoneClubTypeDeterminesDamageAndBreakFactor(string type, int bf, string magicalDamage, string damage)
    {
        BoneCub club = new() { Type = type, AdditionalMtp = 6 };

        Assert.That(club.Bf, Is.EqualTo(bf));
        Assert.That(club.MtpString, Is.EqualTo(magicalDamage));
        Assert.That(club.TpString, Is.EqualTo(damage));
    }

    [Test]
    public void BoneClubBreakFactorAndSpiritCanBeReset()
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule", EnsoulEntityName = "Spirit", EnsoulEntityLoyalty = 10 };
        club.DecreaseBf(9);

        Assert.That(club.Bf, Is.EqualTo(-5));

        club.DecreaseBf(1);

        Assert.That(club.Bf, Is.Null);

        club.DeleteEnsoulEntity();

        Assert.That(club.EnsoulEntityLoyalty, Is.Null);
        Assert.That(club.EnsoulEntityName, Is.Empty);
    }

    [Test]
    public void LesserArtifactsExposeTheirSpellLimits()
    {
        RingOfLife ring = new();
        ObsidianDagger dagger = new();

        Assert.That(ring.SpellsRemain, Is.EqualTo(6));
        Assert.That(dagger.SpellsRemain, Is.EqualTo(7));

        dagger.HasApport = true;

        Assert.That(dagger.SpellsRemain, Is.Zero);
    }

    [Test]
    public void UnknownSpellAndGuidAreRejected()
    {
        TraditionArtifact artifact = new RingOfLife();

        Assert.Throws<ArgumentException>(() => artifact.AddSpell("Unknown"));
        Assert.Throws<ArgumentException>(() => artifact.RemoveSpell("Unknown"));
        Assert.That(artifact.BoundSpells, Is.Empty);
    }

    [Test]
    public void CrystalBallRestoredSpellPreservesGuidAndVariant()
    {
        CrystalBall ball = new();
        ArtifactSpell spell = ball.AddSpell("Bilderspiel", "Custom", "saved-id");

        Assert.That(spell.Guid, Is.EqualTo("saved-id"));
        Assert.That(spell.IsNew, Is.False);
        Assert.That(spell.DisplayText, Does.Contain("Custom"));
    }

    [TestCase(4, "Modifikationsfokus", null, 2)]
    [TestCase(4, "Flammenschwert", null, 8)]
    [TestCase(6, "Merkmalsfokus", "Antimagie", 3)]
    public void StaffMaterialAdjustedVolumeMatchesBindingAndRemoval(int material, string spellName, string? characteristic,
        int expectedPoints)
    {
        Staff staff = new() { Material = material };
        staff.AfvTotal();
        staff.AddSpell("Kraftfokus", characteristic: null);

        if (spellName == "Flammenschwert")
        {
            staff.AddSpell("Ewige Flamme", characteristic: null);
        }

        int previous = staff.AfvRemain;
        ArtifactSpell spell = staff.AddSpell(spellName, characteristic);

        Assert.That(spell.Points, Is.EqualTo(expectedPoints));
        Assert.That(staff.AfvRemain, Is.EqualTo(previous - expectedPoints));

        staff.RemoveSpell(spell.Guid);

        Assert.That(staff.AfvRemain, Is.EqualTo(previous));
    }

    [Test]
    public void RemovingStaffSpellStorageDisablesCoreStorageFlag()
    {
        Staff staff = new();
        staff.AfvTotal();
        staff.AddSpell("Kraftfokus", characteristic: null);
        ArtifactSpell spell = staff.AddSpell("Zauberspeicher", characteristic: null, points: 3);
        SpellStorage storage = new();
        storage.EnableStorage([10]);

        Assert.That(Core.Instance.HasSpellStorage, Is.True);

        staff.RemoveSpell(spell.Guid);

        Assert.That(Core.Instance.HasSpellStorage, Is.False);
    }

    [Test]
    public void StaffResetRestoresVolumeAfterLostPoints()
    {
        Staff staff = new() { LostPoints = 7 };
        staff.AfvTotal();
        Core.Instance.ResetTool();

        Assert.That(staff.LostPoints, Is.Zero);
        Assert.That(staff.AfvRemain, Is.EqualTo(24));
    }
}
