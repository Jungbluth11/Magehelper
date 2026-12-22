using Magehelper.Models;
using NUnit.Framework;
using Timer = Magehelper.Models.Timer;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class LegacySaveTests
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
        Core.Instance.Staff = null;
        Core.Instance.BoneCub = null;
        Core.Instance.Bowl = null;
        Core.Instance.CrystalBall = null;
        Core.Instance.RingOfLife = null;
        Core.Instance.ObsidianDagger = null;
    }

    [Test]
    public void LegacySaveRestoresStaffAndTimer()
    {
        Core core = Core.Instance;
        Timers timers = new();
        SpellStorage storage = new();
        string path = Path.GetTempFileName();

        const string xml = """
            <magehelper>
              <aup/><lep/><asp/>
              <material>1</material><laenge>0</laenge><pasp>3</pasp>
              <hammer_rkp>4</hammer_rkp><vier>False</vier><fuenf>False</fuenf><apport>False</apport>
              <stabzauber><spell name="Ewige Flamme" merkmal="Objekt" volumenpunkte="2"/></stabzauber>
              <zauberspeicher/>
              <timers><timer name="Old timer" kr="100"/></timers>
              <vertrautentier/>
            </magehelper>
            """;

        try
        {
            File.WriteAllText(path, xml);
            core.ReadFileVersionSelector(path);

            Assert.That(core.Staff!.Material, Is.EqualTo(1));
            Assert.That(core.Staff.HammerRkp, Is.EqualTo(4));
            Assert.That(core.Staff.BoundSpells.Single().Name, Is.EqualTo("Ewige Flamme"));
            Assert.That(core.Staff.AfvRemain, Is.EqualTo(24));

            Timer timer = timers.Single();

            Assert.That(timer.Text, Is.EqualTo("Old timer"));
            Assert.That(timer.Duration, Is.EqualTo(100));
            Assert.That(storage.Spells, Is.Empty);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void CurrentSaveRoundTripRestoresStaffConfigurationAndBoundSpell()
    {
        Core core = Core.Instance;
        Staff staff = new() { Material = 1, Length = 2, Pasp = 3, HammerRkp = 4 };
        staff.AfvTotal();
        ArtifactSpell spell = staff.AddSpell("Hammer des Magus", characteristic: null);
        string path = Path.GetTempFileName();

        try
        {
            core.FileName = path;
            core.WriteFile();
            core.ReadFileVersionSelector(path);

            Assert.That(core.Staff!.Material, Is.EqualTo(1));
            Assert.That(core.Staff.Length, Is.EqualTo(2));
            Assert.That(core.Staff.Pasp, Is.EqualTo(3));
            Assert.That(core.Staff.HammerRkp, Is.EqualTo(4));
            Assert.That(core.Staff.BoundSpells.Single().Guid, Is.EqualTo(spell.Guid));
            Assert.That(core.Staff.AfvRemain, Is.EqualTo(17));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void CurrentSaveRoundTripRestoresBoneClubProperties()
    {
        Core core = Core.Instance;
        BoneCub club = new() { Type = "Große Knochenkeule", AdditionalMtp = 6, SenseMagicSkill = 4 };
        string path = Path.GetTempFileName();

        try
        {
            core.FileName = path;
            core.WriteFile();
            core.ReadFileVersionSelector(path);

            Assert.That(core.BoneCub!.Type, Is.EqualTo(club.Type));
            Assert.That(core.BoneCub!.AdditionalMtp, Is.EqualTo(6));
            Assert.That(core.BoneCub.SenseMagicSkill, Is.EqualTo(4));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void CurrentSaveRoundTripRestoresPetAttributesAndSpellList()
    {
        Core core = Core.Instance;
        Pet pet = new();
        PetGenerator generator = new() { Species = "Kröte", IsMightyCompanion = true };
        generator.AddPet();
        string[] spells = [.. pet.KnownSpells.Select(spell => spell.Name)];
        string path = Path.GetTempFileName();

        try
        {
            core.FileName = path;
            core.WriteFile();
            core.ReadFileVersionSelector(path);

            Assert.That(pet.Species, Is.EqualTo("Kröte"));
            Assert.That(pet.IsMightyCompanion, Is.True);
            Assert.That(pet.Gs, Is.EqualTo(0.3));
            Assert.That(pet.KnownSpells.Select(spell => spell.Name), Is.EqualTo(spells));
            Assert.That(core.HasPet, Is.True);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void CurrentSaveRoundTripRestoresOtherTraditionArtifactsAndTabs()
    {
        Core core = Core.Instance;
        core.BoneCub = null;
        core.Staff = null;
        _ = new Bowl { Material = BowlMaterial.Mondsilber };
        CrystalBall ball = new() { Material = CrystalBallMaterial.NaturalCrystal };
        RingOfLife ring = new();
        ObsidianDagger dagger = new();
        ArtifactSpell ballSpell = ball.AddSpell("Bilderspiel", variant: null);
        ArtifactSpell ringSpell = ring.AddSpell(ring.SpellsAvailable.First().Name);
        ArtifactSpell daggerSpell = dagger.AddSpell(dagger.SpellsAvailable.First().Name);
        core.FileTabs.Add("Artefakte");
        core.FileTabs.Add("Timer");
        string path = Path.GetTempFileName();

        try
        {
            core.FileName = path;
            core.WriteFile();
            core.ReadFileVersionSelector(path);

            Assert.That(core.Bowl!.Material, Is.EqualTo(BowlMaterial.Mondsilber));
            Assert.That(core.CrystalBall!.Material, Is.EqualTo(CrystalBallMaterial.NaturalCrystal));
            Assert.That(core.CrystalBall.BoundSpells.Single().Guid, Is.EqualTo(ballSpell.Guid));
            Assert.That(core.RingOfLife!.BoundSpells.Single().Guid, Is.EqualTo(ringSpell.Guid));
            Assert.That(core.ObsidianDagger!.BoundSpells.Single().Guid, Is.EqualTo(daggerSpell.Guid));
            Assert.That(core.FileTabs, Is.EqualTo(new[] {"Artefakte", "Timer"}));
            Assert.That(core.FileChanged, Is.False);

            core.FileTabs.Add("Charakter");

            Assert.That(core.FileChanged, Is.True);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
