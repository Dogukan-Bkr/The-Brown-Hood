using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Current behavior in the Test Framework's empty bootstrap scene; no live ads or saves.
public sealed class CollectionCheckpointCharacterizationTests : CharacterizationFixture
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private Component manager, ui, health;
    private Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    private Component New(string type, bool rect = false)
    {
        var go = NewObject(type, rect);
        return go.AddComponent(Find(type));
    }
    private void Put(Component obj, string field, object value) => obj.GetType().GetField(field, Instance).SetValue(obj, value);
    private T Get<T>(Component obj, string field) => (T)obj.GetType().GetField(field, Instance).GetValue(obj);
    private void Call(Component obj, string method, params object[] args) => obj.GetType().GetMethod(method, Instance).Invoke(obj, args);
    [SetUp]
    public void SetUp()
    {
        manager = New("GameManager"); ui = New("UIController"); health = New("PlayerHealthController");
        SetSingleton("GameManager", manager); SetSingleton("UIController", ui); SetSingleton("PlayerHealthController", health); SetSingleton("AudioManager", null);
        foreach (var f in new[] { "coinTxt", "arrowTxt", "spearTxt" }) Put(ui, f, NewLabel());
    }
    private Collider2D PlayerCollider()
    {
        var go = NewObject("TestPlayer"); go.tag = "Player";
        return go.AddComponent<BoxCollider2D>();
    }
    [UnityTest]
    public IEnumerator CurrentCoinPickupAddsAmountOnce()
    {
        var coin = New("ObjectController");
        Put(coin, "amount", 3); Put(manager, "coinCount", 4);
        var collider = PlayerCollider();
        Call(coin, "OnTriggerEnter2D", collider);
        Call(coin, "OnTriggerEnter2D", collider);
        Assert.That(Get<int>(manager, "coinCount"), Is.EqualTo(7));
        yield return null;
        Assert.That(coin == null, Is.True);
    }
    [Test]
    public void CurrentCheckpointStoresPositionAndHalfHealth()
    {
        Assert.That(UnityEngine.Object.FindObjectsByType(Find("CheckPointController"), FindObjectsInactive.Exclude, FindObjectsSortMode.None), Is.Empty, "Run in an empty test scene.");
        var checkpoint = New("CheckPointController");
        checkpoint.transform.position = new Vector3(5, 6, 0);
        Put(checkpoint, "checkPointRenderer", checkpoint.gameObject.AddComponent<SpriteRenderer>());
        Put(health, "currentHP", 75);
        Call(checkpoint, "OnTriggerEnter2D", PlayerCollider());
        Assert.That(Get<Vector3>(manager, "lastCheckPointPos"), Is.EqualTo(new Vector3(5, 6, 0)));
        Assert.That(Get<int>(manager, "lastCheckPointHP"), Is.EqualTo(37));
    }
}
