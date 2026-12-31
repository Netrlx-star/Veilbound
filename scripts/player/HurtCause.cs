namespace Veilbound.Player;

/// <summary>What hurt the hero, for "Felled by …" on the end screen, with one tip against it.</summary>
public sealed record HurtCause(string Name, string Tip)
{
    public static readonly HurtCause
        Slime = new("a Slime's leap", "It lands where you stood. Keep moving and strike after it lands."),
        Fly = new("a Fly", "It flutters about. Let it come to you and hit it on the way."),
        Chaser = new("a Chaser", "It only walks straight at you. Step back while you attack."),
        Shooter = new("a Shooter", "Touching foes hurts too. Keep a little distance."),
        ShooterShot = new("a Shooter's tear", "It raises its arm before each shot. Step aside then."),
        Charger = new("a Charger", "It rushes along rows and columns. Stand at an angle to it."),
        ChargerRush = new("a Charger's rush", "It rushes in a straight line, and deeper down once more if it missed. Step aside twice, then strike while it is dazed."),
        Turret = new("a Stone Eye", "It never moves. Attack from a distance or between its shots."),
        TurretShot = new("a Stone Eye's orb", "It fires a cross that turns. Stand between the arms."),
        Guard = new("a Grave Guard", "Nothing pushes it back. Step away from it, and strike while it rests."),
        GuardBlow = new("a Grave Guard's spade", "The arc on the floor stops turning before the blow. Walk out of it, then strike back while the Guard rests."),
        Plague = new("a poison cloud", "Plague foes leave a cloud. Walk away from the green ring."),
        Volatile = new("a bursting body", "Volatile foes swell and burst. Step back after the kill."),
        Bomb = new("your own bomb", "The blast reaches you too. Step back after placing one."),
        Unknown = new("the dark", "Watch the floor: a mark there means a hit is coming.");

    /// <summary>A boss's attack, or the touch of its body between attacks.</summary>
    public static HurtCause OfBoss(string boss, string attack)
    {
        string who = Titled(boss);
        if (string.IsNullOrEmpty(attack)) return new(who, "Its body hurts as well. Come close only while it rests.");
        attack = attack.TrimEnd('2', '3');   // the stronger forms of a later phase
        return attack switch
        {
            "crater_leap" or "twin_leap" => new($"{who}'s leap", "Leave the circle, then stay close or run far: the wave rolls outward."),
            "slab_heave" => new($"{who}'s slab", "Step out of the marked lane, or stand behind a stone."),
            "shard" => new($"{who}'s shards", "A stone that glows is about to burst. Leave it, or break it first."),
            "ember_retch" => new($"{who}'s embers", "Slip through the gap in the ring."),
            "knuckle_sweep" => new($"{who}'s sweep", "Step out of the marked arc, or go around it."),
            "cinder_rain" => new($"{who}'s cinder rain", "Each mark on the floor is a hit. Keep walking."),
            "silk_snare" => new($"{who}'s silk snare", "Webs slow you. Shoot or cut them first."),
            "spindle_spiral" => new($"{who}'s spiral", "Walk with the turn of the spiral, not against it."),
            "veil_step" => new($"{who}'s veil step", "The ring shows where the Weaver comes out and fires a fan. Be beside it, not in front."),
            "husk" => new($"{who}'s empty skin", "It lights up before it attacks. One blow or tear breaks it then."),
            "loom_lattice" => new($"{who}'s threads", "Stand between the thin lines before they snap tight."),
            "egg_clutch" => new($"{who}'s brood", "Break the egg sacs before they hatch."),
            "widows_crown" => new($"{who}'s crown", "Walk with the slow spiral and sidestep the needles."),
            "charge" or "triple_verdict" => new($"{who}'s charge", "It runs along the marked lane. Step out to the side."),
            "rings" => new($"{who}'s rings", "Each ring has a gap. It moves only a little from ring to ring."),
            "judgement_lances" => new($"{who}'s lances", "Each light on the floor is a lance. Keep walking."),
            "verdict_wall" => new($"{who}'s wall", "Find the open lane early and stay in it."),
            "last_rite" => new($"{who}'s last rite", "The gaps are wide. Move in small steps from one to the next."),
            _ when attack.Contains("sweep") => new($"{who}'s blade", "Step behind it or out of the arc. A blade can parry the gold flash."),
            _ => new($"{who}'s {attack.Replace('_', ' ')}", Unknown.Tip)
        };
    }

    // "THE SHADOW WEAVER" → "the Shadow Weaver"
    private static string Titled(string boss)
    {
        string name = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(boss.ToLowerInvariant());
        return name.StartsWith("The ") ? "the " + name[4..] : "the " + name;
    }
}
