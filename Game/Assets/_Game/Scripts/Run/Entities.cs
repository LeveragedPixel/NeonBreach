using UnityEngine;

namespace NeonBreach
{
    /// <summary>Anything weapons can hit: enemies, data nodes, the boss.</summary>
    public class Target
    {
        public float x, y, r, hp, maxhp, hitCd;
    }

    public class Enemy : Target
    {
        public string type;
        public float speed;
        public bool isProjectile, ranged, splits, shields, shielded, bomber, summoner, noSlow;
        public bool dead_; // already counted as a kill (stops two weapons in one frame paying out twice)
        public float vx, vy, shootTimer, summonT, chill, touchCd;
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
    }

    public class Player
    {
        public float x, y, r, speed, hp, maxhp;
    }

    public class Bolt { public float x, y, vx, vy, ang, r, life, dmg; public int pierce; public System.Collections.Generic.HashSet<Target> hitSet; }
    public class Gem { public float x, y, r = 5; public bool vac, dead; }
    public class Pickup { public string type; public float x, y, r; public bool vac, dead; }
    public class Particle { public float x, y, vx, vy, life; public Color color; }
    public class Floater { public float x, y, vy, life; public string text; public Color color; public bool big; }
    public class ArcFx { public float x1, y1, x2, y2, life; }
    public class PulseFx { public float x, y, r, max, life, dmg; public bool evo; }
    public class TrailDot { public float x, y, life; }
    public class Orb { public float ang, x, y, r = 9, dmg, shieldCd; }

    public class Stats
    {
        public int projectiles = 1, orbCount, projLevel = 1, lightningLvl, pulseLvl, regen, luck;
        public float damage = 1, crit, cdr = 1, area = 1, projSpeed = 1, xpGain = 1, magnet = 1, armor, deflect;
        public bool evoProj, evoLight, evoPulse, evoOrb;

        public Stats Clone() => (Stats)MemberwiseClone();
    }
}
