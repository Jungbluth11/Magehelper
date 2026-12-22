using NUnit.Framework;
using Uno;
using Windows.Storage;

namespace Magehelper.Tests;

[SetUpFixture]
public class TestEnvironment
{
    private DirectoryInfo? _applicationDataDirectory;

    [OneTimeSetUp]
    public void SetUp()
    {
        _applicationDataDirectory = Directory.CreateTempSubdirectory("Magehelper.Tests-");
        WinRTFeatureConfiguration.ApplicationData.ApplicationDataPathOverride = _applicationDataDirectory.FullName;
        ApplicationData.Current.LocalSettings.Values["theme"] = "Light";

        ApplicationData.Current.LocalSettings.Values["CurrentSettingsPath"] =
            Path.Combine(AppContext.BaseDirectory, "BaseSettings");
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        _applicationDataDirectory?.Delete(true);
    }
}
