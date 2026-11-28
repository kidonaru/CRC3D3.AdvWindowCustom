using Xunit;

namespace CRC3D3.AdvWindowCustom.Tests
{
    public class ShadowRuleTests
    {
        [Theory]
        [InlineData(0f, 0f, 0f)]
        [InlineData(0.2f, 0f, 0.4f)]
        [InlineData(0.2f, 0.1f, 0.5f)]
        [InlineData(0f, -0.3f, 0f)]
        [InlineData(0.4f, 0.3f, 1f)]
        public void 縁取りを含めた外形に広がりを足して0から1に収める(float outline, float spread, float expected)
        {
            Assert.Equal(expected, ShadowRule.FaceDilate(outline, spread), 3);
        }

        [Theory]
        [InlineData(true, 0.7f, true)]
        [InlineData(true, 0f, false)]
        [InlineData(false, 0.7f, false)]
        public void 有効でアルファが正のときだけ影を出す(bool enabled, float alpha, bool expected)
        {
            Assert.Equal(expected, ShadowRule.IsVisible(enabled, alpha));
        }
    }
}
