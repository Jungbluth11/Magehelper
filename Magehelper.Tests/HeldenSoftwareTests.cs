using System.IO.Compression;
using System.Reflection;
using CommunityToolkit.Mvvm.Messaging;
using DSAUtils.HeldentoolInterop;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Dialogs;
using Magehelper.ViewModels.Pages;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class HeldenSoftwareTests
{
    [SetUp]
    public void SetUp()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The Helden-Software library uses Windows paths for its configuration.");
        }

        Core.Instance.ResetTool();
        _testDirectory = Directory.CreateTempSubdirectory("Magehelper-Helden-");
        string root = Path.GetPathRoot(_testDirectory.FullName)!;
        SetEnvironment("HOMEDRIVE", root.TrimEnd(Path.DirectorySeparatorChar));
        SetEnvironment("HOMEPATH", _testDirectory.FullName[(root.Length - 1)..]);
        SetEnvironment("HOME", _testDirectory.FullName);
        SetEnvironment("TEMP", _testDirectory.FullName);
        SetEnvironment("TMP", _testDirectory.FullName);

        Assert.That(Path.TrimEndingDirectorySeparator(Path.GetTempPath()), Is.EqualTo(_testDirectory.FullName));
    }

    [TearDown]
    public void TearDown()
    {
        foreach ((string name, string? value) in _originalEnvironment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }

        _originalEnvironment.Clear();
        Core.Instance.ResetTool();
        _testDirectory?.Delete(true);
        _testDirectory = null;
    }

    private DirectoryInfo? _testDirectory;
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    [Test]
    public void MissingInstallationIsReported()
    {
        Character character = new();

        Assert.Throws<FileNotFoundException>(() => character.GetCharactersFromTool());
    }

    [Test]
    public void InstalledHeldenArchiveLoadsOnlyMagicalCharactersAndSelectsSignature()
    {
        DirectoryInfo directory = _testDirectory!;
        string archivePath = Path.Combine(directory.FullName, "helden.zip.hld");

        using (ZipArchive archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
        {
            using StreamWriter wizard = new(archive.CreateEntry("mage.xml").Open());
            wizard.Write(CharacterImportTests.CharacterXml);
        }

        using (ZipArchive archive = ZipFile.Open(archivePath, ZipArchiveMode.Update))
        {
            using StreamWriter mundane = new(archive.CreateEntry("mundane.xml").Open());

            mundane.Write(CharacterImportTests.CharacterXml.Replace("test-signature", "mundane-signature")
                .Replace("name=\"Astralenergie\" value=\"20\" mod=\"1\"", "name=\"Astralenergie\" value=\"20\" mod=\"0\""));
        }

        File.WriteAllText(Path.Combine(directory.FullName, ".heldEinstellungen4_1.xml"),
            $"<settings><pfad customPfad=\"{archivePath}\" name=\"heldenPfad\"/></settings>");

        Character character = new();
        Charakter[] characters = character.GetCharactersFromTool();

        Assert.That(characters.Select(entry => entry.Signatur), Is.EqualTo(new[] {"test-signature"}));

        LoadFromToolDialogViewModel dialog = new();

        Assert.That(dialog.Characters.Single().Signatur, Is.EqualTo("test-signature"));

        object recipient = new();
        string? selected = null;
        WeakReferenceMessenger.Default.Register<CharacterSelectedMessage>(recipient, (_, message) => selected = message.Value);

        try
        {
            dialog.LoadCharacterCommand.Execute(null);

            Assert.That(selected, Is.Null);

            dialog.SelectedCharacter = dialog.Characters.Single();
            dialog.LoadCharacterCommand.Execute(null);

            Assert.That(selected, Is.EqualTo("test-signature"));

            character.LoadCharacter(selected!);

            Assert.That(character.IsLoaded, Is.True);
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
        }
    }

    [Test]
    public void MainPageDisablesHeldenSoftwareImportWhenInstallationIsMissing()
    {
#if !DEBUG
        Assert.Ignore("Settings uses the real local application directory outside Debug builds.");
#endif
        MainPageViewModel page = new();

        MethodInfo callback = typeof(MainPageViewModel).GetMethod("Core_OnFileChanged",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        Core.FileChangedHandler handler = callback.CreateDelegate<Core.FileChangedHandler>(page);

        try
        {
            Assert.That(page.CanLoadCharacterFromTool, Is.False);
        }
        finally
        {
            Core.Instance.OnFileChanged -= handler;
        }
    }

    private void SetEnvironment(string name, string value)
    {
        _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }
}
