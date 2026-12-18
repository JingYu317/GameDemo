using UnityEngine;

namespace NightShift
{
    public static partial class DemoVisualFactory
    {
        private static void CreateFreightDeck(Transform yard)
        {
            var baseSlab = Part(yard, "Foundry slab", "cube", new Vector3(0, -.22f, 1),
                new Vector3(104, .43f, 84), "concrete");
            Surface(baseSlab, PlantFinish("rail embankment", 0x71717A, 0f, .14f));
            var paving = Part(yard, "Poured concrete", "surface", new Vector3(0, .01f, 1),
                new Vector3(39, 1, 30), "apron");
            var finish = PlantFinish("rail yard paving", 0xA59BA4, .026f, .23f);
            BindConcretePatina(finish);
            finish.SetFloat("_FactoryDeck", 1);
            finish.SetVector("_DeckSpacing", new Vector4(3.25f, 3.6f, 1.3f, .4f));
            Surface(paving, finish);

            // Lane paint sits below the rail heads and points away from the shunting route.
            var lines = Node(yard, "Service lane paint", Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -11.4f + i * 1.96f;
                    Part(lines, "Shoulder stripe", "cube", new Vector3(side * 5.8f, .017f, z),
                        new Vector3(.072f, .007f, 1.3f), "paint");
                    Part(lines, "Apron boundary", "cube", new Vector3(side * 14.4f, .017f, z),
                        new Vector3(.155f, .007f, 1.32f), "ochre");
                }
                var arrow = new FloorStamp(lines, "Service direction", 12);
                arrow.Show(new Vector3(side * 7.45f, .029f, -8.85f), Vector3.forward, 1.8f, 2.35f,
                    new Color32(221, 164, 87, 190));
            }
        }

        private static void DressFreightBoundary(Transform yard)
        {
            YardPlanting.Border(yard, new Vector3(-18.1f, .025f, -12.6f), Vector3.forward, 26f, 19, 607);
            YardPlanting.Border(yard, new Vector3(18.25f, .025f, -12.6f), Vector3.forward, 25f, 17, 199);
            YardPlanting.Border(yard, new Vector3(-17.1f, .03f, -14.05f), Vector3.right, 12.7f, 9, 340);
            YardPlanting.Border(yard, new Vector3(5.5f, .024f, -14.05f), Vector3.right, 11.2f, 8, 570);
            YardPlanting.Border(yard, new Vector3(-14, 0, 16.15f), Vector3.right, 22f, 16, 763);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int section = 0; section < 2; section++)
                {
                    float x = side * (7.9f + 6.3f * section);
                    var barrier = Node(yard, "Service rail", new Vector3(x, 0f, -13.15f));
                    Part(barrier, "Curb", "bevel", new Vector3(0, .085f, 0),
                        new Vector3(5.82f, .17f, .44f), "steel");
                    Part(barrier, "Rail", "bevel", new Vector3(0, .78f, 0),
                        new Vector3(5.75f, .18f, .22f), "oxide");
                    Part(barrier, "Reflector", "bevel", new Vector3(0, .78f, .119f),
                        new Vector3(.51f, .067f, .026f), "ochre");
                    for (int post = -1; post <= 1; post += 2)
                    {
                        Part(barrier, "Upright", "bevel", new Vector3(post * 2.72f, .47f, 0),
                            new Vector3(.26f, .90f, .35f), "marine");
                        Part(barrier, "Post foot", "bevel", new Vector3(post * 2.72f, .133f, 0),
                            new Vector3(.47f, .18f, .54f), "steel");
                    }
                }
            }
        }
    }
}
