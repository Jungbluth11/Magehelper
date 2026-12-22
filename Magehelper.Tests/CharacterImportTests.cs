using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Tabs;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class CharacterImportTests
{
    [SetUp]
    public void SetUp()
    {
        Core.Instance.ResetTool();
        _characterPath = Path.GetTempFileName();
        File.WriteAllText(_characterPath, CharacterXml);
    }

    [TearDown]
    public void TearDown()
    {
        Core.Instance.ResetTool();

        if (_characterPath is not null)
        {
            File.Delete(_characterPath);
        }
    }

    internal const string CharacterXml = """
        <held key="1" stand="1" name="Test Mage">
          <SignatureValue>test-signature</SignatureValue>
          <basis>
            <gilde>Grau</gilde>
            <abenteuerpunkte value="500"/>
            <ausbildung art="Hauptprofession" id="1" name="helden.model.profession.Magier"/>
          </basis>
          <eigenschaften>
            <eigenschaft name="Mut" value="14" mod="0"/>
            <eigenschaft name="Klugheit" value="15" mod="0"/>
            <eigenschaft name="Intuition" value="13" mod="0"/>
            <eigenschaft name="Charisma" value="12" mod="0"/>
            <eigenschaft name="Fingerfertigkeit" value="11" mod="0"/>
            <eigenschaft name="Gewandtheit" value="10" mod="0"/>
            <eigenschaft name="Konstitution" value="14" mod="0"/>
            <eigenschaft name="Körperkraft" value="13" mod="0"/>
            <eigenschaft name="Astralenergie" value="20" mod="1"/>
            <eigenschaft name="Lebensenergie" value="20" mod="0"/>
            <eigenschaft name="Ausdauer" value="20" mod="0"/>
            <eigenschaft name="Magieresistenz" value="5" mod="0"/>
          </eigenschaften>
          <talentliste>
            <talent name="Ritualkenntnis: Gildenmagie" value="12"/>
            <talent name="Ritualkenntnis: Derwisch" value="8"/>
            <talent name="Malen/Zeichnen" value="9"/>
            <talent name="Musizieren" value="7"/>
          </talentliste>
          <zauberliste>
            <zauber name="Flim Flam Funkel" value="7" repraesentation="Magier"/>
          </zauberliste>
          <sonderfertigkeiten>
            <sonderfertigkeit name="Kraftfokus"/>
          </sonderfertigkeiten>
        </held>
        """;
    private string? _characterPath;

    [Test]
    public void ImportReadsAttributesSkillsSpellsAndRituals()
    {
        Character character = new();
        character.LoadCharacter(_characterPath!);

        Assert.That(character.IsLoaded, Is.True);
        Assert.That(character.Data!.Name, Is.EqualTo("Test Mage"));
        Assert.That(character.LinkedCharacter, Is.EqualTo(_characterPath));

        Assert.That(new[]
            {
                character.Mu, character.Kl, character.In, character.Ch, character.Ff, character.Ge, character.Ko, character.Kk
            },
            Is.EqualTo(new[] {14, 15, 13, 12, 11, 10, 14, 13}));

        Assert.That(character.Rkw["Gildenmagie"], Is.EqualTo(12));
        Assert.That(character.Rkw["Derwisch"], Is.EqualTo(8));
        Assert.That(character.Skills!.Any(skill => skill.Name == "Malen/Zeichnen" && skill.Wert == 9), Is.True);

        CharacterSpell spell = character.Spells!.Single();

        Assert.That(spell.Name, Is.EqualTo("Flim Flam Funkel"));
        Assert.That(spell.Value, Is.EqualTo(7));
        Assert.That(spell.Attributes, Has.Length.EqualTo(3));
        Assert.That(character.Rituals!.Select(ritual => ritual.Name), Does.Contain("Kraftfokus"));
    }

    [Test]
    public void CharacterSelectionLoadsTabAndEnablesSpellRolls()
    {
        Character character = new();
        TabCharacterViewModel tab = new();

        try
        {
            tab.Receive(new CharacterSelectedMessage(_characterPath!));

            Assert.That(tab.IsCharacterLoaded, Is.True);
            Assert.That(tab.Mu, Is.EqualTo(character.Mu));
            Assert.That(tab.Spells, Has.Count.EqualTo(1));
            Assert.That(tab.Rituals, Has.Count.GreaterThan(0));

            (int _, int[] rolls, string _) = tab.RollSpell(tab.Spells.Single());

            Assert.That(rolls, Has.Length.EqualTo(3));
            Assert.That(rolls, Is.All.InRange(1, 20));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(tab);
        }
    }

    [Test]
    public void LinkedCharacterIsRestoredFromSavedFile()
    {
        Core core = Core.Instance;
        Character character = new();
        character.LoadCharacter(_characterPath!);
        character.ToggleLinkCharacterToFile();
        string savePath = Path.GetTempFileName();

        try
        {
            core.FileName = savePath;
            core.WriteFile();
            core.ReadFileVersionSelector(savePath);

            Assert.That(character.IsLoaded, Is.True);
            Assert.That(character.LinkedCharacterType, Is.EqualTo(Character.CharacterType.File));
            Assert.That(character.LinkedCharacter, Is.EqualTo(_characterPath));
        }
        finally
        {
            File.Delete(savePath);
        }
    }

    [Test]
    public void CharacterResourceResetRestoresImportedValues()
    {
        Character character = new();
        character.LoadCharacter(_characterPath!);
        int stamina = character.AuP;
        int life = character.LeP;
        int astral = character.AsP;
        character.AuP = 1;
        character.LeP = 2;
        character.AsP = 3;
        character.ResetAuP();
        character.ResetLeP();
        character.ResetAsP();

        Assert.That(character.AuP, Is.EqualTo(stamina));
        Assert.That(character.LeP, Is.EqualTo(life));
        Assert.That(character.AsP, Is.EqualTo(astral));
    }

    [Test]
    public void GlyphGeneratorUsesImportedRitualKnowledgeAndTalents()
    {
        Character character = new();
        character.LoadCharacter(_characterPath!);
        ArcaneGlyphs glyphs = new();
        glyphs.LoadFromCharacter();

        Assert.That(glyphs.Rkw, Is.EqualTo(12));
        Assert.That(glyphs.UsableTalents["Malen/Zeichnen"], Is.EqualTo(9));
    }

    [Test]
    public void FlameSwordRollUsesCharacterRitualKnowledge()
    {
        Character character = new();
        character.LoadCharacter(_characterPath!);
        FlameSword sword = new();
        (int _, int[] rolls, string _) = sword.RollActivation();

        Assert.That(rolls, Has.Length.EqualTo(3));
        Assert.That(rolls, Is.All.InRange(1, 20));
    }
}
