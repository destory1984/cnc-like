using Game.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class FeedbackConfigTests
    {
        static FeedbackConfig Asset()
        {
            var c = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(DefaultDataBuilder.FeedbackPath);
            Assert.IsNotNull(c, "FeedbackConfig asset missing");
            return c;
        }

        [Test]
        public void Only_large_shakes()
        {
            foreach (var c in new[] { Asset(), ScriptableObject.CreateInstance<FeedbackConfig>() })
            {
                Assert.AreEqual(0f, c.Get(ImpactSize.Small).shakeAmplitude);
                Assert.AreEqual(0f, c.Get(ImpactSize.Medium).shakeAmplitude);
                Assert.Greater(c.Get(ImpactSize.Large).shakeAmplitude, 0f);
            }
        }

        [Test]
        public void Impact_scale_increases_with_size()
        {
            var c = Asset();
            Assert.Less(c.Get(ImpactSize.Small).scale, c.Get(ImpactSize.Medium).scale);
            Assert.Less(c.Get(ImpactSize.Medium).scale, c.Get(ImpactSize.Large).scale);
            Assert.Less(c.Get(ImpactSize.Small).particles, c.Get(ImpactSize.Large).particles);
        }
    }
}
