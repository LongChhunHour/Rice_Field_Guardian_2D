using System.Collections.Generic;
using UnityEngine;

// All the game-design numbers and the educational text for the Farm levels live here,
// so balancing or translating the game never means touching the gameplay code.

public enum PestKind { Ant, Aphid, Snail, Grasshopper, Armyworm, Rat }
public enum AllyKind { Ladybug, Frog, Spider, Scarecrow, Crow, Duck }
public enum CropKind { Rice, Corn, Cabbage, Chili }

public class PestDef
{
    public PestKind kind;
    public string name, anim;
    public Vector2 size;          // UI units (1 tile = 160)
    public bool flip;             // art faces right and must be mirrored to walk left
    public float hp, speed, bite, armor = 1f;
    public int reward, jumps;
    public float animFps = 12f;
    public string fact, tip;
}

public class AllyDef
{
    public AllyKind kind;
    public string name, anim, role;
    public Vector2 size;
    public int cost;
    public float cooldown, hp, range, damage, interval;
    public float animFps = 12f;
    public string fact;
}

public class CropDef
{
    public CropKind kind;
    public string name, id;
    public float stageSeconds;    // time to advance one growth stage
    public int value;             // grain earned per harvest
    public float hp = 100f;
    public string fact;
}

public class Question
{
    public string question, explanation;
    public string[] answers;      // answers[0] is the correct one; shuffled on screen
    public Question(string q, string[] a, string e) { question = q; answers = a; explanation = e; }
}

public class SpawnGroup
{
    public PestKind kind;
    public int count;
    public float interval;        // seconds between pests of this group
    public float delay;           // seconds after the wave starts
    public SpawnGroup(PestKind k, int n, float every, float after = 0f) { kind = k; count = n; interval = every; delay = after; }
}

public class WaveDef
{
    public string banner;
    public SpawnGroup[] groups;
    public WaveDef(string b, params SpawnGroup[] g) { banner = b; groups = g; }
}

public class LevelDef
{
    public string title, subtitle, map;
    public CropKind[] lanes;
    public AllyKind[] allies;
    public int startGrain, hearts;
    public float hpScale = 1f;
    public int[] quizAfterWave;   // wave indices (0-based) followed by a quiz
    public WaveDef[] waves;
    public string[] tutorial;     // hint lines shown at the start
}

public static class FarmData
{
    public static readonly Dictionary<PestKind, PestDef> Pests = new Dictionary<PestKind, PestDef>
    {
        { PestKind.Ant, new PestDef { kind = PestKind.Ant, name = "Fire Ant", anim = "pest_ant", size = new Vector2(120, 118), flip = true,
            hp = 40, speed = 38, bite = 10, reward = 5,
            fact = "Some ants 'farm' aphids like tiny cows: they guard them and drink the sweet honeydew the aphids make.",
            tip = "Weak alone, but they come in long lines. Ladybugs and frogs handle them well." } },
        { PestKind.Aphid, new PestDef { kind = PestKind.Aphid, name = "Aphid", anim = "pest_aphid", size = new Vector2(64, 52),
            hp = 15, speed = 30, bite = 5, reward = 2, animFps = 6,
            fact = "Aphids are born already pregnant! One aphid can become thousands in a few weeks, which is why their natural enemies matter so much.",
            tip = "Tiny but they swarm. A ladybug eats them three times faster than anything else." } },
        { PestKind.Snail, new PestDef { kind = PestKind.Snail, name = "Golden Apple Snail", anim = "pest_snail", size = new Vector2(140, 82), flip = true,
            hp = 90, speed = 16, bite = 12, armor = 0.6f, reward = 8,
            fact = "Golden apple snails can eat a whole young rice plant overnight. They lay bright pink eggs on stems above the water.",
            tip = "The shell blocks 40% of damage. Ducks swallow snails whole!" } },
        { PestKind.Grasshopper, new PestDef { kind = PestKind.Grasshopper, name = "Grasshopper", anim = "pest_grasshopper", size = new Vector2(150, 110), flip = true,
            hp = 50, speed = 34, bite = 10, reward = 8, jumps = 1,
            fact = "Grasshoppers can leap about 20 times their own body length. When millions swarm together they are called locusts.",
            tip = "Jumps over the first ally in its way. Crows love to snack on grasshoppers." } },
        { PestKind.Armyworm, new PestDef { kind = PestKind.Armyworm, name = "Fall Armyworm", anim = "pest_armyworm", size = new Vector2(144, 64),
            hp = 220, speed = 14, bite = 16, reward = 15, animFps = 4,
            fact = "Fall armyworms eat more than 80 kinds of plants. Their moths can fly hundreds of kilometres in one night to find new fields.",
            tip = "Slow and very tough. Block it with a scarecrow and let crows peck it down." } },
        { PestKind.Rat, new PestDef { kind = PestKind.Rat, name = "Rice-field Rat", anim = "pest_rat", size = new Vector2(160, 88),
            hp = 380, speed = 42, bite = 30, reward = 25, animFps = 8,
            fact = "Rats eat millions of tonnes of rice every year. Farmers put up perches for barn owls: one owl family can eat thousands of rats a year.",
            tip = "Fast, tough and hungry. Slow it with spider webs and stack your strongest allies." } },
    };

