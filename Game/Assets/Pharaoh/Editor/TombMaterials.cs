using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pharaoh.EditorTools
{
    /// <summary>Creates the materials and knows which ones each model uses, in submesh order.</summary>
    public sealed class TombMaterials
    {
        private static readonly Dictionary<string, string[]> Slots = new()
        {
            ["Anubis"] = new[] { "basalt" }, ["Osiris"] = new[] { "gold" }, ["Vase"] = new[] { "gold", "rose", "leaf" },
            ["Mirror"] = new[] { "gold", "glass" }, ["Web"] = new[] { "gold", "ebony" }, ["Brazier"] = new[] { "gold" },
            ["Pillar"] = new[] { "stone" }, ["Pedestal"] = new[] { "stone" }, ["Torch"] = new[] { "bronze" }, ["Coffin"] = new[] { "stone" },
            ["CoffinLid"] = new[] { "gold" }, ["Jar"] = new[] { "clay" }, ["Barrel"] = new[] { "wood", "bronze" }, ["Crate"] = new[] { "wood" },
            ["Mug"] = new[] { "clay" }, ["Door"] = new[] { "stone" }, ["Scarab"] = new[] { "gold" }, ["Helmet"] = new[] { "bronze" },
            ["Collar"] = new[] { "gold" }, ["Kilt"] = new[] { "cloth", "bronze" }, ["Spear"] = new[] { "wood", "bronze" },
            ["ScaleStand"] = new[] { "gold" }, ["ScaleArm"] = new[] { "gold" }, ["ScalePan"] = new[] { "bronze" }, ["Heart"] = new[] { "basalt" },
            ["Weight"] = new[] { "basalt" }, ["Crystal"] = new[] { "crystal" }, ["SealTable"] = new[] { "stone" },
            ["Colossus"] = new[] { "granite", "gilt" }, ["GreatColumn"] = new[] { "stone" }, ["WingedSun"] = new[] { "gilt" }
        };

        private readonly Dictionary<string, Material> _made = new();

        public Material this[string name] => _made[name];

        public TombMaterials()
        {
            foreach (string name in new[] { "wall", "floor", "relief", "ceiling", "stone", "basalt", "gold", "bone", "wood", "cloth", "seal" }) Stone(name, name, Color.white);
            Stone("bronze", "gold", new Color(.62f, .42f, .30f));
            Stone("granite", "stone", new Color(.52f, .40f, .37f));
            // Gold leaf: less of a mirror than solid gold, so it still shines in a dark hall.
            Plain("gilt", new Color(1f, .66f, .22f), .45f, .62f);
            Stone("ebony", "wood", new Color(.36f, .30f, .30f));
            Stone("clay", "stone", new Color(.74f, .58f, .46f));
            Plain("rose", new Color(.50f, .012f, .035f), 0f, .45f);
            Plain("leaf", new Color(.05f, .16f, .04f), 0f, .35f);
            Plain("glass", new Color(.92f, .95f, .97f), 1f, .97f);
            Plain("crystal", new Color(.42f, .78f, .90f), .35f, .95f);
            Effect("flame", "Flame", ("_Core", new Color(5f, 2.7f, .8f)), ("_Edge", new Color(2.4f, .42f, .05f)));
            Effect("azure", "Flame", ("_Core", new Color(1.6f, 4.6f, 5.2f)), ("_Edge", new Color(.05f, .75f, 1.9f)));
            Effect("glow", "Glow", ("_Color", new Color(.34f, .15f, .04f)));
            Effect("glow-azure", "Glow", ("_Color", new Color(.03f, .22f, .34f)));
            Effect("glow-gold", "Glow", ("_Color", new Color(.85f, .52f, .16f)));
            Effect("guide", "Glow", ("_Color", new Color(3.2f, 2.5f, 1.3f)));
            Effect("eye", "Glow", ("_Color", new Color(6f, 1.7f, .25f)));
            Effect("eye-azure", "Glow", ("_Color", new Color(.4f, 4f, 6f)));
            Effect("portal", "Portal");
            Effect("sign", "Sign", ("_Color", new Color(1.9f, 1.05f, .32f)));
            Effect("sign-lit", "Sign", ("_Color", new Color(.5f, 2.6f, 3.4f)));
            foreach (string name in new[] { "sign", "sign-lit" }) _made[name].SetTexture("_Signs", AssetKit.Load<Texture2D>("Art/Textures/signs.png"));
            Effect("beam", "Beam");
            Effect("shaft", "Shaft", ("_Color", new Color(.36f, .36f, .33f)));
            Effect("sky", "Sky", ("_Color", new Color(5.5f, 5.0f, 4.0f)));
            Effect("king-eye", "Glow", ("_Color", new Color(9f, 5.4f, 1.6f)));

            var dust = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            dust.SetFloat("_Surface", 1f);
            dust.SetFloat("_Blend", 2f);
            dust.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            dust.SetFloat("_DstBlend", (float)BlendMode.One);
            dust.SetFloat("_ZWrite", 0f);
            dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            dust.renderQueue = (int)RenderQueue.Transparent;
            dust.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-ParticleSystem.psd");
            Keep("dust", dust);
        }

        public Material[] For(string model) =>
            System.Array.ConvertAll(Slots.TryGetValue(model, out string[] names) ? names : new[] { "bone" }, n => _made[n]);

        private void Stone(string name, string texture, Color tint)
        {
            Material material = Lit(tint);
            Texture2D Map(string kind) => AssetKit.Load<Texture2D>($"Art/Textures/{texture}_{kind}.png");
            material.SetTexture("_BaseMap", Map("albedo"));
            material.SetTexture("_BumpMap", Map("normal"));
            material.SetTexture("_MetallicGlossMap", Map("mask"));
            material.SetTexture("_OcclusionMap", Map("mask"));
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            Keep(name, material);
        }

        private void Plain(string name, Color color, float metal, float smooth)
        {
            Material material = Lit(color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smooth);
            Keep(name, material);
        }

        private static Material Lit(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            material.SetColor("_BaseColor", color);
            return material;
        }

        private void Effect(string name, string shader, params (string name, Color color)[] colors)
        {
            var material = new Material(AssetKit.Load<Shader>($"Art/Shaders/{shader}.shader")) { enableInstancing = true };
            foreach ((string property, Color color) in colors) material.SetColor(property, color);
            Keep(name, material);
        }

        private void Keep(string name, Material material) => _made[name] = AssetKit.Save(material, $"Art/Materials/{name}.mat");
    }
}
