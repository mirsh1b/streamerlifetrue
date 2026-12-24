using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class ContourMeshLifetimeTests
    {
        [UnityTest]
        public IEnumerator PlayerAndSpectatorShareExactReadOnlyArenaMeshes()
        {
            int before=ContourMeshBank.ProbeOwners;
            var player=new ContourMeshBank();
            var spectator=new ContourMeshBank();
            Mesh emitter=null,baffle=null;
            try
            {
                Assert.That(ContourMeshBank.ProbeOwners,Is.EqualTo(before+2));
                Assert.That(player.ProbeMeshCount,Is.EqualTo(2));
                Assert.That(spectator.ProbeMeshCount,Is.EqualTo(2));
                emitter=player.Get("emitter");baffle=player.Get("baffle");
                Assert.That(emitter==spectator.Get("emitter"),Is.True);
                Assert.That(baffle==spectator.Get("baffle"),Is.True);
                Assert.That(emitter.vertexCount,Is.EqualTo(1124));
                Assert.That(baffle.vertexCount,Is.EqualTo(304));
                Assert.That(emitter.bounds.size.sqrMagnitude,Is.GreaterThan(.001f));
                Assert.That(baffle.bounds.size.sqrMagnitude,Is.GreaterThan(.001f));
                Assert.That(emitter.isReadable||baffle.isReadable,Is.False,"no redundant CPU mesh copy after upload");
                player.Dispose();yield return null;
                Assert.That(ContourMeshBank.ProbeOwners,Is.EqualTo(before+1));
                Assert.That(emitter!=null&&baffle!=null&&spectator.Get("emitter")==emitter,Is.True,"another camera still renders original meshes");
            }
            finally{player.Dispose();spectator.Dispose();}
            yield return null;yield return null;
            Assert.That(ContourMeshBank.ProbeOwners,Is.EqualTo(before));
            Assert.That(emitter==null&&baffle==null,Is.EqualTo(before==0),"last originating camera releases the Unity-owned meshes");
        }
    }
}
