using System;
using System.IO;
using NUnit.Framework;

namespace StreamerLifeTrue
{
    public sealed class BrandSettingsMigrationPlayTests
    {
        static PortablePresentation Fixture(float master)=>new PortablePresentation
        {Look=1.35f,Scale=1.2f,Master=master,Room=.34f,Ui=.53f,Calm=true,Frames=1};
        [Test]
        public void LegacyKeyParsingNeverReadsAnUnrelatedOrAmbiguousFormat()
        {
            const string key="afterSix.presentation.v1.look";
            Assert.True(LegacyWindowsPresentation.Matches(key,key));
            Assert.True(LegacyWindowsPresentation.Matches(key+"_h3232628825",key));
            Assert.False(LegacyWindowsPresentation.Matches(key+"_h1_extra",key));
            Assert.False(LegacyWindowsPresentation.Matches("other"+key,key));
            Assert.True(LegacyWindowsPresentation.DecodeFloat(3,BitConverter.GetBytes(.55f),0,1,out var gain));
            Assert.AreEqual(.55f,gain,.0001f);
            Assert.False(LegacyWindowsPresentation.DecodeFloat(3,BitConverter.GetBytes(float.NaN),0,1,out _));
            Assert.False(LegacyWindowsPresentation.DecodeFloat(4,BitConverter.GetBytes(.55f),0,1,out _));
            Assert.True(LegacyWindowsPresentation.DecodeInt(4,BitConverter.GetBytes(2),2,out var choice));
            Assert.AreEqual(2,choice);
            Assert.False(LegacyWindowsPresentation.DecodeInt(4,BitConverter.GetBytes(3),2,out _));
        }
        [Test]
        public void ExistingLocalSettingsAreIndependentOfCareerAndPortableWins()
        {
            string root=Path.Combine(Path.GetTempPath(),"stl-brand-settings-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string ordinary=Path.Combine(root,"ordinary"),portable=Path.Combine(root,"portable");
                Assert.True(Fixture(.42f).Write(ordinary));
                var original=File.ReadAllBytes(Path.Combine(ordinary,"settings.json"));
                // No dependency on the Editor/owner's registry: both real file locations are isolated.
                var previous=ApartmentPreferences.Read(null,ordinary);
                Assert.True(previous.UsesFileSettings);Assert.False(previous.IsPortable);
                Assert.AreEqual(.42f,previous.Master,.0001f);
                var moved=ApartmentPreferences.Read(portable,ordinary);
                Assert.True(moved.IsPortable);Assert.AreEqual(.42f,moved.Master,.0001f);
                Assert.AreEqual(.42f,PortablePresentation.Load(portable).Master,.0001f);
                moved.Master=.79f;moved.Save();
                Assert.AreEqual(.79f,ApartmentPreferences.Read(portable,ordinary).Master,.0001f);
                CollectionAssert.AreEqual(original,File.ReadAllBytes(Path.Combine(ordinary,"settings.json")));
                Assert.AreEqual(.42f,ApartmentPreferences.Read(null,ordinary).Master,.0001f);
                string renamed=Path.Combine(root,"renamed");
                var fromLegacy=ApartmentPreferences.Read(null,renamed,()=>ordinary);
                Assert.AreEqual(.42f,fromLegacy.Master,.0001f);
                Assert.AreEqual(.42f,PortablePresentation.Load(renamed).Master,.0001f);
                fromLegacy.Master=.63f;fromLegacy.Save();
                Assert.AreEqual(.63f,ApartmentPreferences.Read(null,renamed,()=>throw new Exception("must not read legacy after own sidecar")).Master,.0001f);
            }
            finally{Directory.Delete(root,true);}
        }
    }
}
