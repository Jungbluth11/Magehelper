using System.Net;
using System.Text;
using System.Text.Json;
using Magehelper.Models;
using NUnit.Framework;
using Version = Magehelper.Models.Version;

namespace Magehelper.Tests;

#pragma warning disable SYSLIB0014 // The updater uses WebClient; these tests intercept its existing request API.
[TestFixture]
[NonParallelizable]
public class UpdaterTests
{
    [OneTimeSetUp]
    public void SetUp()
    {
        Assert.That(WebRequest.RegisterPrefix(UpdateUrl, _requestFactory), Is.True);
    }

    private const string UpdateUrl = "https://api.jungbluthcloud.de/updates/magehelper/version";
    private static readonly UpdateRequestFactory _requestFactory = new();
    private readonly System.Version _installedVersion = typeof(Updater).Assembly.GetName().Version!;

    [Test]
    public void HigherBuildIsReportedAsAvailable()
    {
        SetRemoteVersion(_installedVersion.Major, _installedVersion.Minor, _installedVersion.Build + 1);

        Assert.That(Updater.CheckForUpdates(), Is.True);
    }

    [Test]
    public void HigherMajorVersionIsReportedAsAvailableEvenWithLowerBuild()
    {
        SetRemoteVersion(_installedVersion.Major + 1, 0, 0);

        Assert.That(Updater.CheckForUpdates(), Is.True);
    }

    [Test]
    public void InstalledVersionIsNotReportedAsAnUpdate()
    {
        SetRemoteVersion(_installedVersion.Major, _installedVersion.Minor, _installedVersion.Build);

        Assert.That(Updater.CheckForUpdates(), Is.False);
    }

    [Test]
    public void OlderBuildIsNotReportedAsAnUpdate()
    {
        SetRemoteVersion(_installedVersion.Major, _installedVersion.Minor, _installedVersion.Build - 1);

        Assert.That(Updater.CheckForUpdates(), Is.False);
    }

    [Test]
    public void InvalidVersionResponseIsHandled()
    {
        _requestFactory.Response = "invalid JSON";
        _requestFactory.Fail = false;

        Assert.That(Updater.CheckForUpdates(), Is.False);
    }

    [Test]
    public void NetworkFailureIsHandled()
    {
        _requestFactory.Fail = true;

        Assert.That(Updater.CheckForUpdates(), Is.False);
    }

    [Test]
    public void ApplyingUpdateWithoutInstalledApplicationIsRejectedBeforeDownload()
    {
        if (!OperatingSystem.IsWindows() || Velopack.Locators.VelopackLocator.Current.CurrentlyInstalledVersion is not null)
        {
            Assert.Ignore("This test requires an unpackaged Windows application to avoid downloading or applying updates.");
        }

        Assert.ThrowsAsync<Velopack.Exceptions.NotInstalledException>(Updater.Update);
    }

    private void SetRemoteVersion(int major, int minor, int build)
    {
        _requestFactory.Fail = false;
        _requestFactory.Response = JsonSerializer.Serialize(new Version { Major = major, Minor = minor, Build = build });
    }

    private sealed class UpdateRequestFactory : IWebRequestCreate
    {
        public bool Fail { get; set; }
        public string Response { get; set; } = string.Empty;

        public WebRequest Create(Uri uri)
        {
            return new UpdateRequest(uri, Response, Fail);
        }
    }

    private sealed class UpdateRequest(Uri uri, string response, bool fail) : WebRequest
    {
        public override ICredentials? Credentials { get; set; }
        public override WebHeaderCollection Headers { get; set; } = new();
        public override string Method { get; set; } = "GET";
        public override IWebProxy? Proxy { get; set; }
        public override Uri RequestUri => uri;

        public override WebResponse GetResponse()
        {
            if (fail)
            {
                throw new WebException("Test connection failure");
            }

            return new UpdateResponse(response);
        }
    }

    private sealed class UpdateResponse(string response) : WebResponse
    {
        private readonly byte[] _bytes = Encoding.UTF8.GetBytes(response);

        public override long ContentLength => _bytes.Length;
        public override WebHeaderCollection Headers { get; } = new();

        public override Stream GetResponseStream()
        {
            return new MemoryStream(_bytes);
        }
    }
}
#pragma warning restore SYSLIB0014
