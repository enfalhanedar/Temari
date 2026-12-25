using NUnit.Framework;

namespace Temari.Tests
{
    /// <summary>
    /// VSync seçiminin kare hızı karşılığı (GameSettings.FrameRateFor). Gerçek temari.vsync kaydına ve
    /// QualitySettings'e dokunulmaz; yalnız saf eşleme sınanır.
    /// </summary>
    public class FrameRateSettingsTests
    {
        [Test]
        public void VSyncOn_LocksToRefresh_WithoutFrameCap()
        {
            var (count, target) = GameSettings.FrameRateFor(true);
            Assert.AreEqual(1, count);
            Assert.AreEqual(-1, target);
        }

        [Test]
        public void VSyncOff_IsUncapped()
        {
            var (count, target) = GameSettings.FrameRateFor(false);
            Assert.AreEqual(0, count);
            Assert.AreEqual(-1, target);
        }
    }
}
