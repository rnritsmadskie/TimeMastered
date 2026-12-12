using System;
using System.Linq;
using BTD_Mod_Helper;
using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.Enums;
using BTD_Mod_Helper.Api.ModOptions;
using BTD_Mod_Helper.Api.Towers;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Attack;
using Il2CppAssets.Scripts.Models.Towers.Filters;
using Il2CppAssets.Scripts.Models.Towers.Projectiles.Behaviors;
using Il2CppAssets.Scripts.Models.TowerSets;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(TimeMastered.TimeMasteredMod), "Time Mastered", "1.0.0", "Creator")]
[assembly: MelonGame("Ninja Kiwi", "BloonsTD6")]

namespace TimeMastered;

public class TimeMasteredMod : BloonsTD6Mod
{
    private static float lockedLives = -1f;

    private static readonly ModSettingBool ShowOnScreenBar = new(true)
    {
        displayName = "Show On-Screen Round Control Bar When Time Mastered Is Placed"
    };

    private static readonly ModSettingHotkey Minus100Key = new(KeyCode.Keypad1) { displayName = "Rewind -100 Rounds" };
    private static readonly ModSettingHotkey Minus10Key = new(KeyCode.Keypad2) { displayName = "Rewind -10 Rounds" };
    private static readonly ModSettingHotkey Minus1Key = new(KeyCode.Keypad3) { displayName = "Rewind -1 Round" };
    private static readonly ModSettingHotkey Plus1Key = new(KeyCode.Keypad4) { displayName = "Skip +1 Round" };
    private static readonly ModSettingHotkey Plus10Key = new(KeyCode.Keypad5) { displayName = "Skip +10 Rounds" };
    private static readonly ModSettingHotkey Plus100Key = new(KeyCode.Keypad6) { displayName = "Skip +100 Rounds" };

    public override void OnMatchStart()
    {
        lockedLives = -1f;
    }

    public override void OnUpdate()
    {
        if (InGame.instance == null || InGame.instance.bridge == null)
        {
            lockedLives = -1f;
            return;
        }

        if (!IsTimeMasterPlaced())
        {
            lockedLives = -1f;
            return;
        }

        // Infinite Lives Aura while Time Master is on the map
        var sim = InGame.instance.bridge.Simulation;
        if (sim != null)
        {
            if (lockedLives < 0f)
                lockedLives = Mathf.Max((float)sim.Health, (float)sim.MaxHealth);

            if (sim.Health < lockedLives)
                sim.Health = lockedLives;
        }

        // Hotkey triggers
        if (Minus100Key.JustPressed()) ChangeRound(-100);
        if (Minus10Key.JustPressed()) ChangeRound(-10);
        if (Minus1Key.JustPressed()) ChangeRound(-1);
        if (Plus1Key.JustPressed()) ChangeRound(1);
        if (Plus10Key.JustPressed()) ChangeRound(10);
        if (Plus100Key.JustPressed()) ChangeRound(100);
    }

    public override void OnGUI()
    {
        if (!ShowOnScreenBar || InGame.instance == null || InGame.instance.bridge == null) return;
        if (!IsTimeMasterPlaced()) return;

        int currentRound = InGame.instance.bridge.GetCurrentRound() + 1;
        float barWidth = 555f;
        float barHeight = 42f;
        float x = (Screen.width - barWidth) * 0.5f;
        float y = 12f;

        GUI.Box(new Rect(x - 8f, y - 6f, barWidth + 16f, barHeight + 12f), "");
        GUI.Label(new Rect(x + 8f, y + 10f, 150f, 24f), $"TIME MASTERED | R{currentRound}");

        float btnX = x + 160f;
        float btnW = 60f;

        if (GUI.Button(new Rect(btnX, y + 4f, btnW, 34f), "-100")) ChangeRound(-100);
        btnX += btnW + 5f;
        if (GUI.Button(new Rect(btnX, y + 4f, btnW, 34f), "-10")) ChangeRound(-10);
        btnX += btnW + 5f;
        if (GUI.Button(new Rect(btnX, y + 4f, btnW, 34f), "-1")) ChangeRound(-1);
        btnX += btnW + 8f;
        if (GUI.Button(new Rect(btnX, y + 4f, btnW, 34f), "+1")) ChangeRound(1);
        btnX += btnW + 5f;
        if (GUI.Button(new Rect(btnX, y + 4f, btnW, 34f), "+10")) ChangeRound(10);
        btnX += btnW + 5f;
        if (GUI.Button(new Rect(btnX, y + 4f, btnW, 34f), "+100")) ChangeRound(100);
    }

