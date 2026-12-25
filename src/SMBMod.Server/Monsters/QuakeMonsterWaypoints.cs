#nullable disable warnings
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;

namespace SMBMod.Server.Monsters;

/// <summary>The map entities that lead monsters around, and how a monster follows them.</summary>
internal static partial class QuakeMonsterAi
{
    internal static void ChangePathUse(Ent self, Ent actor, Ent trigger)
    {
        foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Target))
        {
            it.Target = self.Path;
        }
    }

    internal static void SpawnTriggerChangePath(Ent self)
    {
        if (self.Path.Length == 0)
        {
            ObjError(self, "trigger_change_path with no \"path\"");
            return;
        }
        self.Use = ChangePathUse;
    }

    internal static void PathAngryTouch(Ent self, Ent toucher)
    {
        if (toucher.Goalentity != self.Owner)
            return;
        if (self.Owner.Target.Length != 0)
        {
            Ent next = World;
            Ent first = World;
            next = FindUnlocked(World, static e => e.Targetname, self.Owner.Target);
            first = next;
            toucher.Goalentity = next;
        }
        else
        {
            toucher.Goalentity = toucher.Enemy;
            toucher.Oldenemy = World;
        }
    }

    internal static void SpawnPathAngry(Ent self)
    {
        if (self.Targetname.Length == 0)
        {
            ObjError(self, "path_angry: no targetname");
            return;
        }
        Ent trg = SpawnEntity();
        trg.Solid = SolidTrigger;
        SetTouch(trg, PathAngryTouch);
        trg.Owner = self;
        trg.Classname = "path_angry_trigger";
        self.Owner = trg;
        SetOrigin(trg, self.Origin);
        SetSize(trg, V(-24, -24, -24), V(24, 24, 24));
    }

    internal static void TMovetarget(Ent self, Ent toucher)
    {
        if (toucher.Movetarget != self)
            return;
        if (toucher.Enemy)
            return;
        if (IsMGMap())
        {
            self.Owner = toucher;
            if (toucher.DmgInflictor && toucher.DmgInflictor.Classname == "path_corner")
            {
                if (toucher.DmgInflictor.Owner == toucher.DmgInflictor)
                    toucher.DmgInflictor.Owner = World;
            }
            toucher.DmgInflictor = self;
            if (toucher.Pausetime > Time)
                return;
        }
        if (self.Target.Length != 0)
        {
            RandomSelectionInit();
            foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Target))
            {
                if (((int)it.Customflags & CflLocked) != 0)
                    continue;
                RandomSelectionAdd(it, 1, 1);
            }
            toucher.Movetarget = RandomSelectionEnt;
            toucher.Goalentity = toucher.Movetarget;
            if (!toucher.Movetarget || self.Wait == -1)
            {
                toucher.Pausetime = -1;
                toucher.ThStand?.Invoke(toucher);
                return;
            }
            else if (self.Wait != 0)
            {
                toucher.Pausetime = Time + self.Wait;
                toucher.ThStand?.Invoke(toucher);
            }
            else if (self.Delay != 0)
            {
                toucher.Pausetime = Time + self.Delay;
                toucher.ThStand?.Invoke(toucher);
            }
            else
                toucher.IdealYaw = VecToYaw(toucher.Goalentity.Origin - toucher.Origin);
        }
        else
        {
            toucher.Movetarget = World;
            toucher.Goalentity = toucher.Movetarget;
            toucher.Pausetime = -1;
            toucher.ThStand?.Invoke(toucher);
        }
    }

    internal static void TargetCancelpauseUse(Ent self, Ent actor, Ent trigger)
    {
        foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Target))
        {
            if (IsMonster(it))
            {
                it.Pausetime = 0;
                it.Use = MonsterUse;
            }
        }
    }

    internal static void SpawnTargetCancelpause(Ent self)
    {
        if (self.Target.Length == 0)
            ObjError(self, "target_cancelpause with no target given.\n");
        if (self.Targetname.Length == 0)
            ObjError(self, "target_cancelpause with no targetname given.\n");
        self.Use = TargetCancelpauseUse;
    }

    internal static void TargetSwitchpathUse(Ent self, Ent actor, Ent trigger)
    {
        foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Target))
        {
            if (it.Classname == "path_corner")
            {
                string oldTarget = it.Target;
                it.Target = self.Netname;
                // Trains read their way from the trigger entity.
                if (MonsterRuntime.Triggers?.Of(it.HostOrNull) is { } corner) corner.Targets[0] = self.Netname;
                if (it.Owner)
                {
                    Ent o = it.Owner;
                    Ent oldtarg = Find(World, static e => e.Targetname, oldTarget);
                    if (o.Movetarget == oldtarg)
                    {
                        o.Movetarget = Find(World, static e => e.Targetname, it.Target);
                        o.Goalentity = o.Movetarget;
                        o.IdealYaw = VecToYaw(o.Goalentity.Origin - o.Origin);
                    }
                }
            }
        }
    }

    internal static void SpawnTargetSwitchpath(Ent self)
    {
        if (self.Target.Length == 0)
            ObjError(self, "target_switchtarget with no target given.\n");
        if (self.Targetname.Length == 0)
            ObjError(self, "target_switchtarget with no targetname given.\n");
        if (self.Netname.Length == 0)
            ObjError(self, "target_switchtarget with no netname given.\n");
        self.Use = TargetSwitchpathUse;
    }

    internal static void TFollowtarget(Ent self, Ent toucher)
    {
        if (!IsMonster(toucher))
            return;
        if ((toucher.Flags & FlDecoy) != 0)
            return;
        if (toucher.FollowtargetTime > Time)
            return;
        Ent targ = toucher.Enemy;
        Vector3 spot1 = toucher.Origin + toucher.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, toucher);
        if (trace_fraction == 1)
            return;
        if (toucher.Enemy)
        {
            toucher.Oldenemy = toucher.Enemy;
            toucher.Enemy = World;
            if (toucher.ThWalk is not null)
            {
                SetThink(toucher, toucher.ThWalk);
                toucher.Nextthink = Time + 0.1f;
            }
        }
        toucher.Movetarget = Find(World, static e => e.Targetname, self.Target);
        toucher.Goalentity = toucher.Movetarget;
        toucher.IdealYaw = VecToYaw(toucher.Goalentity.Origin - toucher.Origin);
        toucher.FollowtargetTime = Time + 2;
        if (!toucher.Movetarget)
        {
            if (toucher.Oldenemy)
            {
                toucher.Enemy = toucher.Oldenemy;
                FoundTarget(toucher);
                return;
            }
            else
            {
                Ent client = TCheckclient(toucher);
                if (client)
                {
                    toucher.Enemy = client;
                    FoundTarget(toucher);
                    return;
                }
                toucher.Pausetime = -1;
                if (toucher.ThStand is not null)
                    toucher.ThStand?.Invoke(toucher);
            }
        }
    }

    internal static void FollowtargetF(Ent self)
    {
        self.Solid = SolidTrigger;
        SetTouch(self, TFollowtarget);
        SetModel(self, self.Model);
        SetMovetype(self, MovetypeNone);
        self.Modelindex = 0;
        self.Model = "";
    }

    internal static void SpawnPathFollow(Ent self) { FollowtargetF(self); }

    internal static void SpawnPathFollow2(Ent self)
    {
        self.Solid = SolidTrigger;
        SetTouch(self, TFollowtarget);
        SetSize(self, V(-8, -8, -8), V(8, 8, 8));
    }
}
