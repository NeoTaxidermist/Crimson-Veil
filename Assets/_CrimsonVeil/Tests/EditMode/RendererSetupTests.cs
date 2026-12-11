using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering.Universal;

namespace CrimsonVeil.Tests
{
    /// <summary>The ink grade over the picture reads the depth: every renderer asks for it itself (v0.205.4). The phone's
    /// pipeline makes no depth texture of its own, and without one the grade laid bare paper over the whole world.</summary>
    [Category("Camera")]
    public class RendererSetupTests
    {
        [TestCase("Mobile_Renderer")]
        [TestCase("PC_Renderer")]
        [TestCase("PC_Renderer_NoAO")]
        [TestCase("Custom_Renderer")]
        public void TheInkGrade_AsksForTheDepth(string renderer)
        {
            FullScreenPassRendererFeature grade = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/" + renderer + ".asset"))
                if (o is FullScreenPassRendererFeature f && f.name == "InkGrade") grade = f;
            Assert.IsNotNull(grade, renderer + " has the ink grade");
            Assert.IsTrue((grade.requirements & ScriptableRenderPassInput.Depth) != 0, renderer + ": the grade asks for the depth");
        }
    }
}
