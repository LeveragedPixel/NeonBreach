using System;
using System.Collections.Generic;
using UnityEngine;
using Rnd = UnityEngine.Random;

namespace NeonBreach
{
    public class UpgradeDef
    {
        public string id, name, desc, kind; // kind: wpn or pas
        public Func<string> lvl;
        public Func<bool> cap;
        public Action apply;
        public Func<(float now, float next)?> dmg;
    }

    public partial class Run
    {
        public List<UpgradeDef> Upgrades;
        public Action<string> OnEvolve;

        void Evo(string name)
        {
            Banner("EVOLVED: " + name, Pal.Evo); Burst(player.x, player.y, Pal.Evo, 40); AddShake(8); Sfx.Play("evolve");
            OnEvolve?.Invoke(name);
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";

        /// <summary>
        /// The browser game's UPGRADES list: all 13 weapons and all 13 passives.
        /// </summary>
        void BuildUpgrades()
        {
            Upgrades = new List<UpgradeDef>
            {
                new UpgradeDef { id = "proj", name = "Bolt Array", kind = "wpn", desc = "Extra bolt per volley. Also boosts drone damage.",
                    lvl = () => stats.evoProj ? $"Prism Array Lv {stats.projLevel} > {stats.projLevel + 1}" : stats.projLevel >= Tuning.EvoProj ? "EVOLVE > Prism Array" : $"Bolts: {stats.projectiles} > {stats.projectiles + 1}",
                    apply = () => { stats.projectiles++; stats.projLevel++; foreach (var o in orbs) o.dmg = 1 + stats.projLevel * 0.5f;
                        if (stats.projLevel >= Tuning.EvoProj && !stats.evoProj) { stats.evoProj = true; Evo("PRISM ARRAY"); } },
                    dmg = () => (stats.damage, stats.damage) },
                new UpgradeDef { id = "lightning", name = "Chain Lightning", kind = "wpn", desc = "Zaps a nearby enemy and arcs to others close by. Levels add jumps.",
                    lvl = () => stats.evoLight ? $"Tesla Storm Lv {stats.lightningLvl} > {stats.lightningLvl + 1}" : stats.lightningLvl == 0 ? "Unlock (chains 1)" : stats.lightningLvl >= Tuning.EvoLightning ? "EVOLVE > Tesla Storm" : $"Chains: {stats.lightningLvl + 1} > {stats.lightningLvl + 2}",
                    apply = () => { stats.lightningLvl++; if (stats.lightningLvl >= Tuning.EvoLightning && !stats.evoLight) { stats.evoLight = true; Evo("TESLA STORM"); } },
                    dmg = () => (2 + stats.lightningLvl, 2 + stats.lightningLvl + 1) },
                new UpgradeDef { id = "pulse", name = "Pulse Nova", kind = "wpn", desc = "A shockwave bursts from you every few seconds, hitting nearby enemies.",
                    lvl = () => stats.evoPulse ? $"Singularity Lv {stats.pulseLvl} > {stats.pulseLvl + 1}" : stats.pulseLvl == 0 ? "Unlock" : stats.pulseLvl >= Tuning.EvoPulse ? "EVOLVE > Singularity" : $"Pulse Lv {stats.pulseLvl} > {stats.pulseLvl + 1}",
                    apply = () => { stats.pulseLvl++; if (stats.pulseLvl >= Tuning.EvoPulse && !stats.evoPulse) { stats.evoPulse = true; Evo("SINGULARITY"); } },
                    dmg = () => (3 + stats.pulseLvl * 1.5f, 3 + (stats.pulseLvl + 1) * 1.5f) },
                new UpgradeDef { id = "orb", name = "Defense Drone", kind = "wpn", desc = "Orbits and damages enemies. Its aura blocks a projectile, then recharges.",
                    lvl = () => stats.evoOrb ? $"Aegis Array Lv {stats.orbCount} > {stats.orbCount + 1}" : stats.orbCount >= Tuning.EvoOrb ? "EVOLVE > Aegis Array" : $"Drones: {stats.orbCount} > {stats.orbCount + 1}",
                    apply = () => { stats.orbCount++; AddOrb(); if (stats.orbCount >= Tuning.EvoOrb && !stats.evoOrb) { stats.evoOrb = true; Evo("AEGIS ARRAY"); } },
                    dmg = () => (1 + stats.projLevel * 0.5f, 1 + stats.projLevel * 0.5f) },

                // ---- the 9 later weapons (all evolve at level 6) ----
                NewWpn("blade", "Orbital Blade", "A neon blade sweeps a wide arc around you, slicing what it passes.", "Ronin Halo", "Blade",
                    () => stats.bladeLvl, () => stats.evoBlade, () => { stats.bladeLvl++; if (stats.bladeLvl >= Tuning.EvoNew && !stats.evoBlade) { stats.evoBlade = true; Evo("RONIN HALO"); } }, l => 2 + l * 1.2f),
                NewWpn("wisp", "Homing Wisps", "Seeker sparks that curve toward enemies. More at higher levels.", "Spirit Swarm", "Wisp",
                    () => stats.wispLvl, () => stats.evoWisp, () => { stats.wispLvl++; if (stats.wispLvl >= Tuning.EvoNew && !stats.evoWisp) { stats.evoWisp = true; Evo("SPIRIT SWARM"); } }, l => 2 + l * 1.0f),
                NewWpn("frost", "Frost Field", "An aura that chills nearby enemies and slows enemy projectiles.", "Absolute Zero", "Frost",
                    () => stats.frostLvl, () => stats.evoFrost, () => { stats.frostLvl++; if (stats.frostLvl >= Tuning.EvoNew && !stats.evoFrost) { stats.evoFrost = true; Evo("ABSOLUTE ZERO"); } }, l => 0.5f + l * 0.4f),
                NewWpn("mine", "Mine Layer", "Drop proximity mines behind you as you move. Rewards kiting.", "Cluster Field", "Mine",
                    () => stats.mineLvl, () => stats.evoMine, () => { stats.mineLvl++; if (stats.mineLvl >= Tuning.EvoNew && !stats.evoMine) { stats.evoMine = true; Evo("CLUSTER FIELD"); } }, l => 3 + l * 1.4f),
                NewWpn("beam", "Beam Lance", "Pulses a short beam at enemies on a timer. More beams at Lv3/Lv5; spins at Lv5.", "Prism Storm", "",
                    () => stats.beamLvl, () => stats.evoBeam, () => { stats.beamLvl++; if (stats.beamLvl >= Tuning.EvoNew && !stats.evoBeam) { stats.evoBeam = true; Evo("PRISM STORM"); } }, l => 2 + l * 0.8f),
                NewWpn("scatter", "Scatter Burst", "A short-range shotgun spread in your facing direction. Levels add pellets + spread.", "Flak Cannon", "Scatter",
                    () => stats.scatterLvl, () => stats.evoScatter, () => { stats.scatterLvl++; if (stats.scatterLvl >= Tuning.EvoNew && !stats.evoScatter) { stats.evoScatter = true; Evo("FLAK CANNON"); } }, l => 2 + l * 0.8f),
                NewWpn("disc", "Boomerang Disc", "A glaive that flies out and returns, slicing both ways. Levels add discs.", "Storm Discs", "Disc",
                    () => stats.discLvl, () => stats.evoDisc, () => { stats.discLvl++; if (stats.discLvl >= Tuning.EvoNew && !stats.evoDisc) { stats.evoDisc = true; Evo("STORM DISCS"); } }, l => 2 + l * 0.7f),
                NewWpn("turret", "Turret Drone", "Deploy auto-turrets that fire at enemies before expiring. Levels deploy more.", "War Platform", "Turret",
                    () => stats.turretLvl, () => stats.evoTurret, () => { stats.turretLvl++; if (stats.turretLvl >= Tuning.EvoNew && !stats.evoTurret) { stats.evoTurret = true; Evo("WAR PLATFORM"); } }, l => 2 + l),
                NewWpn("hole", "Black Hole", "Spawns a singularity that pulls in and crushes nearby enemies. Levels grow its reach.", "Event Horizon", "Hole",
                    () => stats.holeLvl, () => stats.evoHole, () => { stats.holeLvl++; if (stats.holeLvl >= Tuning.EvoNew && !stats.evoHole) { stats.evoHole = true; Evo("EVENT HORIZON"); } }, l => 1 + l * 0.5f),

                // ---- passives ----
                new UpgradeDef { id = "damage", name = "Weapon Power", kind = "pas", desc = "All weapons hit harder.",
                    lvl = () => $"Dmg: {stats.damage} > {stats.damage + 1}", apply = () => stats.damage++ },
                new UpgradeDef { id = "crit", name = "Targeting", kind = "pas", desc = "Chance for hits to deal double damage.",
                    lvl = () => stats.crit >= 0.6f ? "MAXED" : $"Crit: {Pct(stats.crit)} > {Pct(stats.crit + 0.08f)}", cap = () => stats.crit >= 0.6f, apply = () => stats.crit = Mathf.Min(0.6f, stats.crit + 0.08f) },
                new UpgradeDef { id = "cdr", name = "Overclock", kind = "pas", desc = "All weapons fire faster.",
                    lvl = () => stats.cdr <= 0.5f ? "MAXED" : $"Rate: {Pct(1 - stats.cdr)} > {Pct(1 - stats.cdr * 0.9f)}", cap = () => stats.cdr <= 0.5f, apply = () => stats.cdr = Mathf.Max(0.5f, stats.cdr * 0.9f) },
                new UpgradeDef { id = "area", name = "Amplitude", kind = "pas", desc = "Bigger blast, blade, frost, and pulse radius.",
                    lvl = () => stats.area >= 2 ? "MAXED" : $"Area: {Pct(stats.area)} > {Pct(stats.area + 0.15f)}", cap = () => stats.area >= 2, apply = () => stats.area = Mathf.Min(2, stats.area + 0.15f) },
                new UpgradeDef { id = "pspeed", name = "Muzzle Velocity", kind = "pas", desc = "Bolts and shots travel faster.",
                    lvl = () => stats.projSpeed >= 2 ? "MAXED" : $"Speed: {Pct(stats.projSpeed)} > {Pct(stats.projSpeed + 0.2f)}", cap = () => stats.projSpeed >= 2, apply = () => stats.projSpeed = Mathf.Min(2, stats.projSpeed + 0.2f) },
                new UpgradeDef { id = "xp", name = "Data Sync", kind = "pas", desc = "Gain more XP from every pickup.",
                    lvl = () => stats.xpGain >= 2 ? "MAXED" : $"XP: {Pct(stats.xpGain)} > {Pct(stats.xpGain + 0.2f)}", cap = () => stats.xpGain >= 2, apply = () => stats.xpGain = Mathf.Min(2, stats.xpGain + 0.2f) },
                new UpgradeDef { id = "magnet", name = "Tractor Field", kind = "pas", desc = "Wider pickup range for gems and items.",
                    lvl = () => stats.magnet >= 2.5f ? "MAXED" : $"Range: {Pct(stats.magnet)} > {Pct(stats.magnet + 0.3f)}", cap = () => stats.magnet >= 2.5f, apply = () => stats.magnet = Mathf.Min(2.5f, stats.magnet + 0.3f) },
                new UpgradeDef { id = "luck", name = "Fortune", kind = "pas", desc = "Better chance for good drops.",
                    lvl = () => stats.luck >= 5 ? "MAXED" : $"Luck: {stats.luck} > {stats.luck + 1}", cap = () => stats.luck >= 5, apply = () => stats.luck++ },
                new UpgradeDef { id = "speed", name = "Servo Boost", kind = "pas", desc = "Run faster. Easier to kite the swarm.",
                    lvl = () => $"Speed: {Mathf.RoundToInt(player.speed)} > {Mathf.RoundToInt(player.speed + 20)}", apply = () => player.speed += 20 },
                new UpgradeDef { id = "armor", name = "Plating", kind = "pas", desc = "Reduce all incoming damage by a percentage (caps at 50%).",
                    lvl = () => stats.armor >= 0.5f ? "MAXED (50%)" : $"Damage taken -{Pct(stats.armor)} > -{Pct(Mathf.Min(0.5f, stats.armor + 0.1f))}", cap = () => stats.armor >= 0.5f, apply = () => stats.armor = Mathf.Min(0.5f, stats.armor + 0.1f) },
                new UpgradeDef { id = "deflect", name = "Deflector", kind = "pas", desc = "Chance to completely negate an incoming hit (caps at 40%).",
                    lvl = () => stats.deflect >= 0.4f ? "MAXED (40%)" : $"Dodge {Pct(stats.deflect)} > {Pct(Mathf.Min(0.4f, stats.deflect + 0.08f))}", cap = () => stats.deflect >= 0.4f, apply = () => stats.deflect = Mathf.Min(0.4f, stats.deflect + 0.08f) },
                new UpgradeDef { id = "maxhp", name = "Max Integrity", kind = "pas", desc = "+25 max HP and restore to full.",
                    lvl = () => $"HP: {player.maxhp} > {player.maxhp + 25}", apply = () => { player.maxhp += 25; player.hp = player.maxhp; } },
                new UpgradeDef { id = "regen", name = "Nanite Regen", kind = "pas", desc = "Slowly recover integrity over time.",
                    lvl = () => stats.regen >= 8 ? "MAXED" : stats.regen == 0 ? "Unlock (+1/s)" : $"Regen: {stats.regen}/s > {stats.regen + 1}/s", cap = () => stats.regen >= 8, apply = () => stats.regen++ },
            };
        }

        /// <summary>One of the 9 later weapons: same card text pattern and per-hit damage formula as the browser (weaponDmg).</summary>
        UpgradeDef NewWpn(string id, string name, string desc, string evoName, string label, Func<int> lv, Func<bool> evo, Action apply, Func<int, float> dmgAt)
        {
            string pre = label.Length > 0 ? label + " " : "";
            return new UpgradeDef
            {
                id = id, name = name, kind = "wpn", desc = desc, apply = apply,
                lvl = () => { int l = lv(); return evo() ? $"{evoName} Lv {l} > {l + 1}" : l == 0 ? "Unlock" : l >= Tuning.EvoNew ? "EVOLVE > " + evoName : $"{pre}Lv {l} > {l + 1}"; },
                dmg = () => (Mathf.Round(dmgAt(lv()) * 10) / 10f, Mathf.Round(dmgAt(lv() + 1) * 10) / 10f),
            };
        }

        public int WeaponLevel(string id) => id switch
        {
            "proj" => stats.projLevel, "lightning" => stats.lightningLvl, "pulse" => stats.pulseLvl, "orb" => stats.orbCount,
            "blade" => stats.bladeLvl, "wisp" => stats.wispLvl, "frost" => stats.frostLvl, "mine" => stats.mineLvl, "beam" => stats.beamLvl,
            "scatter" => stats.scatterLvl, "disc" => stats.discLvl, "turret" => stats.turretLvl, "hole" => stats.holeLvl, _ => 0,
        };

        bool IsOwned(UpgradeDef u) => u.kind == "wpn" && (u.id == "proj" || WeaponLevel(u.id) > 0);

        /// <summary>3 different upgrades, weighted: owned weapons x3, new weapons x2, passives x1 (drawUpgradeCards).</summary>
        public List<UpgradeDef> RollCards()
        {
            var weighted = new List<UpgradeDef>();
            foreach (var u in Upgrades)
            {
                if (u.cap != null && u.cap()) continue;
                int w = u.kind == "wpn" ? (IsOwned(u) ? 3 : 2) : 1;
                for (int k = 0; k < w; k++) weighted.Add(u);
            }
            var pick = new List<UpgradeDef>(); int guard = 0;
            while (pick.Count < 3 && guard++ < 200 && weighted.Count > 0)
            {
                var u = weighted[Rnd.Range(0, weighted.Count)];
                if (!pick.Contains(u)) pick.Add(u);
            }
            return pick;
        }

        public int rerollCount;
        public int RerollCost => Tuning.RerollBase * (rerollCount + 1); // 5, 10, 15...

        public void Choose(UpgradeDef u)
        {
            u.apply();
            if (u.id != "maxhp") player.hp = Mathf.Min(player.maxhp, player.hp + 8);
            pickCounts[u.id] = pickCounts.TryGetValue(u.id, out var c) ? c + 1 : 1;
            Burst(player.x, player.y, LV.accent, 16);
            pendingLevelUps = Mathf.Max(0, pendingLevelUps - 1);
        }
    }
}
