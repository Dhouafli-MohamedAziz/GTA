using NUnit.Framework;
using Tunisia.AI;
using UnityEngine;

namespace Tunisia.Tests.EditMode
{
    public class TownsfolkTests
    {
        [Test]
        public void LibraryHasDressedPeople()
        {
            var lib = Resources.Load<TownsfolkLibrary>(TownsfolkLibrary.ResourcePath);
            Assert.IsNotNull(lib, "Run Tunisia > Character > Build Townsfolk");
            Assert.GreaterOrEqual(lib.people.Length, 3);
            Assert.GreaterOrEqual(lib.elders.Length, 1);
            foreach (var p in lib.people) CheckPerson(p, false);
            foreach (var p in lib.elders) CheckPerson(p, true);
        }

        static void CheckPerson(GameObject p, bool elder)
        {
            var look = p.GetComponent<TownsfolkLook>();
            Assert.IsNotNull(look, p.name);
            Assert.IsNotNull(look.body, p.name);
            Assert.AreEqual(look.body.sharedMaterials.Length, look.slots.Length, p.name);
            CollectionAssert.Contains(look.slots, "skin", p.name);
            CollectionAssert.Contains(look.slots, "top", p.name);
            CollectionAssert.Contains(look.slots, "hair", p.name);
            Assert.AreEqual(elder, System.Array.IndexOf(look.slots, "hat") >= 0, p.name + " chechia");
            Assert.AreEqual(elder, look.elder, p.name);
            Assert.IsNotNull(p.GetComponentInChildren<Animator>().runtimeAnimatorController, p.name);
            Assert.Less(look.body.sharedMesh.vertexCount, 20000, p.name + " is too heavy for a crowd");
        }

        [Test]
        public void LooksAreSeededAndVaried()
        {
            var lib = Resources.Load<TownsfolkLibrary>(TownsfolkLibrary.ResourcePath);
            Assert.IsNotNull(lib);
            var a = Object.Instantiate(lib.people[0]);
            var b = Object.Instantiate(lib.people[0]);
            try
            {
                Color Top(GameObject go, int seed)
                {
                    var look = go.GetComponent<TownsfolkLook>();
                    look.Apply(seed);
                    int i = System.Array.IndexOf(look.slots, "top");
                    var block = new MaterialPropertyBlock();
                    look.body.GetPropertyBlock(block, i);
                    return block.GetColor("_BaseColor");
                }
                Assert.AreEqual(Top(a, 42), Top(b, 42));
                int different = 0;
                for (int s = 0; s < 12; s++) if (Top(a, s) != Top(b, s + 100)) different++;
                Assert.Greater(different, 6);
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }
    }
}
