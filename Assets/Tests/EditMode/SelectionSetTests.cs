using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class SelectionSetTests
    {
        class Item { public bool dead; }

        static SelectionSet<Item> NewSet() => new SelectionSet<Item>(i => i.dead);

        [Test]
        public void Replace_then_add_merges_without_duplicates()
        {
            var a = new Item(); var b = new Item(); var c = new Item();
            var s = NewSet();
            s.Replace(new[] { a, b });
            s.Add(new[] { b, c });
            CollectionAssert.AreEqual(new[] { a, b, c }, s.Items);
        }

        [Test]
        public void Toggle_removes_existing()
        {
            var a = new Item(); var b = new Item();
            var s = NewSet();
            s.Replace(new[] { a, b });
            s.Toggle(a);
            CollectionAssert.AreEqual(new[] { b }, s.Items);
            s.Toggle(a);
            CollectionAssert.AreEqual(new[] { b, a }, s.Items);
        }

        [Test]
        public void Group_save_and_recall_restores_items()
        {
            var a = new Item(); var b = new Item(); var c = new Item();
            var s = NewSet();
            s.Replace(new[] { a, b });
            s.SaveGroup(1);
            s.Replace(new[] { c });
            s.RecallGroup(1);
            CollectionAssert.AreEqual(new[] { a, b }, s.Items);
        }

        [Test]
        public void Recall_drops_dead_members()
        {
            var a = new Item(); var b = new Item();
            var s = NewSet();
            s.Replace(new[] { a, b });
            s.SaveGroup(2);
            a.dead = true;
            s.RecallGroup(2);
            CollectionAssert.AreEqual(new[] { b }, s.Items);
        }

        [Test]
        public void Changed_fires_on_replace()
        {
            var s = NewSet();
            int n = 0;
            s.Changed += () => n++;
            s.Replace(new[] { new Item() });
            Assert.AreEqual(1, n);
        }

        [Test]
        public void Tiny_drag_counts_as_click()
        {
            Assert.IsTrue(ScreenRect.IsClick(new Vector2(100, 100), new Vector2(102, 103)));
            Assert.IsFalse(ScreenRect.IsClick(new Vector2(100, 100), new Vector2(110, 100)));
        }

        [Test]
        public void FromCorners_normalizes_any_drag_direction() =>
            Assert.AreEqual(new Rect(100, 50, 200, 150), ScreenRect.FromCorners(new Vector2(300, 50), new Vector2(100, 200)));

        [Test]
        public void Box_select_ignores_enemies()
        {
            var def = ScriptableObject.CreateInstance<UnitDef>();
            def.maxHp = 10; def.size = Vector3.one;
            var objs = new List<GameObject>();
            Unit Make(int team)
            {
                var go = new GameObject("u"); objs.Add(go);
                var u = go.AddComponent<Unit>(); u.Init(def, team); return u;
            }
            try
            {
                Assert.IsTrue(SelectionController.IsSelectable(Make(0), 0));
                Assert.IsFalse(SelectionController.IsSelectable(Make(1), 0));
                var dead = Make(0); dead.Health.TakeDamage(100);
                Assert.IsFalse(SelectionController.IsSelectable(dead, 0));
                Assert.IsFalse(SelectionController.IsSelectable(null, 0));
            }
            finally
            {
                foreach (var go in objs) Object.DestroyImmediate(go);
            }
        }
    
        [TestCase(0, UnityEngine.InputSystem.Key.Digit0, UnityEngine.InputSystem.Key.Numpad0)]
        [TestCase(1, UnityEngine.InputSystem.Key.Digit1, UnityEngine.InputSystem.Key.Numpad1)]
        [TestCase(5, UnityEngine.InputSystem.Key.Digit5, UnityEngine.InputSystem.Key.Numpad5)]
        [TestCase(9, UnityEngine.InputSystem.Key.Digit9, UnityEngine.InputSystem.Key.Numpad9)]
        public void Group_slot_maps_to_number_keys(int slot, UnityEngine.InputSystem.Key digit, UnityEngine.InputSystem.Key numpad)
        {
            Assert.AreEqual(digit, SelectionController.DigitKey(slot));
            Assert.AreEqual(numpad, SelectionController.NumpadKey(slot));
        }
    }
}
