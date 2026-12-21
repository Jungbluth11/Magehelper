using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Models;
using Magehelper.ViewModels.Controls;
using Magehelper.ViewModels.Pages;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class RollBehaviorTests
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
        Core.Instance.BoneCub = null;
        Core.Instance.Staff = null;
    }

    [Test]
    public void GlyphCreationAndActivationReturnThreeTwentySidedDice()
    {
        ArcaneGlyphs glyphs = new() { Rkw = 8 };
        (int _, int[] creation, string creationText) = glyphs.RollCreate(14, 14, 14, 8, 2);
        (int _, int[] activation, string activationText) = glyphs.RollActivate(14, 14, 14, 2);

        Assert.That(creation, Has.Length.EqualTo(3));
        Assert.That(creation, Is.All.InRange(1, 20));
        Assert.That(creationText, Is.Not.Null);
        Assert.That(activation, Has.Length.EqualTo(3));
        Assert.That(activation, Is.All.InRange(1, 20));
        Assert.That(activationText, Is.Not.Null);
    }

    [Test]
    public void GlyphPageCommandsPublishBothRollResults()
    {
        Character character = new();
        ArcaneGlyphs glyphs = new();
        ArcaneGlyphGeneratorPageViewModel page = new() { TalentValue = 15, Rkw = 8, ReliefValue = 2 };

        try
        {
            Assert.That(character.IsLoaded, Is.False);

            page.RollCreateCommand.Execute(null);
            page.RollActivateCommand.Execute(null);

            Assert.That(page.RollCreateResult, Does.Contain("Punkte"));
            Assert.That(page.RollActivateResult, Does.Contain("Punkte"));
            Assert.That(glyphs.Rkw, Is.EqualTo(8));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(page);
        }
    }

    [TestCase(RitualType.Ritual, "Malen/Zeichnen")]
    [TestCase(RitualType.Shaman, "Musizieren")]
    [TestCase(RitualType.Drum, "Derwisch")]
    public void CharacterTabRollsEachRitualType(RitualType type, string skill)
    {
        Character character = LoadCharacter();
        TabCharacterViewModel tab = new();

        CharacterRitual ritual = new()
        {
            Name = "Test ritual", Attributes = "MU/KL/IN", Skill = skill, Mod = [0, 0], Type = type
        };

        try
        {
            Assert.That(character.IsLoaded, Is.True);

            (int _, int[] roll, string text) = tab.RollRitual(ritual);

            Assert.That(roll, Has.Length.EqualTo(3));
            Assert.That(roll, Is.All.InRange(1, 20));
            Assert.That(text, Is.Not.Null);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void CharacterSpellRollWithSelectedAttributeUsesAValidReplacement()
    {
        Character character = LoadCharacter();
        TabCharacterViewModel tab = new();
        CharacterSpell spell = character.Spells!.Single();

        try
        {
            (int _, int[] roll, string _) = tab.RollSpell(spell, "MU", 1);

            Assert.That(roll, Has.Length.EqualTo(3));
            Assert.That(roll, Is.All.InRange(1, 20));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void PetSpellRollUsesKnownSpell()
    {
        Pet pet = new();
        PetGenerator generator = new() { Species = "Katze" };
        generator.AddPet();
        TabPetViewModel tab = new();

        try
        {
            (int _, int[] roll, string text) = tab.RollSpell(pet.KnownSpells.First());

            Assert.That(roll, Has.Length.EqualTo(3));
            Assert.That(roll, Is.All.InRange(1, 20));
            Assert.That(text, Is.Not.Null);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void BoneClubRitualsUpdateLoyaltyAndSenseMagicFromRollResults()
    {
        Character character = LoadCharacter();
        character.Rkw["Geister binden"] = 12;
        BoneCub club = new() { Type = "Kleine Knochenkeule", EnsoulEntityLoyalty = 10 };
        (int points, int[] roll, string _) = club.RollEnsoulEntity(3, 0);

        Assert.That(roll, Has.Length.EqualTo(3));
        Assert.That(roll, Is.All.InRange(1, 20));
        Assert.That(club.EnsoulEntityLoyalty, Is.EqualTo(10 + (points < 0 ? 0 : points + 3)));

        (int firstPoints, int[] firstRoll, string _) = club.RollSenseMagic();
        int firstSkill = (int) Math.Floor(firstPoints / 2.0);

        Assert.That(firstRoll, Is.All.InRange(1, 20));
        Assert.That(club.SenseMagicSkill, Is.EqualTo(firstSkill));

        club.SenseMagicSkill = 6;

        (int nextPoints, int[] nextRoll, string _) = club.RollSenseMagic();

        Assert.That(nextRoll, Is.All.InRange(1, 20));
        Assert.That(club.SenseMagicSkill, Is.EqualTo(6 + (int) Math.Floor(nextPoints / 4.0)));
    }

    [Test]
    public void BoneClubControlRollCommandsUpdateDialogResults()
    {
        Character character = LoadCharacter();
        character.Rkw["Geister binden"] = 12;
        BoneCub club = new() { Type = "Kleine Knochenkeule", EnsoulEntityLoyalty = 21 };
        AddBoneCubSpellControlViewModel control = new(club) { Points = 3 };
        control.RollLoyaltyCommand.Execute(null);

        Assert.That(control.RollLoyaltyText, Does.Contain("10"));

        control.RollEnsoulEntityCommand.Execute(null);

        Assert.That(control.IsRollEnsoulEntityTextVisible, Is.True);
        Assert.That(control.RollEnsoulEntityText, Does.Contain("Gewürfelt"));

        control.RollSenseMagicCommand.Execute(null);

        Assert.That(club.SenseMagicSkill, Is.InRange(-30, 30));
    }

    [Test]
    public void StaffFlameSwordFailureRollReportsValidDamageForEachResult()
    {
        Character character = LoadCharacter();
        Staff staff = new();
        (int dice, int damage) = staff.RollFlameSwordFailure();
        int damageBonus = character.Rkw["Gildenmagie"] / 2;

        Assert.That(dice, Is.InRange(1, 6));

        if (dice < 4)
        {
            Assert.That(damage, Is.InRange(1 + damageBonus, 20 + damageBonus));
        }
        else
        {
            Assert.That(damage, Is.Zero);
        }
    }

    [Test]
    public void StaffDialogRollsHammerAndFlameSwordThroughCommands()
    {
        Character character = LoadCharacter(includeHammer: true);
        Staff staff = new();
        AddStaffSpellControlViewModel control = new(staff);

        Assert.That(character.Rituals!.Select(ritual => ritual.Name), Does.Contain("Hammer des Magus"));

        control.RollHammerCommand.Execute(null);

        Assert.That(control.HammerRkp, Is.InRange(-60, 30));

        control.RollFlameSwordCommand.Execute(null);

        Assert.That(control.FlameSwordFailure, Is.InRange(1, 6));
        Assert.That(control.IsFlameSwordFailureTextVisible, Is.True);
        Assert.That(control.AreFlameSwordRadioButtonsVisible, Is.False);
        Assert.That(control.FlameSwordFailureText, Is.Not.Empty);
    }

    [Test]
    public void FlameSwordTabFormatsActivationDice()
    {
        Character character = LoadCharacter();
        TabFlameSwordViewModel tab = new();

        try
        {
            Assert.That(character.IsLoaded, Is.True);

            (int _, string text) = tab.RollActivation();

            Assert.That(text, Does.Match(@"^\d+/\d+/\d+\s"));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void FlameSwordActivationWithoutCharacterIsRejected()
    {
        Character character = new();
        FlameSword sword = new();

        Assert.That(character.IsLoaded, Is.False);
        Assert.Throws<Exception>(() => sword.RollActivation());
    }

    private static Character LoadCharacter(bool includeHammer = false)
    {
        string path = Path.GetTempFileName();

        try
        {
            string xml = CharacterImportTests.CharacterXml;

            if (includeHammer)
            {
                xml = xml.Replace("</sonderfertigkeiten>", "<sonderfertigkeit name=\"Hammer des Magus\"/></sonderfertigkeiten>");
            }

            File.WriteAllText(path, xml);
            Character character = new();
            character.LoadCharacter(path);

            return character;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
