#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class PurpleLightParticleTests
{
    const string RectanglePath = "Assets/Prefabs/Lights/RectGravityRevLightSource.prefab";
    const string OriginalPath = "Assets/Prefabs/Lights/GravityRevLightSource.prefab";
    const string ParticlePath = "Assets/Prefabs/PurpleLightParticles.prefab";
    readonly List<GameObject> created = new List<GameObject>();

    GameObject CreateLight(string path, Vector3 position)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.That(prefab, Is.Not.Null, path);
        var light = Object.Instantiate(prefab, position, Quaternion.identity);
        created.Add(light);
        return light;
    }

    static ParticleSystem Particles(GameObject light) => light.GetComponentInChildren<ParticleSystem>(true);

    [UnityTest]
    public IEnumerator LongRotatedRectangleHasMoreParticlesInsideItsCollider()
    {
        var normal = CreateLight(RectanglePath, new Vector3(1000f, 1000f, 0f));
        var longLight = CreateLight(RectanglePath, new Vector3(1100f, 1000f, 0f));
        longLight.transform.localScale = new Vector3(6f, 18f, 1f);
        longLight.transform.rotation = Quaternion.Euler(0f, 0f, 37f);
        Physics2D.SyncTransforms();

        yield return null;

        var normalParticles = Particles(normal);
        var longParticles = Particles(longLight);
        Assert.That(normalParticles, Is.Not.Null);
        Assert.That(longParticles, Is.Not.Null);
        Assert.That(longParticles.main.scalingMode, Is.EqualTo(ParticleSystemScalingMode.Local));
        Assert.That(longParticles.particleCount, Is.GreaterThan(normalParticles.particleCount * 3));
        var area = longLight.GetComponent<BoxCollider2D>();
        var dots = new ParticleSystem.Particle[longParticles.particleCount];
        int count = longParticles.GetParticles(dots);
        for (int i = 0; i < count; i++)
            Assert.That(area.OverlapPoint(dots[i].position), Is.True, "Particle left the rotated light");
    }

    [UnityTest]
    public IEnumerator GroundAndDisabledColliderPreventEmissionThenRecover()
    {
        var ground = new GameObject("Particle test ground");
        created.Add(ground);
        ground.layer = LayerMask.NameToLayer("Ground");
        Assert.That(ground.layer, Is.GreaterThanOrEqualTo(0));
        ground.transform.position = new Vector3(2000f, 1000f, 0f);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(20f, 20f);
        var light = CreateLight(RectanglePath, ground.transform.position);
        Physics2D.SyncTransforms();

        yield return null;
        var particles = Particles(light);
        Assert.That(particles.particleCount, Is.Zero, "Particles should not spawn inside ground");

        ground.SetActive(false);
        float deadline = Time.realtimeSinceStartup + 1f;
        while (particles.particleCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(particles.particleCount, Is.GreaterThan(0));

        var area = light.GetComponent<BoxCollider2D>();
        area.enabled = false;
        yield return null;
        Assert.That(particles.particleCount, Is.Zero, "A disabled light area should emit nothing");

        area.enabled = true;
        deadline = Time.realtimeSinceStartup + 1f;
        while (particles.particleCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(particles.particleCount, Is.GreaterThan(0));
    }

    [UnityTest]
    public IEnumerator VeryLargeRectangleStaysWithinParticleBudget()
    {
        var light = CreateLight(RectanglePath, new Vector3(3000f, 1000f, 0f));
        light.transform.localScale = new Vector3(6f, 60f, 1f);
        yield return null;
        var particles = Particles(light);
        Assert.That(particles.particleCount, Is.GreaterThan(6));

        yield return new WaitForSeconds(6f);
        Assert.That(particles.particleCount, Is.LessThanOrEqualTo(200));
    }

    [UnityTest]
    public IEnumerator MirroredMovingLightCullsOldDotsAndResumesAfterReenable()
    {
        var light = CreateLight(RectanglePath, new Vector3(4000f, 1000f, 0f));
        light.transform.localScale = new Vector3(-6f, 3f, 1f);
        Physics2D.SyncTransforms();
        yield return null;

        var particles = Particles(light);
        Assert.That(particles.particleCount, Is.GreaterThan(0));

        light.transform.position += Vector3.right * 30f;
        Physics2D.SyncTransforms();
        yield return null;
        yield return new WaitForSeconds(0.3f);

        var area = light.GetComponent<BoxCollider2D>();
        var dots = new ParticleSystem.Particle[particles.particleCount];
        int count = particles.GetParticles(dots);
        Assert.That(count, Is.GreaterThan(0));
        for (int i = 0; i < count; i++)
            Assert.That(area.OverlapPoint(dots[i].position), Is.True, "Stale particle stayed at the old position");

        light.SetActive(false);
        Assert.That(particles.particleCount, Is.Zero);
        light.SetActive(true);
        yield return new WaitForSeconds(0.3f);
        Assert.That(particles.particleCount, Is.GreaterThan(0));
    }

    [UnityTest]
    public IEnumerator OriginalPurpleLightStillEmitsWithItsExistingScaleMode()
    {
        var light = CreateLight(OriginalPath, new Vector3(5000f, 1000f, 0f));
        Physics2D.SyncTransforms();
        yield return null;

        var particles = Particles(light);
        Assert.That(particles.particleCount, Is.GreaterThan(0));
        Assert.That(particles.main.scalingMode, Is.EqualTo(ParticleSystemScalingMode.Local));
    }

    [UnityTest]
    public IEnumerator ParticlePrefabWithoutLightColliderStopsCleanly()
    {
        LogAssert.Expect(LogType.Warning, "Purple light particles need a parent light collider.");
        var orphan = CreateLight(ParticlePath, new Vector3(6000f, 1000f, 0f));
        yield return null;

        var particles = Particles(orphan);
        var type = Type.GetType("PurpleLightParticles, Assembly-CSharp", true);
        var effect = (MonoBehaviour)orphan.GetComponent(type);
        Assert.That(effect.enabled, Is.False);
        Assert.That(particles.particleCount, Is.Zero);
    }

    [Test]
    public void OnlyRectanglePrefabEnablesAreaScaling()
    {
        var type = Type.GetType("PurpleLightParticles, Assembly-CSharp", true);
        var setting = type.GetField("scaleEmissionWithArea", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(setting, Is.Not.Null);
        foreach (var pair in new[] { (RectanglePath, true), (OriginalPath, false) })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Item1);
            var effect = prefab.GetComponentInChildren(type, true);
            Assert.That(effect, Is.Not.Null, pair.Item1);
            Assert.That(setting.GetValue(effect), Is.EqualTo(pair.Item2), pair.Item1);
        }
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (var item in created) if (item != null) Object.Destroy(item);
        created.Clear();
        yield return null;
    }
}
#endif