    private static bool IsTimeMasterPlaced()
    {
        try
        {
            string targetId = ModContent.TowerID<TimeMasterTower>();
            return InGame.instance.GetTowers()
                .Any(t => t?.towerModel != null && t.towerModel.baseId == targetId);
        }
        catch
        {
            return false;
        }
    }

    private static void ChangeRound(int delta)
    {
        try
        {
            var bridge = InGame.instance?.bridge;
            if (bridge == null) return;

            int currentIndex = bridge.GetCurrentRound();
            int targetIndex = Math.Max(0, currentIndex + delta);

            bridge.SetRound(targetIndex);
            MelonLogger.Msg($"[Time Mastered] Warped to Round {targetIndex + 1}!");
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[Time Mastered] Round warp note: {ex.Message}");
        }
    }
}

public class TimeMasterTower : ModTower
{
    public override TowerSet TowerSet => TowerSet.Support;
    public override string BaseTower => TowerType.IceMonkey;
    public override int Cost => 1500;
    public override int TopPathUpgrades => 5;
    public override int MiddlePathUpgrades => 5;
    public override int BottomPathUpgrades => 5;

    public override string DisplayName => "Time Master";
    public override string Description => "Bends time itself—slowing bloons, locking your lives at maximum, and unlocking round-skipping/rewinding controls while placed.";

    public override void ModifyBaseTowerModel(TowerModel towerModel)
    {
        towerModel.range = 55f;
        var attack = towerModel.GetAttackModel();
        if (attack != null)
        {
            attack.range = 55f;
            var weapon = attack.weapons.FirstOrDefault();
            if (weapon?.projectile != null)
            {
                weapon.rate = 0.8f;
                weapon.projectile.radius = 55f;
                weapon.projectile.pierce = 999f;

                weapon.projectile.RemoveBehaviors<FreezeModel>();
                weapon.projectile.AddBehavior(new SlowModel("TimeMasteredSlow_", 0.55f, 3.0f, "TimeMasteredSlow", 999, "", true, false, null, false, false, false, 0));

                weapon.projectile.GetDescendants<FilterInvisibleModel>().ForEach(f => f.isActive = false);
            }
        }
    }
}

// --- TOP PATH: Chrono Acceleration ---
public class ChronoHaste : ModUpgrade<TimeMasterTower>
{
    public override int Path => TOP;
    public override int Tier => 1;
    public override int Cost => 800;
    public override string Description => "Time pulses trigger 35% faster.";
    public override void ApplyUpgrade(TowerModel towerModel) => towerModel.GetWeapon().rate *= 0.65f;
}

public class TemporalReach : ModUpgrade<TimeMasterTower>
{
    public override int Path => TOP;
    public override int Tier => 2;
    public override int Cost => 1200;
    public override string Description => "Expands the time-warp field radius significantly.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.range += 25f;
        towerModel.GetAttackModel().range += 25f;
        towerModel.GetWeapon().projectile.radius += 25f;
    }
}

public class TimeDilation : ModUpgrade<TimeMasterTower>
{
    public override int Path => TOP;
    public override int Tier => 3;
    public override int Cost => 3200;
    public override string Description => "Bloons inside the field move 65% slower.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var slow = towerModel.GetWeapon().projectile.GetBehavior<SlowModel>();
        if (slow != null) slow.multiplier = 0.35f;
    }
}

public class StasisField : ModUpgrade<TimeMasterTower>
{
    public override int Path => TOP;
    public override int Tier => 4;
    public override int Cost => 8500;
    public override string Description => "Near-freezes non-BAD bloons at 15% speed and shreds layers over time.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var slow = towerModel.GetWeapon().projectile.GetBehavior<SlowModel>();
        if (slow != null) slow.multiplier = 0.15f;
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 8f;
    }
}

