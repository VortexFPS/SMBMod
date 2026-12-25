#nullable disable warnings
// Converted from common/monsters/monster/empress.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EmpressScript
{
    internal const int PhysScale = 20;
    internal const float PhysTickrate = (1 / 60f);

    internal static float EmpressLerpf(float start, float end, float t)
    {
        t = Bound(0, t, 1);
        return start + (end - start) * t;
    }

    internal static Vector3 EmpressLerpv(Vector3 from, Vector3 to, float amount)
    {
        return Vec3(EmpressLerpf(from.X, to.X, amount), EmpressLerpf(from.Y, to.Y, amount), EmpressLerpf(from.Z, to.Z, amount));
    }

    internal static float EmpressLerpClamped(float from, float to, float t, bool clamped)
    {
        if (clamped)
        {
            if (from < 2)
            {
                if (to < from)
                    return 0;
                if (t > to)
                    return 1;
            }
            else
            {
                if (t < to)
                    return 1;
                if (t > from)
                    return 0;
            }
        }
        return (t - from) / (to - from);
    }

    internal static void EmpressAnim(Ent self)
    {
        if (Time < self.AnimFinished)
            return;
        self.AnimFinished = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe > 5)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
    }

    internal static void EmpressTouch(Ent self, Ent toucher)
    {
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (SameClipgroup(self, toucher))
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, self))
            return;
        if (toucher == self.Owner || toucher.Owner == self)
            return;
        toucher.HurtAntispam = Time + 0.5f;
        float damage = 20 + (Random() * 4) + (Random() * 2);
        if (self.Bosswave >= 1)
            damage *= 2;
        if (EmpressShouldenrage(self))
            damage = 9999;
        TDamage(toucher, self, self, damage, DeathType.Empress);
    }

    internal static void EmpressTouchframe(Ent self)
    {
        Vector3 emin = self.Absmin;
        Vector3 emax = self.Absmax;
        emin -= V(1, 1, 1);
        emax += V(1, 1, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                EmpressTouch(self, it);
        }
    }

    internal static Vector3 Vec2_3d(Vector3 input)
    {
        Vector3 output = v_forward * -input.X + v_up * -input.Y;
        return output;
    }

    internal static Vector3 RotatedBy(Vector3 point, float radians, Vector3 center)
    {
        Vector3 diff = point - center;
        float xscale = Cos(radians);
        float yscale = Sin(radians);
        Vector3 result = Vector3.Zero;
        result.X = center.X + (diff.X * xscale - diff.Y * yscale);
        result.Y = center.Y + (diff.X * yscale + diff.Y * xscale);
        result.Z = center.Z + diff.Z;
        return result;
    }

    internal static float ToDirection(bool isForward)
    {
        return isForward ? 1 : -1;
    }

    internal static Vector3 DirectionTo(Vector3 org, Vector3 to)
    {
        return Normalize(to - org);
    }

    internal static Vector3 DirectionFrom(Vector3 org, Vector3 to)
    {
        return Normalize(org - to);
    }

    internal static void EmpressDash(Ent self, Vector3 targOrg)
    {
        targOrg += Vec2_3d(V(0, -300, 0));
        if (VLen(self.Origin - targOrg) > 200 * PhysScale)
            targOrg -= DirectionTo(self.Origin, targOrg) * (100 * PhysScale);
        Vector3 toTarget = targOrg - CenterOrViewOfs(self);
        float len = VLen(toTarget);
        float lerpval = EmpressLerpClamped(100 * PhysScale, 600 * PhysScale, len, true);
        float speedCap = 18 * PhysScale;
        if (len > speedCap)
            len = speedCap;
        Vector3 normDir = Normalize(toTarget);
        Vector3 nearVelocity = normDir * len;
        Vector3 farVelocity = toTarget * (1 / 6f);
        self.Velocity = EmpressLerpv(nearVelocity, farVelocity, lerpval);
    }

    internal static float EmpressPickstatePhase1(Ent self, float currentState, float nextState)
    {
        float counter = 0;
        float c1 = counter += 1;
        float c2 = counter += 1;
        float c3 = counter += 1;
        float c4 = counter += 1;
        float c5 = counter += 1;
        float c6 = counter += 1;
        float c7 = counter += 1;
        float c8 = counter += 1;
        float c9 = counter += 1;
        float c10 = counter += 1;
        float remainder = Mod(currentState, counter);
        if (remainder == c1)
            nextState = 2;
        else if (remainder == c2)
            nextState = 8;
        else if (remainder == c3)
            nextState = 6;
        else if (remainder == c4)
            nextState = 8;
        else if (remainder == c5)
            nextState = 5;
        else if (remainder == c6)
            nextState = 2;
        else if (remainder == c7)
            nextState = 8;
        else if (remainder == c8)
            nextState = 4;
        else if (remainder == c9)
            nextState = 8;
        else if (remainder == c10)
            nextState = 5;
        if (self.Health <= (self.MaxHealth * 0.5f))
            nextState = 10;
        return nextState;
    }

    internal static float EmpressPickstatePhase2(Ent self, float currentState, float nextState)
    {
        float counter = 0;
        float c1 = counter += 1;
        float c2 = counter += 1;
        float c3 = counter += 1;
        float c4 = -1;
        if (Skill >= 2)
            c4 = counter += 1;
        float c5 = counter += 1;
        float c6 = counter += 1;
        float c7 = counter += 1;
        float c8 = counter += 1;
        float c9 = counter += 1;
        float c10 = counter += 1;
        float remainder = Mod(currentState, counter);
        if (remainder == c1)
            nextState = 7;
        else if (remainder == c2)
            nextState = 2;
        else if (remainder == c3)
            nextState = 8;
        else if (remainder == c4)
            nextState = 5;
        else if (remainder == c5)
            nextState = 2;
        else if (remainder == c6)
            nextState = 6;
        else if (remainder == c7)
            nextState = 4;
        else if (remainder == c8)
            nextState = 8;
        else if (remainder == c9)
            nextState = 11;
        else if (remainder == c10)
            nextState = 12;
        return nextState;
    }

    internal static float EmpressAccelerate(float vel, float desired, float movespeed)
    {
        if (vel < desired)
        {
            vel += movespeed;
            if (vel < 0 && desired > 0)
                vel += movespeed;
        }
        else if (vel > desired)
        {
            vel -= movespeed;
            if (vel > 0 && desired < 0)
                vel -= movespeed;
        }
        return vel;
    }

    internal static void EmpressFace(Ent self)
    {
        if (!self.Enemy)
            return;
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 targorg = CenterOrViewOfs(self.Enemy);
        Vector3 ideal = VecToAngles(Normalize(targorg - myorg));
        self.Angles = self.Angles with { Y = AngleMods(ideal.Y) };
        self.Angles = self.Angles with { X = AngleMods(ideal.X) };
    }

    internal static void EmpressFly(Ent self, Vector3 desired, float movespeed)
    {
        self.Velocity = self.Velocity with { X = EmpressAccelerate(self.Velocity.X, desired.X, movespeed) };
        self.Velocity = self.Velocity with { Y = EmpressAccelerate(self.Velocity.Y, desired.Y, movespeed) };
        self.Velocity = self.Velocity with { Z = EmpressAccelerate(self.Velocity.Z, desired.Z, movespeed) };
    }

    internal static Vector3 EmpressCrossvel(float j, float progress)
    {
        float angleDegrees = (360 * (j / 4)) + 45;
        Vector3 angleVector = Vector3.Zero;
        angleVector.Y = angleDegrees;
        Vector3 forward = v_forward;
        Vector3 right = v_right;
        Vector3 up = v_up;
        MakeVectors(angleVector);
        Vector3 dirVector = v_forward;
        v_forward = forward;
        right = v_right;
        up = v_up;
        float speedDecay = 1 - progress;
        if (speedDecay < 0)
            speedDecay = 0;
        if (speedDecay > 1)
            speedDecay = 1;
        float currentSpeed = 240 * speedDecay;
        return dirVector * currentSpeed;
    }

    internal static Vector3 VecCircularEdge(float halfwidth, float halfheight)
    {
        float rang = Random() * 360;
        Vector3 angleVector = Vector3.Zero;
        angleVector.Y = rang;
        Vector3 forward = v_forward;
        Vector3 right = v_right;
        Vector3 up = v_up;
        MakeVectors(angleVector);
        Vector3 unit = v_forward;
        v_forward = forward;
        right = v_right;
        up = v_up;
        Vector3 final = Vector3.Zero;
        final.X = unit.X * halfwidth;
        final.Y = unit.Y * halfheight;
        final.Z = 0;
        return final;
    }

    internal static Vector3 VecCircular(float halfwidth, float halfheight)
    {
        float randomAngle = Random() * 360f;
        Vector3 angleVector = Vector3.Zero;
        angleVector.Y = randomAngle;
        Vector3 forward = v_forward;
        Vector3 right = v_right;
        Vector3 up = v_up;
        MakeVectors(angleVector);
        Vector3 unitVector = v_forward;
        v_forward = forward;
        right = v_right;
        up = v_up;
        float rscale = Random();
        Vector3 final = Vector3.Zero;
        final.X = unitVector.X * halfwidth * rscale;
        final.Y = unitVector.Y * halfheight * rscale;
        final.Z = 0;
        return final;
    }

    internal static void EmpressMagic(Ent self, Vector3 spot, float etype, float progress)
    {
        float rscale = 4;
        float velscale = 1;
        float rpos = 0.5f;
        float dcount = 2;
        switch (etype)
        {
            case 1:
                velscale = 0.5f;
                rpos = 0;
                break;
            case 2:
            case 4:
                rscale = 50;
                velscale = 0.5f;
                rpos = 0;
                dcount = 4;
                break;
            case 3:
                rscale = 30;
                velscale = 0.1f;
                rpos = 0;
                break;
            case 5:
                if (progress == 0)
                    dcount = 0;
                else
                    dcount = 5;
                if (progress >= 1)
                    dcount = 0;
                break;
        }
        for (int j = 0; j < dcount; j += 1)
        {
            Vector3 org = spot + v_forward * (Random() * (5 - 4) + 4) + v_up * (Random() * (5 - 4) + 4);
            Vector3 vel = VecCircularEdge(rscale, rscale) * (Random() * (1 - rpos) + rpos);
            float amount = (Random() * 2 + 2) * velscale;
            switch (etype)
            {
                case 2:
                case 4:
                    vel *= 0.005f;
                    vel = EmpressCrossvel(j, progress) * PhysScale;
                    vel += self.Velocity * 0.3f;
                    break;
                case 5:
                    if (progress == 0)
                    {
                        vel = Vec2_3d(V(0, -1, 0)) + VecCircular(1, 1);
                        vel *= PhysScale;
                    }
                    else
                    {
                        vel *= 3;
                        vel.X *= 0.1f;
                        vel.Y *= 0.1f;
                        vel += self.Velocity * 1;
                    }
                    break;
            }
            Particle(org, vel, 133, amount);
        }
    }

    internal static Vector3 VecMatrix(float index, float amount)
    {
        float rotx = ((amount - 0.3f) + (index * 0.1f)) * 0.7f * 360f;
        float roty = ((amount - 0.8f) + (index * 0.3f)) * 0.7f * 360f;
        float rotz = (amount + (index * 0.5f)) * 0.1f * 360f;
        Vector3 combinedAngles = Vector3.Zero;
        combinedAngles.X = rotx;
        combinedAngles.Y = roty;
        combinedAngles.Z = rotz;
        Vector3 forward = v_forward;
        Vector3 right = v_right;
        Vector3 up = v_up;
        MakeVectors(combinedAngles);
        Vector3 result = v_forward;
        v_forward = forward;
        right = v_right;
        up = v_up;
        return result;
    }

    internal static void EmpressClone(Ent self, Vector3 org, Vector3 col, float alph)
    {
        Ent clone = SpawnEntity();
        clone.Classname = "empress_clone";
        SetMovetype(clone, MovetypeNone);
        clone.Model = self.Model;
        clone.Modelindex = self.Modelindex;
        clone.Frame = self.Frame;
        clone.Alpha = alph;
        clone.Solid = SolidNot;
        clone.Effects |= EfAdditive;
        clone.Effects |= EfFullbright;
        clone.Colormod = col;
        clone.Angles = self.Angles;
        clone.Skin = self.Skin;
        clone.Colormap = self.Colormap;
        SubSetFade(clone, Time, 0.5f);
        SetOrigin(clone, org);
        SetSize(clone, self.Mins, self.Maxs);
    }

    internal static void EmpressDraw(Ent self)
    {
        if (Time < self.IdleFinished)
            return;
        self.IdleFinished = Time + FramePeriod;
        Vector3 myCenter = CenterOrViewOfs(self);
        float currentState = self.EmpressAi[0];
        float colorscale = 1;
        float clonesMax = 0;
        float cloneCount = 0;
        float off1 = 0;
        float off2 = 0;
        float off3 = 0;
        if (currentState == 8 || currentState == 9)
        {
            off1 = EmpressLerpClamped(0, 30, self.EmpressAi[1], true) * EmpressLerpClamped(90, 30, self.EmpressAi[1], true);
            off2 = EmpressLerpClamped(0, 30, self.EmpressAi[1], true) * EmpressLerpClamped(90, 70, self.EmpressAi[1], true);
            off3 = EmpressLerpClamped(0, 15, self.EmpressAi[1], true) * EmpressLerpClamped(45, 30, self.EmpressAi[1], true);
            colorscale *= 1 - off3;
            clonesMax = 4;
            cloneCount = 3;
        }
        else if (currentState == 10)
        {
            off1 = EmpressLerpClamped(30, 90, self.EmpressAi[1], true) * EmpressLerpClamped(165, 90, self.EmpressAi[1], true);
            off2 = EmpressLerpClamped(0, 60, self.EmpressAi[1], true) * EmpressLerpClamped(180, 120, self.EmpressAi[1], true);
            off3 = EmpressLerpClamped(0, 60, self.EmpressAi[1], true) * EmpressLerpClamped(180, 120, self.EmpressAi[1], true);
            colorscale *= 1 - off3;
            cloneCount = 4;
        }
        if (clonesMax + cloneCount > 0)
        {
            for (float j = -clonesMax; j <= clonesMax + cloneCount; j += 1)
            {
                if (j == 0)
                    continue;
                Vector3 col = V(1, 1, 1);
                float alph = 1;
                Vector3 position = myCenter;
                if (currentState == 8 || currentState == 9)
                {
                    float hue = (j + 5) / 10;
                    float amount = 200;
                    Vector3 rot = VecMatrix(j, Time);
                    amount += EmpressLerpClamped(90, 0, self.EmpressAi[1], true);
                    Vector3 spinningpoint = rot * amount * off1;
                    float lerpval = EmpressLerpClamped(90, 0, self.EmpressAi[1], true);
                    col = HslToRgb(Vec3(hue, 1, EmpressLerpf(0.5f, 1, lerpval))) * 0.8f * off2;
                    alph /= 3;
                    position += RotatedBy(spinningpoint, self.EmpressAi[1] / 180 * (MathF.PI * 2), Vector3.Zero);
                }
                else if (currentState == 10)
                {
                    if (self.EmpressAi[1] >= 90)
                    {
                        float counter = j;
                        if (counter < 0)
                            counter += 1;
                        float angleDegrees = ((counter + 0.5f) * 45) + (360 * Time);
                        Vector3 angleVector = Vector3.Zero;
                        angleVector.Y = angleDegrees;
                        Vector3 forward = v_forward;
                        Vector3 right = v_right;
                        Vector3 up = v_up;
                        MakeVectors(angleVector);
                        Vector3 dirVector = v_forward;
                        v_forward = forward;
                        right = v_right;
                        up = v_up;
                        Vector3 vec = dirVector;
                        Vector3 offset = Vec2_3d(Vec2(600 * off1, 150 * off1));
                        vec.X *= offset.X;
                        vec.Y *= offset.Y;
                        vec.Z *= offset.Z;
                        position += vec;
                    }
                    else
                        position += 200 * Vec2_3d(V(1, 0, 0) * j) * off1;
                    col = V(1, 1, 1) * 0.8f * off2 * colorscale;
                    alph /= 3;
                }
                if (j > clonesMax)
                {
                    float lerpval2 = EmpressLerpClamped(30, 70, self.EmpressAi[1], true);
                    if (lerpval2 == 0)
                        continue;
                    position = myCenter + self.Velocity * -3 * (j - 4) * lerpval2;
                    col *= 1 - off3;
                }
                EmpressClone(self, position, col, alph);
            }
        }
    }

    internal static bool EmpressIsphase2(Ent self)
    {
        if (self.Bosswave != 1)
            return (self.Bosswave == 3);
        return true;
    }

    internal static bool EmpressIsenraged(Ent self)
    {
        if (self.Bosswave != 2)
            return (self.Bosswave == 3);
        return true;
    }

    internal static bool EmpressShouldenrage(Ent self)
    {
        return Cvars.EmpressEnraged;
    }

    internal static void EmpressAiThink(Ent self)
    {
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 myCenter = CenterOrViewOfs(self);
        float baseSpeed = 12 * PhysScale;
        float minDist = 40;
        float speedScale = 0.5f * PhysScale;
        float pstreakDamage = 45;
        float pstrikeDamage = 50;
        float psundanceDamage = 50;
        float peverlastingDamage = 40;
        float maxrange = 6400;
        bool isPhase2 = EmpressIsphase2(self);
        bool isExpert = (Skill >= 2);
        bool isExpertPhase2 = (isPhase2 && isExpert);
        bool shouldEnrage = EmpressShouldenrage(self);
        if (self.Health >= self.MaxHealth && shouldEnrage && !EmpressIsenraged(self))
            self.Bosswave += 2;
        float skillscale = 0;
        if (isPhase2)
        {
            skillscale += 15;
            pstreakDamage = 50;
            psundanceDamage = 60;
            peverlastingDamage = 50;
        }
        if (isExpert)
            skillscale += 5;
        if (shouldEnrage)
        {
            pstreakDamage = 9999;
            pstrikeDamage = 9999;
            psundanceDamage = 9999;
            peverlastingDamage = 9999;
        }
        switch (self.EmpressAi[0])
        {
            case 0:
                if (self.EmpressAi[1] == 0)
                {
                    self.Velocity = Vec2_3d(V(0, 5, 0)) * PhysScale;
                    EmpressProjectilesScript.EmpressAuroraCreate(self, myCenter + Vec2_3d(V(0, -80, 0)));
                }
                else if (self.EmpressAi[1] == 10)
                    PlaySound(self, ChVoice, "empress/appear.wav", 1, AttnBoss);
                self.Velocity *= 0.95f;
                if (self.EmpressAi[1] > 10 && self.EmpressAi[1] < 150)
                {
                    for (int j = 0; j < 2; j += 1)
                    {
                        Vector3 offset = VecCircular((30 * 3) * PhysScale, (30 * 3) * PhysScale) + Vec2_3d(V(0, -150, 0));
                        offset.X *= Crandom();
                        offset.Y *= Crandom();
                        offset.Z *= Crandom();
                        Vector3 org = myCenter + offset;
                        Vector3 vel = RandomVec() * 0.8f;
                        vel.Z -= 3;
                        vel *= PhysScale;
                        Particle(org, vel, 133, 4);
                    }
                }
                self.EmpressAi[1] += 1;
                self.Alpha = Bound(0, self.EmpressAi[1] / 180, 1);
                if (self.EmpressAi[1] >= 180)
                {
                    if (shouldEnrage && !EmpressIsenraged(self))
                        self.Bosswave += 2;
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                    PlanteraScript.BossFindTarget(self);
                }
                break;
            case 1:
            {
                float aframe = (self.Bosswave > 0) ? 20 : 45;
                if (self.EmpressAi[1] <= 10)
                {
                    if (self.EmpressAi[1] == 0)
                    {
                        PlanteraScript.BossFindTarget(self);
                        EmpressFace(self);
                    }
                    if (!self.Enemy || self.Enemy.Health < 1)
                    {
                        self.EmpressAi[0] = 13;
                        self.EmpressAi[1] = 0;
                        self.EmpressAi[2] += 1;
                        self.Velocity *= 0.25f;
                        break;
                    }
                    Vector3 center = CenterOrViewOfs(self.Enemy);
                    EmpressDash(self, center);
                }
                if (VLen(self.Velocity) > 16 * PhysScale && self.EmpressAi[1] > 10)
                    self.Velocity *= 0.5f;
                self.Velocity *= 0.92f;
                self.EmpressAi[1] += 1;
                if (!(self.EmpressAi[1] >= aframe))
                    break;
                float currentState = self.EmpressAi[2];
                float nextState = 2;
                if (self.Bosswave == 0)
                    nextState = EmpressPickstatePhase1(self, currentState, nextState);
                else
                    nextState = EmpressPickstatePhase2(self, currentState, nextState);
                PlanteraScript.BossFindTarget(self);
                if (!self.Enemy || self.Enemy.Health < 1 || VLen(self.Enemy.Origin - self.Origin) > maxrange)
                    nextState = 13;
                if (nextState == 8)
                    nextState = 9;
                if (isExpert && nextState != 5 && nextState != 12)
                {
                    Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                    Vector3 rawDir = self.Origin - targOrg;
                    Vector3 normDir = Normalize(rawDir);
                    Vector3 toTarget = targOrg - self.Origin;
                    float currentDistance = VLen(rawDir);
                    float dirMult = 1;
                    if (Dot(toTarget, v_right) < 0)
                        dirMult = -1;
                    float finalRadians = 1.570796f * dirMult;
                    Vector3 rotatedDir = RotatedBy(normDir, finalRadians, Vector3.Zero);
                    Vector3 corrected = Vector3.Zero;
                    if (currentDistance > 400)
                        corrected = normDir * -10;
                    else if (currentDistance < (400 - 50))
                        corrected = normDir;
                    Vector3 final = (rotatedDir * 0.8f) + (corrected * 0.4f);
                    if (VLen(final) <= 0)
                        final = rotatedDir;
                    final = Normalize(final);
                    self.Velocity = final * (20 * PhysScale);
                }
                self.EmpressAi[0] = nextState;
                self.EmpressAi[1] = 0;
                self.EmpressAi[2] += 1;
                break;
            }
            case 2:
            {
                if (self.EmpressAi[1] == 0)
                    PlaySound(self, ChVoice, "empress/rapidfire.wav", 1, AttnBoss);
                float sscale = 90 - skillscale;
                Vector3 offset = Vec2_3d(V(-55, -30, 0));
                Vector3 offset2 = Vec2_3d(V(-150, -250, 0));
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                EmpressFace(self);
                Vector3 destination = targOrg + offset2;
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale);
                if (self.EmpressAi[1] < 60)
                    EmpressMagic(self, myCenter + offset, 1, EmpressLerpClamped(0, 60, self.EmpressAi[1], true));
                float nextShot = 3;
                if (isExpert)
                    nextShot = 2;
                if (Mod(self.EmpressAi[1], nextShot) == 0 && self.EmpressAi[1] < 60)
                {
                    Vector3 shotvel = RotatedBy(Vec2_3d(V(0, -6, 0)), MathF.PI / 2 * (Random() * 2 - 1), Vector3.Zero) * PhysScale;
                    if (isExpertPhase2)
                        shotvel = RotatedBy(Vec2_3d(V(0, -10, 0)), MathF.PI * 2 * Random(), Vector3.Zero) * PhysScale;
                    float fired = 0;
                    Ent prev = World;
                    foreach (Ent it in Clients())
                    {
                        if (!(IsPlayer(it) && it.Health > 0 && DamageValidTarget(it, self)))
                            continue;
                        if (VLen(self.Origin - it.Origin) > 48000)
                            continue;
                        if (prev && VLen(it.Origin - prev.Origin) < 2000)
                            continue;
                        prev = it;
                        EmpressProjectilesScript.EmpressRainbowstreakCreate(self, myCenter + offset, shotvel, it, pstreakDamage, shouldEnrage);
                        fired += 1;
                        if (fired > 3)
                            break;
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 60 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 3:
            {
                self.EmpressAi[1] += 1;
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                Vector3 offset = Vec2_3d(V(150, -250, 0));
                EmpressFace(self);
                Vector3 destination = targOrg + offset;
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale);
                if (Mod(self.EmpressAi[1], 180) == 0)
                {
                    Vector3 org = targOrg + Vec2_3d(V(0, -100, 0));
                    EmpressProjectilesScript.EmpressAuroraCreate(self, org);
                }
                if (self.EmpressAi[1] >= 120)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 4:
            {
                float sscale = 20 - skillscale;
                if (self.EmpressAi[1] == 0)
                    PlaySound(self, ChVoice, "empress/bigblast.wav", 1, AttnBoss);
                if (self.EmpressAi[1] >= 6 && self.EmpressAi[1] < 54)
                {
                    EmpressMagic(self, myCenter + Vec2_3d(V(-55, -20, 0)), 2, EmpressLerpClamped(0, 100, self.EmpressAi[1], true));
                    EmpressMagic(self, myCenter + Vec2_3d(V(55, -20, 0)), 4, EmpressLerpClamped(0, 100, self.EmpressAi[1], true));
                }
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                Vector3 offset = Vec2_3d(V(0, -350, 0));
                EmpressFace(self);
                Vector3 destination = targOrg + offset;
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale);
                if (Mod(self.EmpressAi[1], 4) == 0 && self.EmpressAi[1] < 100)
                {
                    for (int j = 0; j < 1; j += 1)
                    {
                        float rotamount = Floor(self.EmpressAi[1] / 4);
                        if (VLen(self.Origin - targOrg) > 2400 * PhysScale)
                            continue;
                        float lanceDeg = 22.5f + (rotamount * 45);
                        Vector3 ang2 = Vector3.Zero;
                        ang2.Y = lanceDeg;
                        Vector3 forward = v_forward;
                        Vector3 right = v_right;
                        Vector3 up = v_up;
                        MakeVectors(ang2);
                        Vector3 dirVector = v_forward;
                        v_forward = forward;
                        right = v_right;
                        up = v_up;
                        if (!isExpert)
                        {
                            if (dirVector.X > 0)
                                dirVector.X += 0.5f;
                            else
                                dirVector.X -= 0.5f;
                        }
                        dirVector = Normalize(dirVector);
                        float rad = 300;
                        if (isExpert)
                            rad = 450;
                        float fired = 0;
                        Ent prev = World;
                        foreach (Ent it in Clients())
                        {
                            if (!(IsPlayer(it) && it.Health > 0 && DamageValidTarget(it, self)))
                                continue;
                            if (VLen(self.Origin - it.Origin) > 48000)
                                continue;
                            if (prev && VLen(it.Origin - prev.Origin) < 2000)
                                continue;
                            prev = it;
                            Vector3 torg = CenterOrViewOfs(it);
                            Vector3 dirvec = dirVector;
                            Vector3 targVel = it.Velocity;
                            Vector3 normVel = Normalize(targVel);
                            if (Dot(normVel, dirvec) > 0)
                                dirvec *= -1;
                            float lead = 1.5f;
                            Vector3 dirLead = torg + (targVel * lead);
                            Vector3 stagger = torg + (dirvec * rad) - (targVel * 0.5f);
                            if (VLen(stagger - torg) < rad)
                            {
                                Vector3 newdir = torg - stagger;
                                if (newdir == Vector3.Zero)
                                    newdir = dirvec;
                                stagger = torg - (Normalize(newdir) * rad);
                            }
                            Vector3 v4 = Normalize(dirLead - stagger);
                            EmpressProjectilesScript.EmpressLanceCreate(self, stagger, shouldEnrage, v4, pstrikeDamage, self.EmpressAi[1] / 100);
                            fired += 1;
                            if (fired > 3)
                                break;
                        }
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 100 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 5:
            {
                if (self.EmpressAi[1] == 0)
                    PlaySound(self, ChVoice, "empress/rainbow.wav", 1, AttnBoss);
                float sscale = 30;
                sscale -= skillscale;
                Vector3 shotOffset = Vec2_3d(V(55, -30, 0));
                if (self.EmpressAi[1] < 42)
                    EmpressMagic(self, myCenter + shotOffset, 3, EmpressLerpClamped(0, 42, self.EmpressAi[1], true));
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                EmpressFace(self);
                Vector3 offset = Vec2_3d(V(0, -350, 0));
                Vector3 destination = targOrg + offset;
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale);
                if (Mod(self.EmpressAi[1], 42) == 0 && self.EmpressAi[1] < 42)
                {
                    float startDeg = Random() * 360;
                    float total = 13;
                    float step = 1 / total;
                    for (float j = 0; j < 1; j += step)
                    {
                        float angleDegrees = 90 + (360 * j) + startDeg;
                        Vector3 ang2 = Vector3.Zero;
                        ang2.Y = angleDegrees;
                        Vector3 forward = v_forward;
                        Vector3 right = v_right;
                        Vector3 up = v_up;
                        MakeVectors(ang2);
                        Vector3 launchDir = v_forward;
                        Vector3 tangent = Vector3.Zero;
                        tangent.Y = angleDegrees - 90;
                        MakeVectors(tangent);
                        Vector3 sideStep = v_forward * 30;
                        v_forward = forward;
                        right = v_right;
                        up = v_up;
                        Vector3 org = myCenter + sideStep;
                        org.Z = myCenter.Z;
                        Vector3 vel = launchDir * (15 * PhysScale);
                        EmpressProjectilesScript.EmpressEverlastingCreate(self, org, vel, self.Enemy, peverlastingDamage, j, shouldEnrage);
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 42 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 6:
            {
                float sscale = 120 - skillscale;
                Vector3 poffset = Vec2_3d(V(0, -100, 0));
                Vector3 porg = myCenter + poffset;
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                EmpressFace(self);
                Vector3 offset = Vec2_3d(V(-80, -500, 0));
                Vector3 destination = targOrg + offset;
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed * 0.3f, speedScale * 0.7f);
                if (Mod(self.EmpressAi[1], 60) == 0 && self.EmpressAi[1] < 180)
                {
                    float cycle = Floor(self.EmpressAi[1] / 60);
                    float rotStagger = cycle * 15;
                    float scount = 6;
                    if (isExpert)
                        scount = 8;
                    float step = 360 / scount;
                    for (int j = 0; j < scount; j += 1)
                    {
                        float rayDeg = (j * step) + rotStagger;
                        float rad = rayDeg * 0.01745329f;
                        Vector3 rayDir = (v_right * Cos(rad)) + (v_up * Sin(rad));
                        rayDir = Normalize(rayDir);
                        EmpressProjectilesScript.EmpressSundanceCreate(self, porg, rayDir, psundanceDamage, j / scount, shouldEnrage);
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 180 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 7:
            {
                float sscale = 20;
                float sscale2 = 60;
                float slimit = sscale2 * 4;
                if (isExpert)
                {
                    sscale = 40;
                    sscale2 = 40;
                    slimit = sscale2 * 6;
                }
                sscale -= skillscale;
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                EmpressFace(self);
                Vector3 offset = Vec2_3d(V(0, -350, 0));
                Vector3 destination = targOrg + offset;
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale);
                if (Mod(self.EmpressAi[1], sscale2) == 0 && self.EmpressAi[1] < slimit)
                {
                    PlaySound(self, ChWeaponSingle, "empress/bigblast.wav", 1, AttnBoss);
                    float curPattern = Floor(self.EmpressAi[1] / sscale2);
                    float offs1 = 13;
                    float offs2 = 150;
                    float totaldist = offs1 * offs2;
                    Vector3 center = targOrg;
                    if (VLen(self.Origin - center) <= 3200 * PhysScale)
                    {
                        Vector3 offset2 = Vector3.Zero;
                        Vector3 dir = Vector3.Zero;
                        float targOffs1 = 0.4f;
                        float targOffs2 = 1.4f;
                        float speedscale = 1;
                        if (isExpert)
                        {
                            offs1 += 5;
                            offs2 += 50;
                            speedscale *= 1;
                            totaldist *= 0.5f;
                        }
                        switch (curPattern)
                        {
                            case 0:
                                center.X = center.X + (((0 - totaldist) / 2) * speedscale);
                                offset2.Y = totaldist;
                                dir.X = 1;
                                break;
                            case 1:
                                center.X = center.X + ((totaldist / 2) * speedscale);
                                center.Y = center.Y + ((offs2 / 2) * speedscale);
                                offset2.Y = totaldist;
                                dir.X = -1;
                                break;
                            case 2:
                                center.X = center.X + ((0 - totaldist) * targOffs1 * speedscale);
                                center.Y = center.Y + ((0 - totaldist) * targOffs1 * speedscale);
                                offset2.X = totaldist * targOffs2;
                                dir.X = 1;
                                dir.Y = 1;
                                break;
                            case 3:
                                center.X = center.X + ((totaldist * targOffs1 + offs2 / 2) * speedscale);
                                center.Y = center.Y + (((0 - totaldist) * targOffs1) * speedscale);
                                offset2.Y = (0 - totaldist) * targOffs2;
                                dir.X = -1;
                                dir.Y = 1;
                                break;
                            case 4:
                                center.X = center.X + ((0 - totaldist) * targOffs1 * speedscale);
                                center.Y = center.Y + (totaldist * targOffs1 * speedscale);
                                offset2.X = totaldist * targOffs2;
                                dir = targOrg - center;
                                break;
                            case 5:
                                center.X = center.X + ((totaldist * targOffs1 + offs2 / 2) * speedscale);
                                center.Y = center.Y + (totaldist * targOffs1 * speedscale);
                                offset2.Y = (0 - totaldist) * targOffs2;
                                dir = targOrg - center;
                                break;
                        }
                        if (VLen(dir) > 0)
                            dir = Normalize(dir);
                        else
                            dir = V(1, 0, 0);
                        for (float j = 0; j <= 1; j += 1 / offs1)
                        {
                            Vector3 org = center + offset2 * (j - 0.5f);
                            org.Z = targOrg.Z;
                            Vector3 v3 = dir;
                            if (isExpert)
                            {
                                Vector3 targVel = self.Enemy.Velocity * 20 * j;
                                Vector3 lead = DirectionTo(self.Origin, targOrg + targVel);
                                Vector3 dirNorm = (VLen(lead) > 0) ? Normalize(lead) : dir;
                                v3 = (dir * 0.25f) + (dirNorm * 0.75f);
                            }
                            if (VLen(v3) > 0)
                                v3 = Normalize(v3);
                            else
                                v3 = V(1, 0, 0);
                            EmpressProjectilesScript.EmpressLanceCreate(self, org, shouldEnrage, v3, pstrikeDamage, j);
                        }
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= slimit + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 8:
            case 9:
            {
                if (self.EmpressAi[1] == 0)
                    EmpressFace(self);
                float sscale = 20 - skillscale;
                EmpressMagic(self, myCenter, 5, EmpressLerpClamped(40, 90, self.EmpressAi[1], true));
                float dir = (self.EmpressAi[0] != 8) ? 1 : -1;
                dir *= -1;
                if (self.EmpressAi[1] <= 40)
                {
                    if (self.EmpressAi[1] == 20)
                        PlaySound(self, ChVoice, "empress/charge.wav", 1, AttnBoss);
                    Vector3 destination = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                    destination += Vec2_3d(Vec2(dir * -550, 0));
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale * 2);
                    if (self.EmpressAi[1] == 40)
                        self.Velocity *= 0.3f;
                }
                else if (self.EmpressAi[1] <= 90)
                {
                    self.Velocity = EmpressLerpv(self.Velocity, Vec2_3d(Vec2(dir * 50, 0)) * PhysScale, 0.05f);
                    if (self.EmpressAi[1] == 90)
                        self.Velocity *= 0.7f;
                }
                else
                    self.Velocity *= 0.92f;
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 90 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 10:
            {
                float sscale = 20 - skillscale;
                if (self.EmpressAi[1] == 0)
                    PlaySound(self, ChVoice, "empress/appear.wav", 1, AttnBoss);
                self.Velocity *= 0.95f;
                if (self.EmpressAi[1] == 90)
                {
                    if (self.Bosswave == 0)
                        self.Bosswave = 1;
                    else if (self.Bosswave == 2)
                        self.Bosswave = 3;
                    Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                    SetOrigin(self, targOrg + Vec2_3d(V(0, -250, 0)));
                    EmpressFace(self);
                    self.Angles = self.Angles with { X = 0 };
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 180 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                    self.EmpressAi[2] = 0;
                }
                break;
            }
            case 11:
            {
                if (self.EmpressAi[1] == 0)
                    PlaySound(self, ChVoice, "empress/bigblast.wav", 1, AttnBoss);
                float sscale = 20 - skillscale;
                if (self.EmpressAi[1] >= 6 && self.EmpressAi[1] < 54)
                {
                    EmpressMagic(self, myCenter + Vec2_3d(V(-55, -20, 0)), 2, EmpressLerpClamped(0, 100, self.EmpressAi[1], true));
                    EmpressMagic(self, myCenter + Vec2_3d(V(55, -20, 0)), 4, EmpressLerpClamped(0, 100, self.EmpressAi[1], true));
                }
                Vector3 targOrg = (!self.Enemy) ? myCenter : CenterOrViewOfs(self.Enemy);
                Vector3 destination = targOrg + Vec2_3d(V(0, -350, 0));
                if (VLen(self.Origin - destination) > minDist)
                    EmpressFly(self, DirectionTo(self.Origin, destination) * baseSpeed, speedScale);
                if (Mod(self.EmpressAi[1], 3) == 0 && self.EmpressAi[1] < 100)
                {
                    for (int j = 0; j < 1; j += 1)
                    {
                        float fired = 0;
                        Ent prev = World;
                        foreach (Ent it in Clients())
                        {
                            if (!(IsPlayer(it) && it.Health > 0 && DamageValidTarget(it, self)))
                                continue;
                            if (VLen(self.Origin - it.Origin) > 48000)
                                continue;
                            if (prev && VLen(it.Origin - prev.Origin) < 2000)
                                continue;
                            prev = it;
                            Vector3 vdir = it.Velocity * -1;
                            Vector3 torg = CenterOrViewOfs(it);
                            Vector3 vertBias = V(0, 0, 1);
                            Vector3 v = Vector3.Zero;
                            if (VLen(vdir) <= 0)
                                v = vertBias;
                            else
                                v = Normalize(vdir);
                            float rad = 800;
                            float lead = 1.5f;
                            Vector3 dirLead = torg + (it.Velocity * lead);
                            Vector3 stagger = torg + (v * rad);
                            if (VLen(stagger - torg) < rad)
                            {
                                Vector3 newdir = torg - stagger;
                                if (newdir == Vector3.Zero)
                                    newdir = v;
                                Vector3 normDir = v;
                                if (VLen(newdir) > 0)
                                    normDir = Normalize(newdir);
                                stagger = torg - (normDir * rad);
                            }
                            Vector3 v2 = Normalize(dirLead - stagger);
                            EmpressProjectilesScript.EmpressLanceCreate(self, stagger, shouldEnrage, v2, pstrikeDamage, self.EmpressAi[1] / 100);
                            fired += 1;
                            if (fired > 3)
                                break;
                        }
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 100 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 12:
            {
                float sscale = 90 - skillscale;
                Vector3 offset = Vec2_3d(V(-55, -30, 0));
                if (self.EmpressAi[1] == 0)
                {
                    PlaySound(self, ChVoice, "empress/wave.wav", 1, AttnBoss);
                    self.Velocity = Vec2_3d(V(0, -12, 0)) * PhysScale;
                }
                self.Velocity *= 0.95f;
                bool doFire = (self.EmpressAi[1] < 60 && self.EmpressAi[1] >= 10);
                if (doFire)
                    EmpressMagic(self, myCenter + offset, 1, EmpressLerpClamped(0, 60, self.EmpressAi[1], true));
                float fireframe = 6;
                if (isExpert)
                    fireframe = 4;
                float pspeed = (self.EmpressAi[1] - 10) / 50;
                pspeed *= PhysScale;
                if (Mod(self.EmpressAi[1], fireframe) == 0 && doFire)
                {
                    Vector3 shotvel = RotatedBy(Vec2_3d(V(0, -20, 0)), MathF.PI * 2 * pspeed, Vector3.Zero);
                    float fired = 0;
                    Ent prev = World;
                    foreach (Ent it in Clients())
                    {
                        if (!(IsPlayer(it) && it.Health > 0 && DamageValidTarget(it, self)))
                            continue;
                        if (VLen(self.Origin - it.Origin) > 48000)
                            continue;
                        if (prev && VLen(it.Origin - prev.Origin) < 2000)
                            continue;
                        prev = it;
                        EmpressProjectilesScript.EmpressRainbowstreakCreate(self, myCenter + offset, shotvel, it, pstreakDamage, shouldEnrage);
                        fired += 1;
                        if (fired > 3)
                            break;
                    }
                }
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 60 + sscale)
                {
                    self.EmpressAi[0] = 1;
                    self.EmpressAi[1] = 0;
                }
                break;
            }
            case 13:
                if (self.EmpressAi[1] == 0)
                {
                    if (Random() < 0.15f)
                        PlaySound(self, ChVoice, "empress/wave.wav", 1, AttnBoss);
                    self.Angles = self.Angles with { X = 0 };
                }
                self.Velocity *= 0.95f;
                PlanteraScript.BossFindTarget(self);
                self.EmpressAi[1] += 1;
                if (self.EmpressAi[1] >= 20)
                    self.EmpressAi[1] = 0;
                if (!self.Enemy)
                    break;
                self.EmpressAi[0] = 1;
                self.EmpressAi[1] = 0;
                break;
        }
    }

    internal static void EmpressThink(Ent self)
    {
        self.Nextthink = Time + TickRate;
        SetThink(self, EmpressThink);
        EmpressAnim(self);
        EmpressTouchframe(self);
        EmpressAiThink(self);
        EmpressDraw(self);
    }

    internal static void EmpressPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        PlaySound(self, ChVoice, "empress/pain.wav", 1, AttnBoss);
        self.PainFinished = Time + 0.2f;
    }

    internal static void GibEmpress(Ent self)
    {
        PlaySound(self, ChVoice, "empress/death.wav", 1, AttnBoss);
        SetTouch(self, null);
        Broadcast("empress_gibsplash", self.Origin, self.Health);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void EmpressDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibEmpress(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GibEmpress(self);
        Delete(self);
    }

    internal static void SpawnMonsterEmpress(Ent self) { MonsterStart(self, true, Monsters.Empress); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Bosswave = 0;
        actor.YawSpeed = 10;
        actor.Effects |= EfFullbright;
        actor.Effects |= EfDimlight;
        actor.Pos1 = actor.Origin;
        SetMovetype(actor, MovetypeNoclip);
        actor.Health = 6000;
        actor.ThStand = EmpressThink;
        actor.ThWalk = EmpressThink;
        actor.ThRun = EmpressThink;
        actor.ThPain = EmpressPain;
        actor.ThDie = EmpressDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        return true;
    }
}
