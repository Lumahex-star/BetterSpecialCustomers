using BetterSpecialCustomers.QuestUtils.GenericUtils;
using S1API.Entities;                                 // NPCAppearance
using S1API.Entities.Appearances.AccessoryFields;     // Chest, Bottom, Feet, Waist, Head, Hands, Neck
using S1API.Entities.Appearances.BodyLayerFields;     // ChestTattoos, LeftArmTattoos
using S1API.Entities.Appearances.CustomizationFields; // Gender, Height, Weight, SkinColor, HairColor, HairStyle...
using S1API.Entities.Appearances.FaceLayerFields;     // Face, FacialHair
using UnityEngine;

namespace BetterSpecialCustomers.QuestUtils.BikerUtils
{
    // A random biker look: natural skin and hair, the game's biker clothes, and some variety (tattoos, headwear,
    // gloves, a chain). Used by the informant and the Club Brawl rivals, so every biker looks different.
    // Hair, face and outfit items are named by their ids in the game's outfit library (AvatarObjectLibrary), which
    // S1API looks up directly. The old asset paths in S1API's lists no longer resolve in the current game. Turn on
    // the DebugLogging setting to log every id. "Worn" items go in the outfit (accessory layers), "Natural" ones (hair, faces,
    // tattoos, bandanas) on the body (face/body layers).
    internal static class BikerLook
    {
        private static readonly Color32[] HairColors =
        {
            new Color32(30, 22, 18, 255), new Color32(60, 40, 28, 255), new Color32(95, 65, 40, 255),
            new Color32(150, 120, 80, 255), new Color32(120, 120, 120, 255),
        };
        private static readonly string[] HairStyles =
            { "buzzcut", "closebuzzcut", "balding", "receding", "longslickedback", "shoulderlengthhair", "peaked", "mohawk" };
        private static readonly Color32[] ShirtColors =
        {
            new Color32(25, 25, 25, 255), new Color32(60, 60, 60, 255), new Color32(110, 25, 25, 255), new Color32(90, 90, 90, 255),
        };
        private static readonly Color32[] JeansColors =
        {
            new Color32(30, 38, 60, 255), new Color32(20, 20, 24, 255), new Color32(55, 65, 90, 255),
        };

        // Dresses an NPC as a random biker and shows the new look straight away.
        public static void Apply(NPCAppearance appearance)
        {
            AppearanceUtil.ClearLayers(appearance);
            Color hair = QuestNpcUtil.Pick(HairColors);

            appearance.Set<Gender>(0f);
            appearance.Set<Height>(UnityEngine.Random.Range(0.95f, 1.05f));
            appearance.Set<Weight>(UnityEngine.Random.Range(0.45f, 0.75f));
            appearance.Set<SkinColor>((Color)QuestNpcUtil.Pick(QuestNpcUtil.SkinTones));
            appearance.Set<EyeBallTint>(Color.white);
            appearance.Set<HairColor>(hair);
            appearance.Set<HairStyle>(QuestNpcUtil.Pick(HairStyles));

            Color featureColor = new Color(0.15f, 0.1f, 0.1f);
            AppearanceUtil.WearFace<Face>(appearance, featureColor, UnityEngine.Random.value < 0.5f ? "neutralface" : "slightfrown");
            if (UnityEngine.Random.value < 0.6f)
                AppearanceUtil.WearFace<FacialHair>(appearance, hair, QuestNpcUtil.Pick(new[] { "stubble", "goatee", "beardhandlebar", "beardfull" }));

            // Top and bottoms.
            string top = QuestNpcUtil.Pick(new[] { "tshirt", "tshirt", "vneckshirt", "stainedsinglet", "flannelbuttonupshirt", "buttonupshirtrolled" });
            AppearanceUtil.Wear<Chest>(appearance, (Color)QuestNpcUtil.Pick(ShirtColors), top);
            AppearanceUtil.Wear<Bottom>(appearance, (Color)QuestNpcUtil.Pick(JeansColors), UnityEngine.Random.value < 0.7f ? "jeans" : "cargopants");

            // Outerwear: mostly the biker jacket, sometimes a leather jacket or an open vest (and the vest if the
            // rolled one can't be found, so he's never without biker outerwear).
            Color leather = UnityEngine.Random.value < 0.7f ? new Color(0.08f, 0.08f, 0.08f) : new Color(0.2f, 0.12f, 0.07f);
            float jacket = UnityEngine.Random.value;
            string outerwear = jacket < 0.6f ? "bikerjacket" : jacket < 0.85f ? "leatherJacket" : "openvest";
            if (!AppearanceUtil.Wear<Chest>(appearance, leather, outerwear) && outerwear != "openvest")
                AppearanceUtil.Wear<Chest>(appearance, leather, "openvest");

            // Ink: often a chest tattoo, sometimes one on an arm.
            if (UnityEngine.Random.value < 0.5f)
                AppearanceUtil.WearLayer<ChestTattoos>(appearance, Color.white, QuestNpcUtil.Pick(new[] { "deadface", "chestsword" }));
            if (UnityEngine.Random.value < 0.4f)
                AppearanceUtil.WearLayer<LeftArmTattoos>(appearance, Color.white, QuestNpcUtil.Pick(new[] { "leftarmweb", "leftarmheart", "rightarmweb", "rightarmheart" }));

            // Boots, a belt, and one of: bandana, beanie, shades or nothing on the head.
            AppearanceUtil.Wear<Feet>(appearance, new Color(0.1f, 0.1f, 0.1f), UnityEngine.Random.value < 0.85f ? "combatboots" : "sneakers");
            if (UnityEngine.Random.value < 0.5f)
                AppearanceUtil.Wear<Waist>(appearance, new Color(0.1f, 0.07f, 0.05f), "belt");

            float head = UnityEngine.Random.value;
            if (head < 0.3f)
                AppearanceUtil.WearLayer<ChestTattoos>(appearance, new Color(0.1f, 0.1f, 0.1f), UnityEngine.Random.value < 0.7f ? "bandana" : "flagbandana"); // bandanas are "Natural" items
            else if (head < 0.5f)
                AppearanceUtil.Wear<Head>(appearance, new Color(0.12f, 0.12f, 0.12f), "beanie");
            else if (head < 0.7f)
                AppearanceUtil.Wear<Head>(appearance, Color.white, "brokeleys");

            // Hands and neck: fingerless gloves sometimes, a chain sometimes.
            if (UnityEngine.Random.value < 0.4f)
                AppearanceUtil.Wear<Hands>(appearance, new Color(0.1f, 0.1f, 0.1f), "fingerlessgloves");
            if (UnityEngine.Random.value < 0.4f)
                AppearanceUtil.Wear<Neck>(appearance, Color.white, "chain");

            AppearanceUtil.ApplyNow(appearance);
        }
    }
}