public class LordOfEternity : ModUpgrade<TimeMasterTower>
{
    public override int Path => TOP;
    public override int Tier => 5;
    public override int Cost => 45000;
    public override string Description => "Master of all timelines—massive map-wide time distortion and heavy chrono damage.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.range = 140f;
        towerModel.GetAttackModel().range = 140f;
        towerModel.GetWeapon().projectile.radius = 140f;
        towerModel.GetWeapon().rate *= 0.5f;
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 40f;
    }
}

// --- MIDDLE PATH: Paradox Rewind ---
public class EchoPulse : ModUpgrade<TimeMasterTower>
{
    public override int Path => MIDDLE;
    public override int Tier => 1;
    public override int Cost => 750;
    public override string Description => "Time pulses deal temporal damage to bloons.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 2f;
    }
}

public class ChronoKnockback : ModUpgrade<TimeMasterTower>
{
    public override int Path => MIDDLE;
    public override int Tier => 2;
    public override int Cost => 1500;
    public override string Description => "Rewinds bloons backward along the track on hit.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.GetWeapon().projectile.AddBehavior(new WindModel("TimeMasteredRewind_", 18f, 28f, 1.0f, false, null, 0, null, 1));
    }
}

public class TimelineRift : ModUpgrade<TimeMasterTower>
{
    public override int Path => MIDDLE;
    public override int Tier => 3;
    public override int Cost => 4200;
    public override string Description => "Stronger temporal rewind affects MOAB-class bloons.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var wind = towerModel.GetWeapon().projectile.GetBehavior<WindModel>();
        if (wind != null)
        {
            wind.distanceMin = 28f;
            wind.distanceMax = 45f;
            wind.affectMoab = true;
        }
    }
}

public class TemporalCollapse : ModUpgrade<TimeMasterTower>
{
    public override int Path => MIDDLE;
    public override int Tier => 4;
    public override int Cost => 14000;
    public override string Description => "Violent time rifts blast MOABs backward and deal heavy damage.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 20f;
    }
}

public class OmegaChronomancer : ModUpgrade<TimeMasterTower>
{
    public override int Path => MIDDLE;
    public override int Tier => 5;
    public override int Cost => 60000;
    public override string Description => "Rewrites reality—blasts entire waves backward in time with devastating chrono bursts.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.GetWeapon().rate *= 0.5f;
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 85f;
    }
}

// --- BOTTOM PATH: Timestream Fortune ---
public class FutureSight : ModUpgrade<TimeMasterTower>
{
    public override int Path => BOTTOM;
    public override int Tier => 1;
    public override int Cost => 650;
    public override string Description => "Strips Camo and Regrow properties from bloons caught in the time pulse.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.GetWeapon().projectile.AddBehavior(new RemoveBloonModifiersModel("TimeMasteredStrip_", true, true, false, false, false, null, null));
    }
}

public class ChronoLead : ModUpgrade<TimeMasterTower>
{
    public override int Path => BOTTOM;
    public override int Tier => 2;
    public override int Cost => 1100;
    public override string Description => "Allows time pulses to pop Lead and Frozen bloons.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.immuneBloonProperties = Il2Cpp.BloonProperties.None;
    }
}

public class CompoundInterest : ModUpgrade<TimeMasterTower>
{
    public override int Path => BOTTOM;
    public override int Tier => 3;
    public override int Cost => 3800;
    public override string Description => "Faster chrono pulses strip fortified armor from standard bloons.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        var strip = towerModel.GetWeapon().projectile.GetBehavior<RemoveBloonModifiersModel>();
        if (strip != null) strip.cleanseFortified = true;
    }
}

public class AeonOverdrive : ModUpgrade<TimeMasterTower>
{
    public override int Path => BOTTOM;
    public override int Tier => 4;
    public override int Cost => 12500;
    public override string Description => "Rapid-fire time pulses deal massive bonus damage to MOAB-class bloons.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.GetWeapon().rate *= 0.6f;
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 18f;
    }
}

public class MasterOfTimeAndSpace : ModUpgrade<TimeMasterTower>
{
    public override int Path => BOTTOM;
    public override int Tier => 5;
    public override int Cost => 52000;
    public override string Description => "Transcends time—ultra-fast chrono shockwaves strip and obliterate bloons.";
    public override void ApplyUpgrade(TowerModel towerModel)
    {
        towerModel.GetWeapon().rate *= 0.45f;
        var dmg = towerModel.GetWeapon().projectile.GetDamageModel();
        if (dmg != null) dmg.damage += 60f;
    }
}
