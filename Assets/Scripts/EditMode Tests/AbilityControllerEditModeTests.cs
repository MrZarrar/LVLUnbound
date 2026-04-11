using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EditModeTests
{
    public class AbilityControllerEditModeTests
    {
        private GameObject _go;
        private AbilityController _controller;

        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

        private class TestAbility : AbilityData
        {
            public override void Execute(GameObject caster, GameObject target) { }
        }

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("AbilityController_EditMode");
            _controller = _go.AddComponent<AbilityController>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void IsReady_ReturnsFalse_ForOutOfBoundsIndex()
        {
            Assert.IsFalse(_controller.IsReady(99));
            Assert.IsFalse(_controller.IsReady(-1));
        }

        [Test]
        public void IsReady_ReturnsFalse_ForNullAbilitySlot()
        {
            var abilities = new AbilityData[] { null };
            var timers = new float[] { 999f };

            SetField("abilities", abilities);
            SetField("_cooldownTimers", timers);

            Assert.IsFalse(_controller.IsReady(0));
        }

        [Test]
        public void GetCooldownNormalized_ReturnsOne_ForInvalidIndex()
        {
            Assert.AreEqual(1f, _controller.GetCooldownNormalized(99));
        }

        [Test]
        public void IsReady_ReturnsTrue_WhenTimerEqualsOrExceedsCooldown()
        {
            TestAbility ability = ScriptableObject.CreateInstance<TestAbility>();
            ability.cooldown = 5f;

            var abilities = new AbilityData[] { ability };
            var timers = new float[] { 5f };

            SetField("abilities", abilities);
            SetField("_cooldownTimers", timers);

            Assert.IsTrue(_controller.IsReady(0));

            Object.DestroyImmediate(ability);
        }

        [Test]
        public void SetAbility_ResetsTimerToFullCooldown()
        {
            TestAbility ability = ScriptableObject.CreateInstance<TestAbility>();
            ability.cooldown = 3f;

            var abilities = new AbilityData[] { null };
            var timers = new float[] { 0f };

            SetField("abilities", abilities);
            SetField("_cooldownTimers", timers);

            _controller.SetAbility(0, ability);

            Assert.IsTrue(_controller.IsReady(0));

            Object.DestroyImmediate(ability);
        }

        private void SetField(string fieldName, object value)
        {
            typeof(AbilityController).GetField(fieldName, Flags)!.SetValue(_controller, value);
        }
    }
}
