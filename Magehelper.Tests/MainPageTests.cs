using System.Reflection;
using CommunityToolkit.Mvvm.Messaging;
using Magehelper.Messages;
using Magehelper.Models;
using Magehelper.ViewModels.Pages;
using NUnit.Framework;

namespace Magehelper.Tests;

[TestFixture]
[NonParallelizable]
public class MainPageTests
{
    [SetUp]
    public void SetUp()
    {
#if !DEBUG
        Assert.Ignore("Settings uses the real local application directory outside Debug builds.");
#endif
        Core.Instance.ResetTool();
        _page = new();

        MethodInfo callback = typeof(MainPageViewModel).GetMethod("Core_OnFileChanged",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        _fileChangedHandler = callback.CreateDelegate<Core.FileChangedHandler>(_page);
    }

    [TearDown]
    public void TearDown()
    {
        Core core = Core.Instance;

        if (_fileChangedHandler is not null)
        {
            core.OnFileChanged -= _fileChangedHandler;
        }

        core.ResetTool();
    }

    private MainPageViewModel? _page;
    private Core.FileChangedHandler? _fileChangedHandler;

    [Test]
    public void NewSaveAndLoadPublishFileActionsAndRestoreState()
    {
        Core core = Core.Instance;
        Timers timers = new();
        string path = Path.GetTempFileName();
        List<FileAction> events = [];
        object recipient = new();
        WeakReferenceMessenger.Default.Register<FileActionMessage>(recipient, (_, message) => events.Add(message.Value));

        try
        {
            timers.Add("Timer", 100);

            Assert.That(events, Does.Contain(FileAction.Changed));

            _page!.SaveFile(path);

            Assert.That(core.FileChanged, Is.False);

            _page.NewFile();

            Assert.That(timers, Is.Empty);
            Assert.That(events.Last(), Is.EqualTo(FileAction.New));

            _page.LoadFile(path);

            Assert.That(timers.Single().Text, Is.EqualTo("Timer"));
            Assert.That(events.Last(), Is.EqualTo(FileAction.Loaded));
        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(recipient);
            File.Delete(path);
        }
    }

    [TestCase("<magehelper/>", "3.0.0")]
    [TestCase("<magehelper versionCreated='9.0.0'/>", "neueren Version")]
    public void VersionWarningDescribesCompatibilityRisk(string xml, string expected)
    {
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, xml);

            Assert.That(_page!.WarnOtherVersionFilesMessage(path), Does.Contain(expected));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
