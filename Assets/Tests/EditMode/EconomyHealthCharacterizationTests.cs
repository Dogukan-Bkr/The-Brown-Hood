using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Current behavior, not a claim that the rules are ideal. Inactive objects never run Start.
public sealed class EconomyHealthCharacterizationTests : CharacterizationFixture
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private Component manager, ui, health;

    private Type FindType(string fullName)
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(fullName)).FirstOrDefault(t => t != null);
        Assert.That(type, Is.Not.Null, "Missing type: " + fullName);
        return type;
    }
    private Component New(string name, bool rect = false)
    {
        var go = NewObject(name, rect);
        return go.AddComponent(FindType(name));
    }
    private void Put(Component obj, string field, object value) => obj.GetType().GetField(field, Instance).SetValue(obj, value);
    private T Get<T>(Component obj, string field) => (T)obj.GetType().GetField(field, Instance).GetValue(obj);
    private void Call(Component obj, string method, params object[] args) => obj.GetType().GetMethod(method, Instance).Invoke(obj, args);
    [SetUp]
    public void SetUp()
    {
        manager = New("GameManager"); ui = New("UIController"); health = New("PlayerHealthController");
        SetSingleton("GameManager", manager); SetSingleton("UIController", ui); SetSingleton("PlayerHealthController", health); SetSingleton("AudioManager", null);
        foreach (var field in new[] { "coinTxt", "arrowTxt", "spearTxt", "adStatusTxt" })
            Put(ui, field, NewLabel());
        Put(ui, "healthSlider", New("UnityEngine.UI.Slider", true));
        Put(health, "maxHP", 100); Put(health, "currentHP", 50);
    }

    [TestCase(30, 1, 0, 3)]
    [TestCase(29, 1, 29, 1)]
    public void CurrentSpearPurchaseRequiresThirtyCoins(int coins, int before, int expectedCoins, int expectedSpears)
    {
        Put(manager, "coinCount", coins); Put(manager, "spearCount", before);
        Call(ui, "BuySpear");
        Assert.That(Get<int>(manager, "coinCount"), Is.EqualTo(expectedCoins));
        Assert.That(Get<int>(manager, "spearCount"), Is.EqualTo(expectedSpears));
    }

    [TestCase(16, 1, 0, 3)]
    [TestCase(15, 1, 15, 1)]
    public void CurrentArrowPurchaseRequiresSixteenCoins(int coins, int before, int expectedCoins, int expectedArrows)
    {
        Put(manager, "coinCount", coins); Put(manager, "arrowCount", before);
        Call(ui, "BuyArrow");
        Assert.That(Get<int>(manager, "coinCount"), Is.EqualTo(expectedCoins));
        Assert.That(Get<int>(manager, "arrowCount"), Is.EqualTo(expectedArrows));
    }

    [Test]
    public void CurrentSpearExchangeAddsTenCoins()
    {
        Put(manager, "coinCount", 2); Put(manager, "spearCount", 1);
        Call(ui, "ExchangeSpearForCoin");
        Assert.That(Get<int>(manager, "coinCount"), Is.EqualTo(12));
        Assert.That(Get<int>(manager, "spearCount"), Is.Zero);
    }

    [TestCase(50, 30, 70, 0)]
    [TestCase(95, 30, 100, 0)]
    [TestCase(100, 30, 100, 30)]
    public void CurrentHealthPurchaseCapsAtMaximum(int hp, int coins, int expectedHp, int expectedCoins)
    {
        Put(health, "currentHP", hp); Put(manager, "coinCount", coins);
        Call(ui, "BuyHealth");
        Assert.That(Get<int>(health, "currentHP"), Is.EqualTo(expectedHp));
        Assert.That(Get<int>(manager, "coinCount"), Is.EqualTo(expectedCoins));
    }

    [Test]
    public void CurrentNonfatalDamageSubtractsHealth()
    {
        Call(health, "TakeDamage", 12);
        Assert.That(Get<int>(health, "currentHP"), Is.EqualTo(38));
    }

    [Test]
    public void CurrentDeathMethodRestoresCheckpointPositionAndHealth()
    {
        Put(manager, "lastCheckPointPos", new Vector3(3, 4, 0)); Put(manager, "lastCheckPointHP", 25);
        Call(health, "Die");
        Assert.That(health.transform.position, Is.EqualTo(new Vector3(3, 4, 0)));
        Assert.That(Get<int>(health, "currentHP"), Is.EqualTo(25));
    }

    [Test]
    public void CurrentUnavailableRewardedAdDoesNotGrantCoins()
    {
        Put(manager, "coinCount", 7);
        LogAssert.Expect(LogType.Error, "Rewarded ad not ready.");
        Call(ui, "GetCoinByAd");
        Assert.That(Get<int>(manager, "coinCount"), Is.EqualTo(7));
    }

    [Test]
    public void CurrentListenerInvokesSpearPurchase()
    {
        var button = New("UnityEngine.UI.Button", true);
        Put(ui, "buySpearButton", button);
        Put(manager, "coinCount", 30);
        Call(ui, "AssignButtonListeners");
        var click = button.GetType().GetProperty("onClick").GetValue(button);
        click.GetType().GetMethod("Invoke").Invoke(click, null);
        Assert.That(Get<int>(manager, "coinCount"), Is.Zero);
        Assert.That(Get<int>(manager, "spearCount"), Is.EqualTo(2));
    }
}
