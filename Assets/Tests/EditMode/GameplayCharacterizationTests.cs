using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Characterizes the current public and private behavior without changing production assemblies.
// The inactive fixture avoids Start() and AdMob initialization.
public sealed class GameplayCharacterizationTests : CharacterizationFixture
{
    private GameObject fixture;
    private Component component;
    private Type componentType;
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private void Create(string typeName)
    {
        componentType = Type.GetType(typeName + ", Assembly-CSharp", true);
        fixture = NewObject("CharacterizationFixture");
        component = fixture.AddComponent(componentType);
    }

    private void Invoke(string name, params object[] args)
    {
        var method = componentType.GetMethod(name, Flags);
        Assert.That(method, Is.Not.Null, "Missing method: " + name);
        method.Invoke(component, args);
    }

    private T Value<T>(string name)
    {
        var field = componentType.GetField(name, Flags);
        Assert.That(field, Is.Not.Null, "Missing field: " + name);
        return (T)field.GetValue(component);
    }

    [TestCase("MoveLeft", -1f)]
    [TestCase("MoveRight", 1f)]
    [TestCase("StopMoving", 0f)]
    public void CurrentMovementButtonSetsHorizontalInput(string method, float expected)
    {
        Create("PlayerMovementController");
        Invoke(method);
        Assert.That(Value<float>("moveInput"), Is.EqualTo(expected));
    }

    [TestCase("MoveUp", 1f)]
    [TestCase("MoveDown", -1f)]
    [TestCase("StopClimbing", 0f)]
    public void CurrentClimbButtonSetsVerticalInput(string method, float expected)
    {
        Create("PlayerMovementController");
        Invoke(method);
        Assert.That(Value<float>("verticalInput"), Is.EqualTo(expected));
    }

    [TestCase("Level1", 0, 0, 0)]
    [TestCase("Level2", 30, 15, 4)]
    [TestCase("Level3", 50, 20, 6)]
    [TestCase("Unknown", 0, 0, 0)]
    public void CurrentSceneResourcesAreResetToFixedValues(string scene, int coins, int arrows, int spears)
    {
        Create("GameManager");
        Invoke("SetStartResources", scene);
        Assert.That(Value<int>("coinCount"), Is.EqualTo(coins));
        Assert.That(Value<int>("arrowCount"), Is.EqualTo(arrows));
        Assert.That(Value<int>("spearCount"), Is.EqualTo(spears));
    }

    [TestCase("Level1", -1.63f, -1.21f)]
    [TestCase("Level2", -27.91f, 6.72f)]
    [TestCase("Level3", 0f, 0f)]
    public void CurrentSceneStartPositionAlsoResetsCheckpoint(string scene, float x, float y)
    {
        Create("GameManager");
        Invoke("SetStartPosition", scene);
        var expected = new Vector3(x, y, 0f);
        Assert.That(Value<Vector3>("startPosition"), Is.EqualTo(expected));
        Assert.That(Value<Vector3>("lastCheckPointPos"), Is.EqualTo(expected));
    }

    [TestCase(0, 2, true)]
    [TestCase(1, 2, true)]
    [TestCase(2, 2, false)]
    public void JumpButtonAcceptsRequestsBelowConfiguredLimit(int count, int max, bool expected)
    {
        Create("PlayerMovementController");
        componentType.GetField("jumpCount", Flags).SetValue(component, count);
        componentType.GetField("maxJumps", Flags).SetValue(component, max);
        Invoke("SetJumpButtonState", true);
        Assert.That(Value<bool>("jumpButtonPressed"), Is.EqualTo(expected));
    }
}
