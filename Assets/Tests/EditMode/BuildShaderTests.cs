using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Game.EditorTools;

namespace Game.Tests
{
    public class BuildShaderTests
    {
        [Test]
        public void Every_shader_found_by_name_at_runtime_goes_into_the_build()
        {
            // Plan 12: the first Windows build had no health bars, buildings or units — Shader.Find returned null
            // for shaders no asset referenced, so the build had stripped them.
            var found = Directory.GetFiles("Assets/Game", "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"Shader\.Find\(""([^""]+)""\)").Cast<Match>())
                .Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.IsNotEmpty(found);
            foreach (var name in found) CollectionAssert.Contains(WindowsBuild.RuntimeShaders, name, name);
        }
    }
}
