using UnityEngine;

namespace Tunisia.AI
{
    /// Gives one of the townsfolk bodies its own look: skin tone, hair, and clothes colours. The
    /// body's materials are shared; each person only overrides _BaseColor per material slot.
    public sealed class TownsfolkLook : MonoBehaviour
    {
        /// What each material slot of the body is ("skin", "hair", "top", "jacket", "rib",
        /// "bottom", "shoe", "sole", "hat", "eyes"), written by the builder.
        public string[] slots = new string[0];
        public SkinnedMeshRenderer body;
        [Tooltip("Older men: greyer hair (the chechia wearers).")]
        public bool elder;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;

        // Palettes: centre-ville everyday wear, sober with the odd bright piece.
        static readonly Color[] Skin =
        {
            new Color(1.05f, 0.97f, 0.92f), new Color(0.98f, 0.9f, 0.84f), new Color(0.9f, 0.84f, 0.81f),
            new Color(0.84f, 0.74f, 0.66f), new Color(0.74f, 0.63f, 0.55f), new Color(0.62f, 0.52f, 0.45f),
        };
        static readonly Color[] HairYoung = { new Color(0.1f, 0.08f, 0.07f), new Color(0.17f, 0.12f, 0.09f), new Color(0.23f, 0.17f, 0.14f), new Color(0.06f, 0.05f, 0.05f) };
        static readonly Color[] HairOld = { new Color(0.55f, 0.54f, 0.52f), new Color(0.72f, 0.71f, 0.69f), new Color(0.35f, 0.33f, 0.31f) };
        static readonly Color[] Tops =
        {
            new Color(0.94f, 0.93f, 0.9f), new Color(0.72f, 0.82f, 0.92f), new Color(0.62f, 0.63f, 0.66f), new Color(0.16f, 0.2f, 0.33f),
            new Color(0.45f, 0.12f, 0.15f), new Color(0.38f, 0.42f, 0.28f), new Color(0.12f, 0.12f, 0.13f), new Color(0.82f, 0.64f, 0.25f),
            new Color(0.85f, 0.78f, 0.65f), new Color(0.2f, 0.45f, 0.6f),
        };
        static readonly Color[] Bottoms =
        {
            new Color(0.17f, 0.2f, 0.3f), new Color(0.22f, 0.22f, 0.24f), new Color(0.66f, 0.6f, 0.48f), new Color(0.1f, 0.1f, 0.11f),
            new Color(0.45f, 0.45f, 0.46f), new Color(0.38f, 0.3f, 0.22f),
        };
        static readonly Color[] Jackets =
        {
            new Color(0.12f, 0.11f, 0.11f), new Color(0.16f, 0.19f, 0.28f), new Color(0.36f, 0.26f, 0.18f), new Color(0.3f, 0.33f, 0.24f),
            new Color(0.4f, 0.4f, 0.42f), new Color(0.55f, 0.47f, 0.36f),
        };
        static readonly Color[] Shoes = { new Color(0.1f, 0.09f, 0.09f), new Color(0.3f, 0.2f, 0.13f), new Color(0.95f, 0.95f, 0.93f), new Color(0.5f, 0.5f, 0.52f) };
        static readonly Color[] Hats = { new Color(0.62f, 0.08f, 0.09f), new Color(0.52f, 0.05f, 0.08f) };   // chechia red

        /// Sets the top's colour exactly (event costumes: the louage caller's vest, tourists' shirts).
        public void ForceTop(Color c)
        {
            if (body == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            c.a = 1f;
            for (int i = 0; i < slots.Length && i < body.sharedMaterials.Length; i++)
            {
                if (slots[i] != "top") continue;
                body.GetPropertyBlock(block, i);
                block.SetColor(BaseColor, c);
                body.SetPropertyBlock(block, i);
            }
        }

        /// Picks a look from a seed. A persona colour, when given, is used for the top half the time.
        public void Apply(int seed, Color? personaTop = null)
        {
            if (body == null) body = GetComponentInChildren<SkinnedMeshRenderer>();
            if (body == null) return;
            var rng = new System.Random(seed);
            Color Pick(Color[] p) => p[rng.Next(p.Length)];
            Color skin = Pick(Skin);
            Color hair = elder ? Pick(HairOld) : Pick(HairYoung);
            Color top = personaTop.HasValue && rng.NextDouble() < 0.5 ? personaTop.Value : Pick(Tops);
            Color bottom = Pick(Bottoms), jacket = Pick(Jackets), shoe = Pick(Shoes), hat = Pick(Hats);

            if (block == null) block = new MaterialPropertyBlock();
            int n = Mathf.Min(slots.Length, body.sharedMaterials.Length);
            for (int i = 0; i < n; i++)
            {
                Color c;
                switch (slots[i])
                {
                    case "skin": c = skin; break;
                    case "hair": c = hair; break;
                    case "top": c = top; break;
                    case "jacket": c = jacket; break;
                    case "rib": c = jacket * 0.75f; break;
                    case "bottom": c = bottom; break;
                    case "denim": c = Color.Lerp(Color.white, bottom, 0.25f); break;   // denim keeps its own blue
                    case "shoe": c = shoe; break;
                    case "hat": c = hat; break;
                    default: continue;
                }
                c.a = 1f;
                body.GetPropertyBlock(block, i);
                block.SetColor(BaseColor, c);
                body.SetPropertyBlock(block, i);
            }
        }
    }
}
