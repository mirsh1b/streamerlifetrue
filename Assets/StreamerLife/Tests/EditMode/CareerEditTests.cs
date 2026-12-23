using System;
using System.IO;
using NUnit.Framework;

namespace StreamerLifeTrue.Tests
{
    public sealed class CareerEditTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "streamer-edit-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void RealCareerSlotIsExplicitAndASecondSettlementCannotPayAgain()
        {
            var store = new CareerStore(directory);
            var career = new CareerService(store);
            Assert.That(career.HasSave, Is.False);
            Assert.That(career.StartNewCareer(false), Is.True, career.LastError);
            Assert.That(career.Profile.Balance, Is.EqualTo(StreamRules.InitialBalance));
            Assert.That(career.PurchaseMicrophone(), Is.False);
            Assert.That(career.StartStream(42), Is.True);
            Assert.That(career.SetMicGain(.55), Is.True);
            career.Advance(35);
            Assert.That(career.FinishStream(), Is.True, career.LastError);

            var profile = career.Profile;
            Assert.That(career.FinishStream(), Is.False);
            var loaded = new CareerService(new CareerStore(directory)).Profile;
            Assert.That(loaded.CompletedStreams, Is.EqualTo(profile.CompletedStreams));
            Assert.That(loaded.PendingDonations, Is.EqualTo(profile.PendingDonations));
            Assert.That(loaded.Balance, Is.EqualTo(profile.Balance));
            Assert.That(loaded.TotalGrossDonations - loaded.TotalPlatformFees -
                loaded.TotalTransferFees - loaded.TotalCashTransferred,
                Is.EqualTo((long)loaded.PendingDonations));
        }

        [Test]
        public void CorruptPrimaryRecoversWithoutSilentlyErasingSlot()
        {
            var store = new CareerStore(directory);
            var career = new CareerService(store);
            Assert.That(career.StartNewCareer(false), Is.True);
            Assert.That(career.MarkSatAtDesk(), Is.True);
            File.WriteAllText(store.SavePath, "intentionally corrupted test profile");

            var recovered = new CareerService(store);
            Assert.That(recovered.LoadStatus, Is.EqualTo(CareerLoadStatus.Recovered));
            Assert.That(recovered.HasSave, Is.True);
            Assert.That(recovered.StartNewCareer(false), Is.False);
        }
    }
}
