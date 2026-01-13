using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BlueprintCore.Actions.Builder;
using BlueprintCore.Actions.Builder.BasicEx;
using BlueprintCore.Actions.Builder.ContextEx;
using BlueprintCore.Blueprints.Configurators.Items.Ecnchantments;
using BlueprintCore.Blueprints.Configurators.Items.Weapons;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Alignments;
using UnityModManagerNet;

// BlueprintCore namespaces
using BlueprintCore.Blueprints.CustomConfigurators.Classes;
using BlueprintCore.Blueprints.CustomConfigurators.Classes.Selection;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Abilities;
using BlueprintCore.Blueprints.CustomConfigurators.UnitLogic.Buffs;
using BlueprintCore.Blueprints.References;
using BlueprintCore.Conditions.Builder;
using BlueprintCore.Utils;
using BlueprintCore.Utils.Types;
using Kingmaker;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using UnityEngine;

namespace desnamod
{
    public static class Main
    {
        internal static readonly LogWrapper Logger = LogWrapper.Get("DesnaMod");
        internal static string ModPath;
        // --- GUIDS ---
        // You can change these to any valid GUID string
        private const string DesnaTechniqueGuid = "c050098a-723a-449e-b83c-f4e2f8114f6b";
        private const string ComponentTypeId = "3e86c06a-723a-449e-b83c-f4e2f8114f6b";

        // --- UMM LOADING ---
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModPath = modEntry.Path; // Save the path!
            var harmony = new Harmony(modEntry.Info.Id);
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            return true;
        }
        
        // --- BLUEPRINT INJECTION ---
        [HarmonyPatch(typeof(BlueprintsCache), nameof(BlueprintsCache.Init))]
        public static class BlueprintsCache_Patch
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                try
                {
                    foreach (var resource in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                    {
                        Logger.Info($"Found resource: {resource}");
                    }
                    LocalizationTool.LoadLocalizationPacks(Path.Combine(Main.ModPath, "Strings", "Feats.json"));
                    //LocalizationTool.LoadEmbeddedLocalizationPacks("desnamod.Strings.Feats.json");
                    ConfigureDesnaTechnique();
                    Logger.Warn("desnaaaaa");
                    ConfigureStartossComet();
                    Logger.Info("Desna mod loaded successfully!");
                    ConfigureStartossStyle();
                    FixStarknifeBaseType();
                    
                }
                catch (Exception e)
                {
                    Logger.Error("Failed to configure Desna blueprints.", e);
                }
            }
        }
#region fixstarknife
        public static void FixStarknifeBaseType()
        {
            var starknife = WeaponTypeRefs.Starknife.Reference.Get();
            var projectile = BlueprintTool.GetRef<BlueprintProjectileReference>(
                "99106093-68d2-43d9-a54c-7c01306f1571");
            var throwingAxeProjectile =
                BlueprintTool.GetRef<BlueprintProjectileReference>(
                    "dbcc51cfd11fc1441a495daf9df9b340");


            // 1. Update the Weapon Type (The "Template" for all Starknives)
            WeaponTypeConfigurator.For(WeaponTypeRefs.Starknife.Reference.Get())
                .SetCategory(WeaponCategory.Starknife)
                .SetAttackRange(20.Feet())            // Makes it ranged
                .SetIsLight(true)              // Keeps it light for Finesse/Desna
                .SetAttackType(AttackType.Ranged)
                .SetFighterGroupFlags(WeaponFighterGroupFlags.Thrown)
                .Configure();
            starknife.VisualParameters.m_Projectiles =
                new BlueprintProjectileReference[]
                {
                    throwingAxeProjectile
                };

        }
        #endregion
