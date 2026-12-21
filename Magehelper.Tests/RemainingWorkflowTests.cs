using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Dialogs;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class RemainingWorkflowTests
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
        core.BoneCub = null;
        core.CrystalBall = null;
        core.Staff = null;
    }

    [TestCase(0, 0)]
    [TestCase(1, 20)]
    [TestCase(5, 100)]
    public void SpellStorageCapacityUsesConfiguredAstralPointsPerVolume(int volume, int expected)
    {
        Core core = Core.Instance;
        int previous = core.SpellStoragePoints;

        try
        {
            core.SpellStoragePoints = 20;
            SpellStorage storage = new();

            Assert.That(storage.GetMaxPoints(volume), Is.EqualTo(expected));
        }
        finally
        {
            core.SpellStoragePoints = previous;
        }
    }

    [Test]
    public void RemovingAllArtifactsAndGlyphsClearsCollections()
    {
        Core core = Core.Instance;
        Artifacts artifacts = new();
        artifacts.CreateArtifact("Artifact", "Description", ArtifactType.Single, null, null);
        ArcaneGlyphs glyphs = new();
        glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, 4, 4);
        artifacts.DeleteAll();
        glyphs.RemoveAll();

        Assert.That(artifacts, Is.Empty);
        Assert.That(glyphs, Is.Empty);
        Assert.That(core.FileChanged, Is.True);
    }

    [Test]
    public void DeletingSpiritThroughBoneClubControlClearsModelAndPresentation()
    {
        BoneCub club = new() { Type = "Kleine Knochenkeule", EnsoulEntityName = "Spirit", EnsoulEntityLoyalty = 12 };
        BoneCubControlViewModel control = new();

        try
        {
            Assert.That(control.IsEnsoulEntityVisible, Is.True);

            control.DeleteEnsoulEntityCommand.Execute(null);

            Assert.That(club.EnsoulEntityName, Is.Empty);
            Assert.That(club.EnsoulEntityLoyalty, Is.Null);
            Assert.That(control.EnsoulEntityName, Is.Empty);
            Assert.That(control.IsEnsoulEntityVisible, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(control);
        }
    }

    [Test]
    public void SpellStorageRemovalReleasesPointsAndRenumbersRemainingEntries()
    {
        SpellStorage storage = new();
        EnableSpellStorageDialogViewModel dialog = new() { PointsTotal = 10 };
        dialog.AddSpellStorageCommand.Execute(4);
        dialog.AddSpellStorageCommand.Execute(6);
        SpellStorageRepresenter removed = new() { Points = 4, Text = "Speicher 1 : 4 AsP" };
        dialog.RemoveSpellStorageCommand.Execute(removed);

        Assert.That(dialog.PointsRemain, Is.EqualTo(4));
        Assert.That(dialog.SpellStorages, Has.Count.EqualTo(1));
        Assert.That(dialog.SpellStorages.Single().Points, Is.EqualTo(6));
        Assert.That(dialog.SpellStorages.Single().Text, Is.EqualTo("Speicher 1 : 6 AsP"));
        Assert.That(dialog.SubmitCommand.CanExecute(null), Is.False);
        Assert.That(storage.Spells, Is.Empty);
    }

    [Test]
    public void GlyphTabRespondsToAddSelectDeleteAndReload()
    {
        ArcaneGlyphs glyphs = new();
        TabArcaneGlyphsViewModel tab = new();
        ArcaneGlyphListItemControlViewModel? item = null;
        ArcaneGlyphListItemControlViewModel? reloaded = null;
        ArcaneGlyphControlViewModel? details = null;

        try
        {
            ArcaneGlyph glyph = glyphs.Add("Leuchtendes Zeichen", "Door", [], 4, 8, 3, 3, 4, 4);
            tab.Receive(new AddArcaneGlyphMessage(glyph));
            item = tab.ArcaneGlyphs.Single();
            tab.ShowArcaneGlyph(glyph.Guid);
            details = tab.CurrentArcaneGlyph;

            Assert.That(details.Name, Is.EqualTo(glyph.Name));
            Assert.That(details.AppliedTo, Does.Contain("Door"));

            tab.Receive(new FileActionMessage(FileAction.Loaded));
            reloaded = tab.ArcaneGlyphs.Single();
            reloaded.DeleteCommand.Execute(null);

            Assert.That(glyphs, Is.Empty);
            Assert.That(tab.ArcaneGlyphs, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);

            if (details is not null)
            {
                WeakReferenceMessenger.Default.UnregisterAll(details);
            }

            if (item is not null)
            {
                WeakReferenceMessenger.Default.UnregisterAll(item);
            }

            if (reloaded is not null)
            {
                WeakReferenceMessenger.Default.UnregisterAll(reloaded);
            }
        }
    }

    [TestCase("Katze", "12", "12", "11")]
    [TestCase("Falke", "6/16", "5/8", "2/31")]
    public void PetTabIncrementsCombatValuesForFlyingAndGroundedPets(string species, string attack, string parry, string speed)
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = species };
        generator.AddPet();
        TabPetViewModel tab = new();

        try
        {
            tab.IncreaseAttack();
            tab.IncreaseParry();
            tab.IncreaseGs();

            Assert.That(tab.Attack, Is.EqualTo(attack));
            Assert.That(tab.Parry, Is.EqualTo(parry));
            Assert.That(tab.Gs, Is.EqualTo(speed));
            Assert.That(pet.Species, Is.EqualTo(species));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void PetTabAttributeIncreaseReportsSuccessAndMaximumReached()
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = "Katze" };
        generator.AddPet();
        TabPetViewModel tab = new();

        try
        {
            pet.Mu = 9;

            Assert.That(tab.IncreaseAttribute("MU"), Is.True);
            Assert.That(pet.Mu, Is.EqualTo(10));
            Assert.That(tab.IncreaseAttribute("MU"), Is.False);
            Assert.That(pet.Mu, Is.EqualTo(10));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void ArtifactTabReloadsModelsAndResetsPresentation()
    {
        Artifacts artifacts = new();
        artifacts.CreateArtifact("Artifact", "Description", ArtifactType.Permanent, null, null);
        TabArtifactViewModel tab = new();

        try
        {
            tab.Receive(new FileActionMessage(FileAction.Loaded));

            Assert.That(tab.Artifacts, Has.Count.EqualTo(1));

            tab.Receive(new FileActionMessage(FileAction.Loaded));

            Assert.That(tab.Artifacts, Has.Count.EqualTo(1));

            tab.Receive(new FileActionMessage(FileAction.New));

            Assert.That(tab.Artifacts, Is.Empty);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void SpellStorageTabEnablingMessageIgnoresUnrelatedTabNames()
    {
        SpellStorage storage = new();
        TabSpellStorageViewModel tab = new();

        try
        {
            tab.Receive(new EnableTabMessage("Flammenschwert", 10));

            Assert.That(tab.Points, Is.Zero);

            tab.Receive(new EnableTabMessage("Zauberspeicher", 4));

            Assert.That(tab.Points, Is.EqualTo(4));

            storage.EnableStorage([10, 15]);
            tab.Receive(new FileActionMessage(FileAction.Loaded));

            Assert.That(tab.SpellStorageList, Has.Count.EqualTo(2));
            Assert.That(tab.IsSpellStorageEnabled, Is.True);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);

            foreach (SpellStorageControlViewModel control in tab.SpellStorageList)
            {
                WeakReferenceMessenger.Default.UnregisterAll(control);
            }
        }
    }

    [Test]
    public void FlameSwordTabUpdatesAvailabilityOnFileActions()
    {
        Staff staff = new();
        staff.AfvTotal();
        staff.AddSpell("Kraftfokus", characteristic: null);
        staff.AddSpell("Ewige Flamme", characteristic: null);
        staff.AddSpell("Flammenschwert", characteristic: null);
        TabFlameSwordViewModel tab = new();

        try
        {
            Assert.That(tab.FlameSwordExist, Is.True);

            tab.Receive(new FileActionMessage(FileAction.New));

            Assert.That(tab.FlameSwordExist, Is.False);

            tab.Receive(new FileActionMessage(FileAction.Loaded));

            Assert.That(tab.FlameSwordExist, Is.True);
            Assert.That(tab.ShowNoFlameSwordText, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void TraditionArtifactDialogPublishesStaffAndCrystalBallConfiguration()
    {
        AddTraditionArtifactDialogViewModel dialog = new()
        {
            CurrentArtifact = "Magierstab", CurrentStaffLength = "Magierstab m. Kristallkugel",
            CurrentStaffMaterial = "Normal", CurrentCrystalBallMaterial = "Glas", AdditionalPasp = 3
        };

        object recipient = new();
        AddTraditionArtifactMessage? received = null;
        WeakReferenceMessenger.Default.Register<AddTraditionArtifactMessage>(recipient, (_, message) => received = message);

        try
        {
            dialog.SubmitCommand.Execute(null);

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.ArtifactName, Is.EqualTo("Magierstab"));
            Assert.That(received.AdditionalValues["StaffLength"], Is.EqualTo("Magierstab m. Kristallkugel"));
            Assert.That(received.AdditionalValues["StaffMaterial"], Is.EqualTo("Normal"));
            Assert.That(received.AdditionalValues["AdditionalPasp"], Is.EqualTo("3"));
            Assert.That(received.AdditionalValues["CrystalBallMaterial"], Is.EqualTo("Glas"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [Test]
    public void ModificationTabSelectsRepresentationWhenCharacterLoadsAndRemovesMagicResistance()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, CharacterImportTests.CharacterXml);
        TabModViewModel tab = new();

        try
        {
            Character character = new();
            character.LoadCharacter(path);
            tab.Receive(new(character.Data!));

            Assert.That(tab.Representation, Is.EqualTo("Gildenmagier"));

            tab.UseMr = true;
            tab.AddMr(3);
            tab.RemoveModCommand.Execute(tab.ModList.Single());

            Assert.That(tab.ModList, Is.Empty);
            Assert.That(tab.UseMr, Is.False);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
            File.Delete(path);
        }
    }
}
