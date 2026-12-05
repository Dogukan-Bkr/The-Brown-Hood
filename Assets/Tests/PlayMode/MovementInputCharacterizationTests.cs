using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Current behavior: input methods set fields synchronously on an inactive fixture.
// No gameplay scene, save data, or advertising service is accessed by this test.
public sealed class MovementInputCharacterizationTests : CharacterizationFixture
{
    [UnityTest]
    public IEnumerator CurrentMovementButtonChangesHorizontalInput()
    {
        var fixture = NewObject("PlayModeCharacterizationFixture");
        var type = Type.GetType("PlayerMovementController, Assembly-CSharp", true);
        var controller = fixture.AddComponent(type);
        type.GetMethod("MoveLeft").Invoke(controller, null);
        Assert.That((float)type.GetField("moveInput", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller), Is.EqualTo(-1f));
        yield return null;
    }
}