    public static readonly Dictionary<AllyKind, AllyDef> Allies = new Dictionary<AllyKind, AllyDef>
    {
        { AllyKind.Ladybug, new AllyDef { kind = AllyKind.Ladybug, name = "Ladybug", anim = "ally_ladybug", size = new Vector2(84, 68),
            cost = 25, cooldown = 5, hp = 70, range = 230, damage = 7, interval = 0.4f, animFps = 6, role = "Fast biter. x3 damage to aphids.",
            fact = "One ladybug can eat about 5,000 aphids in its lifetime. Farmers sometimes buy ladybugs by the bucket!" } },
        { AllyKind.Frog, new AllyDef { kind = AllyKind.Frog, name = "Rice Frog", anim = "ally_frog", size = new Vector2(150, 74),
            cost = 50, cooldown = 8, hp = 120, range = 250, damage = 40, interval = 1.0f, animFps = 40, role = "Swallows small pests whole, then digests.",
            fact = "A single frog can eat more than 100 insects in one night. Healthy paddies full of frogs need far fewer pesticides." } },
        { AllyKind.Spider, new AllyDef { kind = AllyKind.Spider, name = "Wolf Spider", anim = "ally_spider", size = new Vector2(130, 92),
            cost = 75, cooldown = 8, hp = 90, range = 1150, damage = 12, interval = 1.6f, animFps = 18, role = "Long-range webs that slow pests.",
            fact = "Wolf spiders don't build webs to wait, they hunt! One can eat 5 to 15 rice planthoppers a day." } },
        { AllyKind.Scarecrow, new AllyDef { kind = AllyKind.Scarecrow, name = "Scarecrow", anim = "ally_scarecrow", size = new Vector2(96, 150),
            cost = 50, cooldown = 15, hp = 500, range = 0, damage = 0, interval = 1, animFps = 10, role = "Tough wall. Pests stop to chew it.",
            fact = "People have used scarecrows for over 3,000 years. Ancient Egyptian farmers set them up along the river Nile." } },
        { AllyKind.Crow, new AllyDef { kind = AllyKind.Crow, name = "Crow", anim = "ally_crow", size = new Vector2(130, 120),
            cost = 100, cooldown = 12, hp = 110, range = 1600, damage = 36, interval = 2.2f, animFps = 14, role = "Strong long-range peck. Loves grasshoppers & worms.",
            fact = "Crows are so clever they can recognise individual human faces, and they gobble up grasshoppers and caterpillars." } },
        { AllyKind.Duck, new AllyDef { kind = AllyKind.Duck, name = "Paddy Duck", anim = "ally_duck", size = new Vector2(128, 120),
            cost = 125, cooldown = 15, hp = 180, range = 160, damage = 30, interval = 0.7f, animFps = 5, role = "Patrols its tile, eats snails & aphids whole.",
            fact = "In rice-duck farming (popular in Japan, China and Southeast Asia) ducks swim through the paddy eating weeds and snails, and their droppings feed the rice." } },
    };