#region startosscomet
public static void ConfigureStartossComet()
{
    Logger.Info("========== CONFIGURING STARTOSS COMET ==========");
    const string AbilityGuid = "3a66f07a-723a-449e-b83c-f4e2f8114f6b";
    const string FeatGuid = "26b3a98a-723a-449e-b83c-f4e2f8114f6b";
    const string ShowerFeatGuid = "7f96c06a-723a-449e-b83c-f4e2f8114f6d";
    // Create the ability with bounce logic built-in
    var ability = AbilityConfigurator.New("StartossCometAbility", AbilityGuid)
        .SetDisplayName("StartossComet.Name")
        .SetDescription("StartossComet.Desc")
        .SetIcon(AbilityRefs.VitalStrikeAbility.Reference.Get().Icon)
        .SetActionType(UnitCommand.CommandType.Standard)
        .SetRange(AbilityRange.Weapon)
        .SetType(AbilityType.Physical)
        .SetCanTargetEnemies(true)
        .AddAbilityTargetsAround(
            radius: 15.Feet(),
            targetType: TargetType.Enemy,
            includeDead: false,
            spreadSpeed: 0.Feet())
        .SetCanTargetFriends(false)
        .AddAbilityCasterMainWeaponCheck(WeaponCategory.Falchion, WeaponCategory.Kukri,WeaponCategory.Starknife)
        .AddAbilityEffectRunAction(
            ActionsBuilder.New()
                .Add<StartossCometAttackAction>()
                .Build())
        .Configure();

    // Create the feat
    FeatureConfigurator.New("StartossCometFeat", FeatGuid)
        .SetDisplayName("StartossComet.Name")
        .SetDescription("StartossComet.Desc")
        .SetIcon(AbilityRefs.VitalStrikeAbility.Reference.Get().Icon)
        .SetGroups(FeatureGroup.Feat)
        .AddPrerequisiteFeature(FeatureRefs.PointBlankShot.Reference.Get())
        .AddPrerequisiteStatValue(StatType.Dexterity, 13)
        .AddFacts(new() { ability })
        .Configure();
    
    FeatureConfigurator.New("StartossShowerFeat", ShowerFeatGuid)
        .SetDisplayName("StartossShower.Name")
        .SetDescription("StartossShower.Desc")
        .SetIcon(AbilityRefs.VitalStrikeAbility.Reference.Get().Icon)
        .SetGroups(FeatureGroup.Feat)
        .AddPrerequisiteFeature(BlueprintTool.GetRef<BlueprintFeatureReference>(FeatGuid))
        .Configure();
}


[TypeId("5f96c06a-723a-449e-b83c-f4e2f8114f6b")]
public class StartossCometAttackAction : ContextAction
{
    public override string GetCaption() => "Startoss Comet Attack";
    public override void RunAction()
{
    var caster = Context.MaybeCaster;
    var firstTarget = Context.MainTarget.Unit;
    if (caster == null || firstTarget == null) return;

    var weapon = caster.Body.PrimaryHand.MaybeWeapon ?? caster.Body.EmptyHandWeapon;
    if (weapon == null) return;

    // 1. Keep track of everyone we have already targeted to prevent infinite loops
    HashSet<UnitEntityData> hitTargets = new HashSet<UnitEntityData>();
    
    // 2. Perform the first attack
    var attackRule = new RuleAttackWithWeapon(caster, firstTarget, weapon, 0) { Reason = Context };
    Context.TriggerRule(attackRule);
    
    if (!attackRule.AttackRoll.IsHit) return;

    hitTargets.Add(firstTarget);
    UnitEntityData lastTarget = firstTarget;

    // 3. Determine how many times we can bounce
    // If we have Startoss Shower, we keep going. If not, we only bounce once.
    bool hasShower = caster.HasFact(BlueprintTool.GetRef<BlueprintFeatureReference>("7f96c06a-723a-449e-b83c-f4e2f8114f6d"));
    
    // Start the bounce loop
    while (true)
    {
        // Find potential targets within 15ft of the LAST unit hit
        var nextTarget = GameHelper.GetTargetsAround(lastTarget.Position, 50.Feet().Meters)
            .Where(u => 
                u.IsEnemy(caster) && 
                !u.Descriptor.State.IsDead && 
                u.Descriptor.State.IsConscious &&
                !hitTargets.Contains(u)) // DO NOT hit the same person twice
            .OrderBy(u => u.DistanceTo(lastTarget))
            .FirstOrDefault();

        // Stop if no one is nearby or we already hit everyone
        if (nextTarget == null) break;

        // Perform the bounce attack
        var bounceAttack = new RuleAttackWithWeapon(caster, nextTarget, weapon, 0) { Reason = Context };
        Context.TriggerRule(bounceAttack);

        if (bounceAttack.AttackRoll.IsHit)
        {
            hitTargets.Add(nextTarget);
            lastTarget = nextTarget; // Update the "origin" for the next bounce
            
            // If we DON'T have shower, we stop after the first successful bounce
            if (!hasShower) break; 
        }
        else
        {
            // Startoss feats usually state the chain ends if you miss
            break; 
        }
    }
}

