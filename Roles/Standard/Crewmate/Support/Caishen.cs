using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using EHR.Modules;
using UnityEngine;

namespace EHR.Roles;

public class Caishen : RoleBase
{
    private const int Id = 5670;
    public static bool On;
    public static OptionItem AbilityCooldown;
    private static OptionItem AbilityRadius;
    private static OptionItem SpeedBoost;
    private static OptionItem SpeedDuration;
    private static OptionItem ShieldDuration;

    private const string MusicSound = "GongXiFaCai";

    private sealed class SpeedBuff
    {
        public float OriginalSpeed;
        public float AppliedSpeed;
        public long ExpiresAt;
    }

    private static readonly Dictionary<byte, SpeedBuff> SpeedBuffs = [];
    private static readonly Dictionary<byte, long> ShieldExpiresAt = [];
    private static bool MusicStarted;

    public override bool IsEnable => On;

    public override void SetupCustomOption()
    {
        Options.SetupRoleOptions(Id, TabGroup.CrewmateRoles, CustomRoles.Caishen);

        OptionItem parent = Options.CustomRoleSpawnChances[CustomRoles.Caishen];

        AbilityCooldown = new FloatOptionItem(Id + 2, "AbilityCooldown", new(0f, 180f, 1f), 20f, TabGroup.CrewmateRoles)
            .SetParent(parent)
            .SetValueFormat(OptionFormat.Seconds);

        AbilityRadius = new FloatOptionItem(Id + 3, "CaishenAbilityRadius", new(0.5f, 6f, 0.5f), 2.5f, TabGroup.CrewmateRoles)
            .SetParent(parent);

        SpeedBoost = new FloatOptionItem(Id + 4, "CaishenSpeedBoost", new(1f, 3f, 0.05f), 1.5f, TabGroup.CrewmateRoles)
            .SetParent(parent)
            .SetValueFormat(OptionFormat.Multiplier);

        SpeedDuration = new IntegerOptionItem(Id + 5, "CaishenSpeedDuration", new(1, 60, 1), 10, TabGroup.CrewmateRoles)
            .SetParent(parent)
            .SetValueFormat(OptionFormat.Seconds);

        ShieldDuration = new IntegerOptionItem(Id + 6, "CaishenShieldDuration", new(1, 60, 1), 10, TabGroup.CrewmateRoles)
            .SetParent(parent)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void Init()
    {
        StopMusic();
        On = false;
        SpeedBuffs.Clear();
        ShieldExpiresAt.Clear();
    }

    public override void Add(byte playerId)
    {
        On = true;
    }

    public override void Remove(byte playerId)
    {
        StopMusic();
    }

    public static void StopMusic()
    {
        if (!AmongUsClient.Instance.AmHost || !MusicStarted) return;

        MusicStarted = false;
        CustomSoundsManager.RPCStopLoopSoundAll(MusicSound);
    }

    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        if (Options.UsePets.GetBool()) return;

        AURoleOptions.EngineerCooldown = AbilityCooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }

    public override void SetButtonTexts(HudManager hud, byte id)
    {
        if (Options.UsePets.GetBool())
            hud.PetButton.buttonLabelText.text = Translator.GetString("CaishenButtonText");
        else
            hud.AbilityButton.buttonLabelText.text = Translator.GetString("CaishenButtonText");
    }

    public override void OnFixedUpdate(PlayerControl pc)
    {
        if (!AmongUsClient.Instance.AmHost || !Main.IntroDestroyed || !pc || !pc.IsAlive() || !GameStates.IsInTask || GameStates.IsMeeting || ExileController.Instance) return;
        if (MusicStarted) return;

        MusicStarted = true;
        CustomSoundsManager.RPCPlayLoopSoundAll(MusicSound, 0.65f);
    }

