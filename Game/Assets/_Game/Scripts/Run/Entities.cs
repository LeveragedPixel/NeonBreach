using System.Collections.Generic;
using UnityEngine;

namespace NeonBreach
{
    /// <summary>Anything weapons can hit: enemies, data nodes, the boss.</summary>
    public class Target
    {
        public float x, y, r, hp, maxhp, hitCd, bladeCd;
    }

    public class Enemy : Target
    {
        public string type;
        public float speed;
        public bool isProjectile, ranged, splits, shields, shielded, bomber, summoner, noSlow;
        public bool dead_; // already counted as a kill (stops two weapons in one frame paying out twice)
        public float vx, vy, shootTimer, summonT, chill, touchCd;
        public bool chilled; // enemy projectile slowed by Frost Field
    }

    public class Node : Target
    {
        public float shootTimer;
        public bool dead, active;
    }

    public class Boss : Target
    {
        public string kind;
        public float spin, shootTimer, touchCd, coreCd;
        // per-kind state (spawnBoss in the browser game)
        public float summonTimer = 6, beamTimer = 2, phaseTimer = 6, charge, chargeCd = 3, chargeDir, wallTimer = 4, growth;
        public float beamHitCd, wallHitCd;
        public int phase, coresAlive;
        public readonly List<BossBeam> beams = new();
        public readonly List<BossCore> cores = new();
        public readonly List<Wall> walls = new();
        public readonly List<Clone> clones = new();
    }

    /// <summary>Hivemind satellite core: a target of its own; the boss is shielded while any core lives.</summary>
    public class BossCore : Target { public float ang, reviveT; public bool dead; }
    public class BossBeam { public float ang, life, max, r; }
    public class Wall { public float x, y, w, ang, life, build; }
    public class Clone { public float x, y, fireT, hitCd; }

    public class Player
    {
        public float x, y, r, speed, hp, maxhp;
    }

    public class Bolt { public float x, y, vx, vy, ang, r, life, dmg; public int pierce; public HashSet<Target> hitSet; public string src = "proj"; }
    public class Gem { public float x, y, r = 5; public bool vac, dead; }
    public class Pickup { public string type; public float x, y, r; public bool vac, dead; }
    public class Particle { public float x, y, vx, vy, life; public Color color; }
    public class Floater { public float x, y, vy, life; public string text; public Color color; public bool big; }
    public class ArcFx { public float x1, y1, x2, y2, life; }
    public class PulseFx { public float x, y, r, max, life, dmg; public bool evo; }
    public class TrailDot { public float x, y, life; }
    public class Orb { public float ang, x, y, r = 9, dmg, shieldCd; }

    // ---- the 9 later weapons ----
    public class Wisp { public float x, y, vx, vy, life, dmg; }
    public class Mine { public float x, y, r = 8, arm, dmg; public bool dead; }
    public class Lance { public float ang0, sweep, dir, ang, t, reach; public bool done; public readonly Dictionary<Target, float> lastHit = new(); }
    public class Disc { public float x, y, ang, t, dmg, spin; public bool outward = true, dead; public readonly HashSet<Target> hitSet = new(); }
    public class Turret { public float x, y, life, fireT, dmg; }
    public class Hole { public float x, y, life, r, dmg, tick; public bool evo; }

    public class Stats
    {
        public int projectiles = 1, orbCount, projLevel = 1, lightningLvl, pulseLvl, regen, luck;
        public float damage = 1, crit, cdr = 1, area = 1, projSpeed = 1, xpGain = 1, magnet = 1, armor, deflect;
        public bool evoProj, evoLight, evoPulse, evoOrb;
        public int bladeLvl, wispLvl, frostLvl, mineLvl, beamLvl, scatterLvl, discLvl, turretLvl, holeLvl;
        public bool evoBlade, evoWisp, evoFrost, evoMine, evoBeam, evoScatter, evoDisc, evoTurret, evoHole;

        public Stats Clone() => (Stats)MemberwiseClone();
    }
}