    public static readonly Dictionary<CropKind, CropDef> Crops = new Dictionary<CropKind, CropDef>
    {
        { CropKind.Rice, new CropDef { kind = CropKind.Rice, name = "Rice", id = "rice", stageSeconds = 7, value = 20,
            fact = "Rice feeds more than half of the people on Earth. Paddies are flooded because rice copes with standing water but most weeds don't." } },
        { CropKind.Corn, new CropDef { kind = CropKind.Corn, name = "Corn", id = "corn", stageSeconds = 10, value = 35,
            fact = "Every strand of corn silk leads to one kernel. Pollen has to land on each silk, or that kernel never grows!" } },
        { CropKind.Cabbage, new CropDef { kind = CropKind.Cabbage, name = "Cabbage", id = "cabbage", stageSeconds = 5, value = 15,
            fact = "A cabbage is about 92% water. It grows fast in cool weather, and aphids love its soft leaves." } },
        { CropKind.Chili, new CropDef { kind = CropKind.Chili, name = "Chili", id = "chili", stageSeconds = 9, value = 30,
            fact = "Chili heat comes from capsaicin. Birds can't feel it, so they happily eat chilies and spread the seeds far away." } },
    };

    public static readonly Question[] Quiz =
    {
        new Question("Which animal do rice-duck farmers use to eat snails and weeds?", new[] { "Ducks", "Crows", "Rats" },
            "Ducks paddle through the paddy eating snails and weeds, and their droppings fertilise the rice."),
        new Question("About how many aphids can one ladybug eat in its lifetime?", new[] { "About 5,000", "About 50", "About 500" },
            "Ladybugs (and their larvae) are aphid-eating machines, which makes them a farmer's friend."),
        new Question("Why do farmers flood rice paddies?", new[] { "To stop weeds growing", "To keep the rice warm", "So fish can visit" },
            "Rice copes with standing water but most weeds don't, so flooding is natural weed control."),
        new Question("What do frogs in a rice field mostly eat?", new[] { "Insects", "Rice grains", "Leaves" },
            "Frogs eat huge numbers of insects, including many crop pests."),
        new Question("Which animal is a natural hunter of field rats?", new[] { "Barn owl", "Ladybug", "Snail" },
            "Many farms put up owl boxes. One barn owl family can eat thousands of rodents a year."),
        new Question("What is corn silk for?", new[] { "Catching pollen, one strand per kernel", "Drinking water", "Scaring birds" },
            "Each silk strand is connected to one kernel. No pollen on the silk means no kernel."),
        new Question("What makes chili peppers taste hot?", new[] { "Capsaicin", "Sugar", "Salt" },
            "Capsaicin tricks our heat sensors. Birds can't feel it at all!"),
        new Question("Using animals to control pests instead of chemicals is called...", new[] { "Biological control", "Crop rotation", "Irrigation" },
            "Biological control uses predators like frogs, spiders, ladybugs and ducks to keep pests in check."),
        new Question("Which pest do some ants 'farm' for sweet honeydew?", new[] { "Aphids", "Snails", "Grasshoppers" },
            "Ants protect aphids from predators and 'milk' them for honeydew."),
        new Question("About how many people rely on rice as a main food?", new[] { "More than half the world", "About 1 in 100", "Only farmers" },
            "Rice is the main food for more than half of the people on Earth, mostly in Asia and Africa."),
        new Question("Why do farmers change which crop grows in a field each year?", new[] { "It keeps soil healthy and breaks pest cycles", "Crops get bored", "To confuse the birds" },
            "Crop rotation stops pests that love one crop from building up, and different crops use different nutrients."),
        new Question("How do golden apple snails harm rice?", new[] { "They eat young seedlings", "They drink the water", "They dig tunnels" },
            "They munch tender young rice plants, which is why seedlings need protecting."),
        new Question("About how much of a cabbage is water?", new[] { "About 92%", "About 30%", "About 60%" },
            "Cabbages are mostly water, which is why they are so crunchy."),
        new Question("Which insect can jump about 20 times its body length?", new[] { "Grasshopper", "Aphid", "Ant" },
            "Big back legs act like springs, launching grasshoppers far away from danger."),
        new Question("Why are spiders good for a rice field?", new[] { "They eat lots of pest insects", "They eat the rice", "They make it rain" },
            "Rice fields can hold thousands of spiders per hectare, eating planthoppers and moths."),
    };

