using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Temari.Tests
{
    /// <summary>P5: NavMesh parmak izi aynı girdide aynı, sıradan bağımsız; yürünebilir geometri ya da ajan değişince farklı.</summary>
    public class NavMeshFingerprintTests
    {
        static NavMeshBuildSource Box(Vector3 position, Vector3 size, NavMeshBuildSourceShape shape = NavMeshBuildSourceShape.Box) =>
            new NavMeshBuildSource { shape = shape, transform = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one), size = size, area = 0 };

        static List<NavMeshBuildSource> Sources() => new List<NavMeshBuildSource>
        {
            Box(new Vector3(0, 0, 0), new Vector3(10, 1, 10)),
            Box(new Vector3(12, 1, 0), new Vector3(4, 1, 4)),
            Box(new Vector3(0, 0, 0), new Vector3(2, 2, 2), NavMeshBuildSourceShape.ModifierBox),
        };

        static NavMeshBuildSettings Settings(float radius = 0.5f)
        {
            NavMeshBuildSettings s = NavMesh.GetSettingsByID(0);
            s.agentRadius = radius;
            return s;
        }

        static readonly Bounds Area = new Bounds(Vector3.zero, new Vector3(40, 10, 40));

        static LevelNavMesh.Fingerprint Fp(List<NavMeshBuildSource> sources, NavMeshBuildSettings? settings = null, Bounds? bounds = null) =>
            LevelNavMesh.ComputeFingerprint(settings ?? Settings(), bounds ?? Area, sources);

        [Test]
        public void SameInput_SameFingerprint()
        {
            Assert.AreEqual(Fp(Sources()).total, Fp(Sources()).total);
        }

        [Test]
        public void SourceOrder_DoesNotMatter()
        {
            List<NavMeshBuildSource> reversed = Sources();
            reversed.Reverse();
            Assert.AreEqual(Fp(Sources()).total, Fp(reversed).total);
        }

        [Test]
        public void MovedCollider_ChangesCollidersOnly()
        {
            List<NavMeshBuildSource> moved = Sources();
            moved[1] = Box(new Vector3(12, 1, 0.01f), new Vector3(4, 1, 4));   // 1 cm
            LevelNavMesh.Fingerprint a = Fp(Sources()), b = Fp(moved);
            Assert.AreNotEqual(a.colliders, b.colliders);
            Assert.AreEqual(a.settings, b.settings);
            Assert.AreEqual(a.zones, b.zones);
            Assert.AreNotEqual(a.total, b.total);
        }

        [Test]
        public void SubMillimetreNoise_IsIgnored()
        {
            List<NavMeshBuildSource> noisy = Sources();
            noisy[1] = Box(new Vector3(12, 1, 0.00001f), new Vector3(4, 1, 4));   // 0,01 mm < 0,1 mm nicemleme
            Assert.AreEqual(Fp(Sources()).total, Fp(noisy).total);
        }

        [Test]
        public void RemovedCollider_ChangesFingerprint()
        {
            List<NavMeshBuildSource> fewer = Sources();
            fewer.RemoveAt(1);
            LevelNavMesh.Fingerprint a = Fp(Sources()), b = Fp(fewer);
            Assert.AreEqual(2, a.sourceCount);
            Assert.AreEqual(1, b.sourceCount);
            Assert.AreNotEqual(a.total, b.total);
        }

        [Test]
        public void AgentSize_ChangesSettingsOnly()
        {
            LevelNavMesh.Fingerprint a = Fp(Sources()), b = Fp(Sources(), Settings(0.75f));
            Assert.AreNotEqual(a.settings, b.settings);
            Assert.AreEqual(a.colliders, b.colliders);
            Assert.AreNotEqual(a.total, b.total);
        }

        [Test]
        public void ZoneChange_ChangesZonesOnly()
        {
            List<NavMeshBuildSource> zone = Sources();
            zone[2] = Box(new Vector3(1, 0, 0), new Vector3(2, 2, 2), NavMeshBuildSourceShape.ModifierBox);
            LevelNavMesh.Fingerprint a = Fp(Sources()), b = Fp(zone);
            Assert.AreNotEqual(a.zones, b.zones);
            Assert.AreEqual(a.colliders, b.colliders);
        }

        [Test]
        public void BuildBounds_AreIncluded()
        {
            Assert.AreNotEqual(Fp(Sources()).total, Fp(Sources(), null, new Bounds(Vector3.zero, new Vector3(50, 10, 40))).total);
        }
    }
}
