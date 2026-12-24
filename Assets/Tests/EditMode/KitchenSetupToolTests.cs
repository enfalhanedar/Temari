using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Temari.Tests
{
    /// <summary>T6: Build Level'ın SetRef yardımcısı, bulunamayan ya da yanlış türde alanı sessizce geçmez.</summary>
    public class KitchenSetupToolTests
    {
        GameObject holderObject, target;
        TestReferenceHolder holder;

        [SetUp]
        public void Build()
        {
            holderObject = new GameObject("Holder") { hideFlags = HideFlags.HideAndDontSave };
            holder = holderObject.AddComponent<TestReferenceHolder>();
            target = new GameObject("Target") { hideFlags = HideFlags.HideAndDontSave };
        }

        [TearDown]
        public void Clean()
        {
            Object.DestroyImmediate(holderObject);
            Object.DestroyImmediate(target);
        }

        static void SetRef(Object owner, string field, Object value)
        {
            MethodInfo m = typeof(KitchenSetupTool).GetMethod("SetRef", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(m, "KitchenSetupTool.SetRef bulunamadı (yeniden adlandırıldıysa test güncellenmeli)");
            m.Invoke(null, new object[] { owner, field, value });
        }

        [Test]
        public void ExistingField_IsAssigned()
        {
            SetRef(holder, "target", target);
            Assert.AreSame(target, holder.target);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MissingField_LogsError()
        {
            LogAssert.Expect(LogType.Error, new Regex("'targett' adlı nesne referansı alanı bulunamadı"));
            SetRef(holder, "targett", target);
            Assert.IsNull(holder.target);
        }

        [Test]
        public void NonReferenceField_LogsError()
        {
            LogAssert.Expect(LogType.Error, new Regex("'m_Enabled' adlı nesne referansı alanı bulunamadı"));
            SetRef(holder, "m_Enabled", target);
            Assert.IsTrue(holder.enabled);
        }
    }
}