    public static readonly LevelDef[] Levels =
    {
        null,
        // Level 1: GameScene_easy. A gentle first season that teaches one idea per wave.
        new LevelDef
        {
            title = "Spring Planting", subtitle = "A calm morning. Perfect for learning the ropes!", map = "map_spring",
            lanes = new[] { CropKind.Rice, CropKind.Cabbage, CropKind.Rice, CropKind.Corn, CropKind.Rice },
            allies = new[] { AllyKind.Ladybug, AllyKind.Frog, AllyKind.Scarecrow, AllyKind.Spider },
            startGrain = 150, hearts = 3, hpScale = 0.85f, quizAfterWave = new[] { 1 },
            tutorial = new[]
            {
                "Pick the Frog card, then tap a paddy tile to place it in a lane.",
                "Crops sparkle when they are ripe. Tap them to collect grain!",
                "Ladybugs are cheap and eat aphids three times faster than anyone else.",
            },
            waves = new[]
            {
                new WaveDef("Wave 1: A few curious ants", new SpawnGroup(PestKind.Ant, 3, 9f, 8f)),
                new WaveDef("Wave 2: Aphids on the cabbage", new SpawnGroup(PestKind.Aphid, 6, 2.5f, 2f), new SpawnGroup(PestKind.Ant, 2, 8f, 8f)),
                new WaveDef("Wave 3: A slow, slimy snail", new SpawnGroup(PestKind.Snail, 2, 12f), new SpawnGroup(PestKind.Ant, 4, 5f, 5f)),
                new WaveDef("Final wave: Spring rush!", new SpawnGroup(PestKind.Ant, 6, 3.5f), new SpawnGroup(PestKind.Aphid, 8, 1.6f, 5f),
                    new SpawnGroup(PestKind.Snail, 2, 9f, 10f)),
            },
        },
        // Level 2: GameScene_medium
        new LevelDef
        {
            title = "Monsoon Paddies", subtitle = "The rains are here and so are the bugs!", map = "map_monsoon",
            lanes = new[] { CropKind.Rice, CropKind.Corn, CropKind.Rice, CropKind.Cabbage, CropKind.Rice },
            allies = new[] { AllyKind.Ladybug, AllyKind.Frog, AllyKind.Spider, AllyKind.Scarecrow, AllyKind.Crow, AllyKind.Duck },
            startGrain = 100, hearts = 3, quizAfterWave = new[] { 1, 3 },
            tutorial = new[]
            {
                "Crops sparkle when they are ripe. Tap them to harvest grain!",
                "Pick an ally card, then tap a paddy tile to place it.",
                "Pests eat your crops and then sneak into the barn. Don't lose all 3 hearts!",
            },
            waves = new[]
            {
                new WaveDef("Wave 1: A few scouts", new SpawnGroup(PestKind.Ant, 4, 6f, 4f), new SpawnGroup(PestKind.Aphid, 3, 2f, 18f)),
                new WaveDef("Wave 2: Slimy visitors", new SpawnGroup(PestKind.Ant, 5, 4.5f), new SpawnGroup(PestKind.Snail, 2, 9f, 6f), new SpawnGroup(PestKind.Aphid, 3, 1.5f, 14f)),
                new WaveDef("Wave 3: Hop, hop, hop!", new SpawnGroup(PestKind.Grasshopper, 4, 6f), new SpawnGroup(PestKind.Ant, 5, 4f, 3f), new SpawnGroup(PestKind.Snail, 2, 8f, 10f)),
                new WaveDef("Wave 4: Aphid swarm", new SpawnGroup(PestKind.Aphid, 12, 1.2f), new SpawnGroup(PestKind.Snail, 3, 7f, 4f), new SpawnGroup(PestKind.Grasshopper, 3, 6f, 8f)),
                new WaveDef("Wave 5: The armyworms march", new SpawnGroup(PestKind.Armyworm, 2, 10f), new SpawnGroup(PestKind.Ant, 8, 3f, 2f), new SpawnGroup(PestKind.Grasshopper, 4, 5f, 6f)),
                new WaveDef("Final wave: Monsoon swarm!", new SpawnGroup(PestKind.Ant, 10, 2.2f), new SpawnGroup(PestKind.Aphid, 12, 1.0f, 4f),
                    new SpawnGroup(PestKind.Snail, 4, 5f, 2f), new SpawnGroup(PestKind.Grasshopper, 5, 4f, 6f), new SpawnGroup(PestKind.Armyworm, 3, 7f, 10f)),
            },
        },
        // Level 3: GameScene_hard
        new LevelDef
        {
            title = "Harvest Dusk", subtitle = "The rice is golden. Everything wants a bite.", map = "map_harvest",
            lanes = new[] { CropKind.Chili, CropKind.Rice, CropKind.Corn, CropKind.Rice, CropKind.Cabbage },
            allies = new[] { AllyKind.Ladybug, AllyKind.Frog, AllyKind.Spider, AllyKind.Scarecrow, AllyKind.Crow, AllyKind.Duck },
            startGrain = 125, hearts = 3, hpScale = 1.15f, quizAfterWave = new[] { 1, 3, 5 },
            tutorial = new[]
            {
                "Field rats come out at dusk. They are fast and very hungry!",
                "Slow them with spider webs and block them with scarecrows.",
            },
            waves = new[]
            {
                new WaveDef("Wave 1: Evening patrol", new SpawnGroup(PestKind.Ant, 5, 5f, 3f), new SpawnGroup(PestKind.Aphid, 5, 3f, 16f)),
                new WaveDef("Wave 2: Shells and legs", new SpawnGroup(PestKind.Snail, 4, 6f), new SpawnGroup(PestKind.Grasshopper, 4, 5f, 4f), new SpawnGroup(PestKind.Ant, 4, 3f, 8f)),
                new WaveDef("Wave 3: Armyworm column", new SpawnGroup(PestKind.Armyworm, 3, 8f), new SpawnGroup(PestKind.Aphid, 9, 1.2f, 5f), new SpawnGroup(PestKind.Ant, 6, 3f, 10f)),
                new WaveDef("Wave 4: Something squeaks...", new SpawnGroup(PestKind.Rat, 1, 1f, 6f), new SpawnGroup(PestKind.Grasshopper, 6, 4f), new SpawnGroup(PestKind.Snail, 3, 6f, 8f)),
                new WaveDef("Wave 5: Night feast", new SpawnGroup(PestKind.Rat, 2, 12f, 4f), new SpawnGroup(PestKind.Armyworm, 3, 7f), new SpawnGroup(PestKind.Ant, 10, 2f, 2f)),
                new WaveDef("Wave 6: Locust cloud", new SpawnGroup(PestKind.Grasshopper, 12, 1.8f), new SpawnGroup(PestKind.Aphid, 12, 1f, 6f), new SpawnGroup(PestKind.Rat, 1, 1f, 15f)),
                new WaveDef("Final wave: The great harvest raid!", new SpawnGroup(PestKind.Rat, 3, 9f, 6f), new SpawnGroup(PestKind.Armyworm, 4, 6f),
                    new SpawnGroup(PestKind.Snail, 5, 4f, 3f), new SpawnGroup(PestKind.Grasshopper, 8, 2.5f, 4f), new SpawnGroup(PestKind.Ant, 12, 1.6f, 2f), new SpawnGroup(PestKind.Aphid, 15, 0.8f, 8f)),
            },
        },
    };

    public static LevelDef GetLevel(int number)
    {
        if (number < 0 || number >= Levels.Length || Levels[number] == null) return Levels[2];
        return Levels[number];
    }
}