    /*public override void RunAction()
    {
        Logger.Info("[Startoss] RunAction called");
        
        var caster = Context.MaybeCaster;
        var target = Context.MainTarget.Unit;

        if (caster == null || target == null)
        {
            Logger.Info("[Startoss] No caster or target");
            return;
        }

        // Get the caster's weapon
        var weapon = caster.Body.PrimaryHand.MaybeWeapon ?? caster.Body.EmptyHandWeapon;
        if (weapon == null)
        {
            Logger.Info("[Startoss] No weapon found");
            return;
        }

        Logger.Info($"[Startoss] Attacking {target.CharacterName} with {weapon.Name}");

        // Perform the initial attack
        var attackRule = new RuleAttackWithWeapon(caster, target, weapon, 0)
        {
            Reason = Context
        };

        Context.TriggerRule(attackRule);

        // Check if the attack hit
        if (!attackRule.AttackRoll.IsHit)
        {
            Logger.Info("[Startoss] Attack missed - no bounce");
            return;
        }

        Logger.Info("[Startoss] Attack HIT! Looking for bounce target...");

        // Find a secondary target within 15 feet of the primary target
        var potentialTargets = GameHelper.GetTargetsAround(
            target.Position, 
            50.Feet().Meters)
            .Where(u => 
                u != target && 
                u != caster &&
                u.IsEnemy(caster) && 
                !u.Descriptor.State.IsDead &&
                u.Descriptor.State.IsConscious)
            .ToList();

        Logger.Info($"[Startoss] Found {potentialTargets.Count} potential bounce targets");
        
        var secondaryTarget = potentialTargets
            .OrderBy(u => u.DistanceTo(target))
            .FirstOrDefault();

        if (secondaryTarget == null)
        {
            Logger.Info("[Startoss] No valid secondary target for bounce");
            return;
        }

        Logger.Info($"[Startoss] Bouncing to {secondaryTarget.CharacterName}!");

        // Perform the bounce attack
        try
        {
            var bounceAttack = new RuleAttackWithWeapon(caster, secondaryTarget, weapon, 0)
            {
                Reason = Context
            };

            Context.TriggerRule(bounceAttack);

            if (bounceAttack.AttackRoll.IsHit)
            {
                Logger.Info($"[Startoss] Bounce hit {secondaryTarget.CharacterName}!");

            }
            else
            {
                
                Logger.Info("[Startoss] Bounce attack missed");
                return;
            }
        }
        
        
        catch (System.Exception ex)
        {
            Logger.Error($"[Startoss] Bounce error: {ex.Message}\n{ex.StackTrace}");
        }

        if (caster.HasFact(BlueprintTool.GetRef<BlueprintFeatureReference>("7f96c06a-723a-449e-b83c-f4e2f8114f6d")))
        {
            
            
            
        }

    }*/
}
#endregion
#region desnadivine
        public static void ConfigureDesnaTechnique()
        {
            FeatureConfigurator.New("DesnaShootingStarFeat", DesnaTechniqueGuid)
                // Use the Keys from your enGB.json file here
                .SetDisplayName("DesnaShootingStar.Name") 
                .SetDescription("DesnaShootingStar.Desc")
        
                .SetIcon(AbilityRefs.StunningFistAbility.Reference.Get().Icon)
                .SetGroups(FeatureGroup.Feat)
                .AddPrerequisiteFeature(FeatureRefs.DesnaFeature.Reference.Get())
                .AddPrerequisiteAlignment(AlignmentMaskType.ChaoticGood | AlignmentMaskType.NeutralGood | AlignmentMaskType.ChaoticNeutral)
                .AddComponent<DesnaShootingStarComponent>()
                .Configure();
        }

        // --- THE LOGIC COMPONENT ---
        [TypeId(ComponentTypeId)]
        private class DesnaShootingStarComponent : 
            UnitFactComponentDelegate, 
            IInitiatorRulebookHandler<RuleCalculateWeaponStats>,
            IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>
        {
            public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
            {
                // Check if the weapon is a Starknife
                if (evt.Weapon?.Blueprint?.Category == WeaponCategory.Starknife)
                {
                    // Use Charisma for damage if it's higher than Strength (or just override)
                    evt.OverrideDamageBonusStat(StatType.Charisma);
                }
            }

            public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
            {
                // Check if the weapon is a Starknife
                if (evt.Weapon?.Blueprint?.Category == WeaponCategory.Starknife)
                {
                    // Use Charisma for attack rolls
                    evt.AttackBonusStat = StatType.Charisma;
                }
            }

            public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
            public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }
        }
        #endregion