    public override void OnPet(PlayerControl pc)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        UseAbility(pc);
    }

    public override void OnEnterVent(PlayerControl pc, Vent vent)
    {
        if (Options.UsePets.GetBool() || !AmongUsClient.Instance.AmHost) return;
        pc.MyPhysics?.RpcBootFromVent(vent.Id);
        UseAbility(pc);
    }

    public override bool CanUseVent(PlayerControl pc, int ventId)
    {
        return !IsThisRole(pc) || pc.Is(CustomRoles.Nimble) || pc.GetClosestVent()?.Id == ventId;
    }

    public override void OnReportDeadBody()
    {
        if (!AmongUsClient.Instance.AmHost) return;

        RestoreAllSpeedBuffs();
        ShieldExpiresAt.Clear();
    }

    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost) return;

        RestoreAllSpeedBuffs();
        ShieldExpiresAt.Clear();
    }

    public override void OnGlobalFixedUpdate(PlayerControl pc, bool lowLoad)
    {
        if (!AmongUsClient.Instance.AmHost || lowLoad || !pc) return;

        byte playerId = pc.PlayerId;

        if (!pc.IsAlive())
        {
            SpeedBuffs.Remove(playerId);
            ShieldExpiresAt.Remove(playerId);
            return;
        }

        long now = Utils.TimeStamp;

        if (SpeedBuffs.TryGetValue(playerId, out SpeedBuff buff) && now >= buff.ExpiresAt)
        {
            SpeedBuffs.Remove(playerId);

            if (Main.AllPlayerSpeed.TryGetValue(playerId, out float currentSpeed) && Mathf.Approximately(currentSpeed, buff.AppliedSpeed))
            {
                Main.AllPlayerSpeed[playerId] = buff.OriginalSpeed;
                pc.MarkDirtySettings();
            }
        }

        if (ShieldExpiresAt.TryGetValue(playerId, out long shieldExpiresAt) && now >= shieldExpiresAt)
            ShieldExpiresAt.Remove(playerId);
    }

    private static void UseAbility(PlayerControl pc)
    {
        if (!AmongUsClient.Instance.AmHost || !pc || !pc.IsAlive() || !Main.IntroDestroyed || !GameStates.IsInTask || GameStates.IsMeeting || ExileController.Instance) return;

        Vector2 pos = pc.Pos();
        float radius = AbilityRadius.GetFloat();
        int affected = 0;

        foreach (PlayerControl target in Main.EnumerateAlivePlayerControls())
        {
            if (!target || target.PlayerId == pc.PlayerId || target.Data == null || target.Data.Disconnected) continue;
            if (!FastVector2.DistanceWithinRange(pos, target.Pos(), radius)) continue;

            affected++;

            if (IRandom.Instance.Next(2) == 0)
                ApplySpeedBuff(target);
            else
                ApplyShield(target);
        }

        if (affected == 0)
        {
            pc.Notify(Translator.GetString("CaishenNoTarget"), 5f);
            return;
        }

        pc.Notify(string.Format(Translator.GetString("CaishenSkillUsed"), affected), 5f);
    }

    private static void ApplySpeedBuff(PlayerControl target)
    {
        byte playerId = target.PlayerId;
        float currentSpeed = Main.AllPlayerSpeed.TryGetValue(playerId, out float speed) ? speed : Options.PlayerSpeed.GetFloat();

        if (!SpeedBuffs.TryGetValue(playerId, out SpeedBuff buff) || !Mathf.Approximately(currentSpeed, buff.AppliedSpeed))
        {
            buff = new SpeedBuff { OriginalSpeed = currentSpeed };
            SpeedBuffs[playerId] = buff;
        }

        buff.AppliedSpeed = SpeedBoost.GetFloat();
        buff.ExpiresAt = Utils.TimeStamp + SpeedDuration.GetInt();
        Main.AllPlayerSpeed[playerId] = buff.AppliedSpeed;
        target.MarkDirtySettings();
        target.Notify(Translator.GetString("CaishenGotSpeed"), 5f);
    }

    private static void ApplyShield(PlayerControl target)
    {
        ShieldExpiresAt[target.PlayerId] = Utils.TimeStamp + ShieldDuration.GetInt();
        target.Notify(Translator.GetString("CaishenGotShield"), 5f);
    }

    public static bool OnAnyoneCheckMurder(PlayerControl target)
    {
        if (!target || !ShieldExpiresAt.TryGetValue(target.PlayerId, out long expiresAt)) return false;

        ShieldExpiresAt.Remove(target.PlayerId);
        if (expiresAt <= Utils.TimeStamp) return false;

        target.Notify(Translator.GetString("CaishenShieldBlocked"), 5f);
        return true;
    }

    public static void OnDeath(PlayerControl target)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        StopMusic();

        if (!target || GameStates.IsEnded || GameStates.IsMeeting || ExileController.Instance || !GameStates.IsInTask) return;

        Vector2 center = target.Pos();

        for (int i = 0; i < 12; i++)
            CustomNetObject.CreateRedEnvelope(center + RandomOffset(0.35f, 1.5f));

        for (int i = 0; i < 16; i++)
        {
            Vector2 offset = RandomOffset(0.25f, 1.7f);
            Vector2 velocity = new(offset.x * 0.6f, 0.45f + Mathf.Abs(offset.y) * 0.5f);
            CustomNetObject.CreateGoldCoin(center + offset, velocity);
        }
    }

    private static Vector2 RandomOffset(float min, float max)
    {
        float angle = IRandom.Instance.Next(360) * Mathf.Deg2Rad;
        float distance = Mathf.Lerp(min, max, IRandom.Instance.Next(0, 100) / 100f);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    private static void RestoreAllSpeedBuffs()
    {
        if (SpeedBuffs.Count == 0) return;

        foreach ((byte playerId, SpeedBuff buff) in SpeedBuffs.ToArray())
        {
            SpeedBuffs.Remove(playerId);

            PlayerControl player = Utils.GetPlayerById(playerId);
            if (!player || !player.IsAlive()) continue;
            if (!Main.AllPlayerSpeed.TryGetValue(playerId, out float currentSpeed) || !Mathf.Approximately(currentSpeed, buff.AppliedSpeed)) continue;

            Main.AllPlayerSpeed[playerId] = buff.OriginalSpeed;
            player.MarkDirtySettings();
        }
    }
}
