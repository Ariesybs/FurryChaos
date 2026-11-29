using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Contracts")]
    public class SaveSystemTests
    {
        private sealed class MemoryStore : ISaveStore
        {
            public bool IsAvailable { get; set; } = true;
            public bool FailWrites;
            public int Writes;
            private readonly Dictionary<string, byte[]> m_Files = new();
            public bool TryLoad(string key, out byte[] bytes) => m_Files.TryGetValue(key, out bytes);
            public bool TrySave(string key, byte[] bytes)
            {
                Writes++;
                if (!IsAvailable || FailWrites) return false;
                m_Files[key] = (byte[])bytes.Clone();
                return true;
            }
        }

        [Test]
        public void ProfileWriteFailureRetainsDirtyStateAndRollsBackRevision()
        {
            var local = new MemoryStore();
            var cloud = new MemoryStore { FailWrites = true };
            var save = new SaveSystem(local, cloud);
            save.OnInit();
            save.AddCoins(100);
            save.FlushProfile();
            Assert.That(save.Profile.Revision, Is.Zero);
            cloud.FailWrites = false;
            save.FlushProfile();
            Assert.That(cloud.Writes, Is.EqualTo(2));
            Assert.That(save.Profile.Revision, Is.EqualTo(1));
            save.FlushProfile();
            Assert.That(cloud.Writes, Is.EqualTo(2));
            var reloaded = new SaveSystem(local, cloud);
            reloaded.OnInit();
            Assert.That(reloaded.Profile.Coins, Is.EqualTo(100));
            save.OnDispose();
            reloaded.OnDispose();
        }

        [Test]
        public void UnavailableCloudIsRetriedWhenItBecomesAvailable()
        {
            var cloud = new MemoryStore { IsAvailable = false };
            var save = new SaveSystem(new MemoryStore(), cloud);
            save.OnInit();
            save.AddCoins(7);
            save.FlushProfile();
            Assert.That(cloud.Writes, Is.Zero);
            cloud.IsAvailable = true;
            save.FlushProfile();
            Assert.That(cloud.Writes, Is.EqualTo(1));
            save.OnDispose();
        }

        [Test]
        public void DuplicateMatchCreditDoesNotPayTwiceAndSurvivesReload()
        {
            var local = new MemoryStore();
            var cloud = new MemoryStore();
            var save = new SaveSystem(local, cloud);
            save.OnInit();
            Assert.That(save.TryCreditMatch("match-1", 20), Is.True);
            Assert.That(save.TryCreditMatch("match-1", 20), Is.False);
            Assert.That(save.Profile.Coins, Is.EqualTo(20));
            var reloaded = new SaveSystem(local, cloud);
            reloaded.OnInit();
            Assert.That(reloaded.TryCreditMatch("match-1", 20), Is.False);
            save.OnDispose();
            reloaded.OnDispose();
        }

        [Test]
        public void PrefsWriteFailureIsRetriedAndSuccessfulFlushIsNotRepeated()
        {
            var local = new MemoryStore { FailWrites = true };
            var save = new SaveSystem(local, new MemoryStore());
            save.OnInit();
            save.SetMasterVolume(0.25f);
            save.FlushPrefs();
            local.FailWrites = false;
            save.FlushPrefs();
            save.FlushPrefs();
            Assert.That(local.Writes, Is.EqualTo(2));
            save.OnDispose();
        }

        [Test]
        public void LocalStoreReplacesFileAndPreservesPreviousVersion()
        {
            var directory = Path.Combine("Temp", "FrameworkTests", Guid.NewGuid().ToString("N"));
            try
            {
                var store = new LocalSaveStore(directory);
                var first = Encoding.UTF8.GetBytes("first");
                var second = Encoding.UTF8.GetBytes("second");
                Assert.That(store.TrySave("prefs", first), Is.True);
                Assert.That(store.TrySave("prefs", second), Is.True);
                Assert.That(store.TryLoad("prefs", out var bytes), Is.True);
                CollectionAssert.AreEqual(second, bytes);
                CollectionAssert.AreEqual(first, File.ReadAllBytes(Path.Combine(directory, "prefs.json.bak")));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
