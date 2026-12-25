using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    public sealed partial class CareerProfile
    {
        // Optional v6 field: every existing career without this member remains Auto.
        [DataMember(EmitDefaultValue=false)] public int GameQualityHeight { get; internal set; }
        public static IReadOnlyList<int> GameQualityOptions { get; }=
            Array.AsReadOnly(new[]{0,432,540,720,810,900});

        public bool CanSelectGameQualityHeight(int height)
        {
            if(height==0)return true;
            var installed=EquipmentCatalog.Get(EquippedEquipmentId(EquipmentCategory.PC));
            if(installed==null||installed.Category!=EquipmentCategory.PC||height>installed.GameRenderHeight)return false;
            foreach(int preset in GameQualityOptions)if(height==preset)return true;
            return false;
        }
    }

    public sealed partial class CareerService
    {
        public bool SetGameQualityHeight(int height)
        {
            if(!HasSave||HasPendingSettlement||!Profile.CanSelectGameQualityHeight(height))
                return Fail("Это качество недоступно для установленного ПК.");
            if(Profile.GameQualityHeight==height)return Success();
            var candidate=Profile.Copy();candidate.GameQualityHeight=height;
            return Save(candidate);
        }
    }
}
