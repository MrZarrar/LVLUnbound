using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class AbilityInventoryPlayModeTests
{
    private GameObject _go;
    private PlayerAbilityInventory _inventory;

    private class TestAbility : AbilityData
    {
        public override void Execute(GameObject caster, GameObject target) { }
    }

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("AbilityInventory_PlayMode");
        _go.SetActive(false);
        _inventory = _go.AddComponent<PlayerAbilityInventory>();
        _go.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(_go);
    }

    [UnityTest]
    public IEnumerator AcquireAbility_AddsToOwnedList()
    {
        TestAbility ability = ScriptableObject.CreateInstance<TestAbility>();
        ability.abilityName = "TestDash";

        _inventory.AcquireAbility(ability);
        yield return null;

        Assert.AreEqual(1, _inventory.OwnedAbilities.Count);

        Object.DestroyImmediate(ability);
    }

    [UnityTest]
    public IEnumerator AcquireAbility_ReturnsFalse_WhenAlreadyOwned()
    {
        TestAbility ability = ScriptableObject.CreateInstance<TestAbility>();
        ability.abilityName = "TestDash";

        _inventory.AcquireAbility(ability);
        bool secondResult = _inventory.AcquireAbility(ability);
        yield return null;

        Assert.IsFalse(secondResult);
        Assert.AreEqual(1, _inventory.OwnedAbilities.Count);

        Object.DestroyImmediate(ability);
    }

    [UnityTest]
    public IEnumerator AcquireAbility_ReturnsFalse_ForNull()
    {
        bool result = _inventory.AcquireAbility(null);
        yield return null;

        Assert.IsFalse(result);
        Assert.AreEqual(0, _inventory.OwnedAbilities.Count);
    }

    [UnityTest]
    public IEnumerator OwnsAbility_ReturnsTrueAfterAcquire()
    {
        TestAbility ability = ScriptableObject.CreateInstance<TestAbility>();
        ability.abilityName = "TestBlink";

        _inventory.AcquireAbility(ability);
        yield return null;

        Assert.IsTrue(_inventory.OwnsAbility(ability));

        Object.DestroyImmediate(ability);
    }

    [UnityTest]
    public IEnumerator EquipAbility_DoesNotEquip_WhenNotOwned()
    {
        TestAbility ability = ScriptableObject.CreateInstance<TestAbility>();
        ability.abilityName = "TestPoison";

        Assert.DoesNotThrow(() => _inventory.EquipAbility(0, ability));
        yield return null;

        Assert.IsFalse(_inventory.OwnsAbility(ability));

        Object.DestroyImmediate(ability);
    }

    [UnityTest]
    public IEnumerator SaveInventory_ContainsOwnedAbilityNames()
    {
        TestAbility abilityA = ScriptableObject.CreateInstance<TestAbility>();
        abilityA.abilityName = "AbilityAlpha";
        TestAbility abilityB = ScriptableObject.CreateInstance<TestAbility>();
        abilityB.abilityName = "AbilityBeta";

        _inventory.AcquireAbility(abilityA);
        _inventory.AcquireAbility(abilityB);
        yield return null;

        PlayerInventoryData saved = _inventory.SaveInventory();

        Assert.Contains("AbilityAlpha", saved.ownedAbilityNames);
        Assert.Contains("AbilityBeta", saved.ownedAbilityNames);

        Object.DestroyImmediate(abilityA);
        Object.DestroyImmediate(abilityB);
    }
}
