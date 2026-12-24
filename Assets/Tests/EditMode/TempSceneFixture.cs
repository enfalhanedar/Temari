using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Temari.Tests
{
    /// <summary>
    /// Sahne gerektiren testler için. Test Runner EditMode testlerini kendi açtığı, kaydedilmemiş (untitled) sahnede
    /// çalıştırır ve bitince kullanıcının sahnelerini geri yükler. Testler yalnız bu sahnede obje oluşturur ve her testten
    /// sonra kendi oluşturduklarını siler. Etkin sahne kayıtlı bir sahneyse (yolu varsa) test hiçbir şey yapmadan geçersiz sayılır.
    /// </summary>
    public abstract class TempSceneFixture
    {
        protected Scene TestScene { get; private set; }
        readonly HashSet<GameObject> existing = new HashSet<GameObject>();

        [SetUp]
        public void UseRunnerScene()
        {
            TestScene = SceneManager.GetActiveScene();
            Assume.That(TestScene.IsValid() && string.IsNullOrEmpty(TestScene.path),
                "Test yalnız Test Runner'ın kaydedilmemiş sahnesinde çalışır; kayıtlı sahne açıkken obje oluşturulmaz.");
            existing.Clear();
            foreach (GameObject g in TestScene.GetRootGameObjects()) existing.Add(g);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            if (!TestScene.IsValid() || !string.IsNullOrEmpty(TestScene.path)) return;
            foreach (GameObject g in TestScene.GetRootGameObjects())
                if (!existing.Contains(g)) Object.DestroyImmediate(g);
        }

        protected static GameObject Node(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Opak, varsayılan materyalli bir küp (MeshRenderer + MeshFilter + BoxCollider).</summary>
        protected static GameObject Cube(string name, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