public static void ConfigureStartossStyle()
{
    const string StyleFeatGuid = "8b77f3a9-d2c1-4e5f-a123-9f8e7d6c5b4a";

    Logger.Info("========== CONFIGURING STARTOSS STYLE ==========");

    // Create the feat - copy the exact pattern from Startoss Comet
    FeatureConfigurator.New("StartossStyleFeat", StyleFeatGuid)
        .SetDisplayName("StartossStyle.Name")
        .SetDescription("StartossStyle.Desc")
        .SetIcon(AbilityRefs.VitalStrikeAbility.Reference.Get().Icon)
        .SetGroups(FeatureGroup.Feat)
        .AddPrerequisiteFeature(FeatureRefs.PointBlankShot.Reference.Get())
        .AddPrerequisiteStatValue(StatType.Dexterity, 13)
        .AddComponent<StartossStyleDamageComponent>()
        .Configure();

    Logger.Info("========== STARTOSS STYLE CONFIGURED ==========");
}

[TypeId("6f96c06a-723a-449e-b83c-f4e2f8114f6c")]
public class StartossStyleDamageComponent : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateWeaponStats>
{
    private static readonly WeaponCategory[] ThrownWeapons = new[]
    {
        WeaponCategory.Dart,
        WeaponCategory.Javelin,
        WeaponCategory.ThrowingAxe,
        WeaponCategory.Starknife,
        WeaponCategory.Shuriken
    };

    public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
    {
        if (evt.Weapon?.Blueprint?.Category == null || 
            !ThrownWeapons.Contains(evt.Weapon.Blueprint.Category))
            return;

        var offHand = Owner.Body.SecondaryHand;
        if (offHand.HasWeapon || offHand.HasShield)
        {
            var shield = offHand.MaybeShield;
            if (shield != null && shield.Blueprint.Type.ProficiencyGroup != ArmorProficiencyGroup.Buckler)
            {
                return;
            }
        }

        int styleFeatCount = CountStartossStyleFeats();
        int damageBonus = Math.Min(2 + (2 * (styleFeatCount - 1)), 6);

        evt.AddDamageModifier(damageBonus, Fact, ModifierDescriptor.UntypedStackable);
    }

    public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }

    private int CountStartossStyleFeats()
    {
        int count = 1;
        if (Owner.HasFact(BlueprintTool.GetRef<BlueprintFeatureReference>("26b3a98a-723a-449e-b83c-f4e2f8114f6b")))
            count++;
        if (Owner.HasFact(BlueprintTool.GetRef<BlueprintFeatureReference>("7f96c06a-723a-449e-b83c-f4e2f8114f6d")))
            count++;
        return count;
    }
}
        
        
        
    }
}