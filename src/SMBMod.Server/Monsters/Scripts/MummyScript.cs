#nullable disable warnings
// Converted from common/monsters/monster/mummy.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MummyScript
{
    internal const int AnimMummyStand = 0;
    internal const int AnimMummyWalk = 15;
    internal const int AnimMummyRun = 34;
    internal const int AnimMummyAtta = 52;
    internal const int AnimMummyAttb = 65;
    internal const int AnimMummyAttc = 79;
    internal const int AnimMummyPaina = 91;
    internal const int AnimMummyPainb = 103;
    internal const int AnimMummyPainc = 131;
    internal const int AnimMummyPaind = 149;
    internal const int AnimMummyPaine = 162;
    internal const int MummyStrong = 1 << (2);

    internal static void MummyStand1(Ent self)
    {
        SetThink(self, MummyStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 15)
            self.Walkframe = 0;
        self.Frame = AnimMummyStand + self.Walkframe;
        AiStand(self);
    }

    internal static void MummyWalk19(Ent self)
    {
        SetAnimofs(self, AnimMummyWalk, 19, MummyWalk1);
        AiWalk(self, 0);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
    }

    internal static void MummyWalk18(Ent self) { SetAnimofs(self, AnimMummyWalk, 18, MummyWalk19); AiWalk(self, 0); }
    internal static void MummyWalk17(Ent self) { SetAnimofs(self, AnimMummyWalk, 17, MummyWalk18); AiWalk(self, 0); }
    internal static void MummyWalk16(Ent self) { SetAnimofs(self, AnimMummyWalk, 16, MummyWalk17); AiWalk(self, 0); }
    internal static void MummyWalk15(Ent self) { SetAnimofs(self, AnimMummyWalk, 15, MummyWalk16); AiWalk(self, 0); }
    internal static void MummyWalk14(Ent self) { SetAnimofs(self, AnimMummyWalk, 14, MummyWalk15); AiWalk(self, 0); }
    internal static void MummyWalk13(Ent self) { SetAnimofs(self, AnimMummyWalk, 13, MummyWalk14); AiWalk(self, 2); }
    internal static void MummyWalk12(Ent self) { SetAnimofs(self, AnimMummyWalk, 12, MummyWalk13); AiWalk(self, 4); }
    internal static void MummyWalk11(Ent self) { SetAnimofs(self, AnimMummyWalk, 11, MummyWalk12); AiWalk(self, 3); }
    internal static void MummyWalk10(Ent self) { SetAnimofs(self, AnimMummyWalk, 10, MummyWalk11); AiWalk(self, 0); }
    internal static void MummyWalk9(Ent self) { SetAnimofs(self, AnimMummyWalk, 9, MummyWalk10); AiWalk(self, 0); }
    internal static void MummyWalk8(Ent self) { SetAnimofs(self, AnimMummyWalk, 8, MummyWalk9); AiWalk(self, 0); }
    internal static void MummyWalk7(Ent self) { SetAnimofs(self, AnimMummyWalk, 7, MummyWalk8); AiWalk(self, 0); }
    internal static void MummyWalk6(Ent self) { SetAnimofs(self, AnimMummyWalk, 6, MummyWalk7); AiWalk(self, 0); }
    internal static void MummyWalk5(Ent self) { SetAnimofs(self, AnimMummyWalk, 5, MummyWalk6); AiWalk(self, 2); }
    internal static void MummyWalk4(Ent self) { SetAnimofs(self, AnimMummyWalk, 4, MummyWalk5); AiWalk(self, 4); }
    internal static void MummyWalk3(Ent self) { SetAnimofs(self, AnimMummyWalk, 3, MummyWalk4); AiWalk(self, 5); }
    internal static void MummyWalk2(Ent self) { SetAnimofs(self, AnimMummyWalk, 2, MummyWalk3); AiWalk(self, 3); }
    internal static void MummyWalk1(Ent self) { SetAnimofs(self, AnimMummyWalk, 1, MummyWalk2); AiWalk(self, 0); }

    internal static void MummyRun18(Ent self)
    {
        SetAnimofs(self, AnimMummyRun, 18, MummyRun1);
        AiRun(self, 16);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "zombie/z_idle1.wav", 1, AttnIdle);
    }

    internal static void MummyRun17(Ent self) { SetAnimofs(self, AnimMummyRun, 17, MummyRun18); AiRun(self, 6); }
    internal static void MummyRun16(Ent self) { SetAnimofs(self, AnimMummyRun, 16, MummyRun17); AiRun(self, 14); }
    internal static void MummyRun15(Ent self) { SetAnimofs(self, AnimMummyRun, 15, MummyRun16); AiRun(self, 12); }
    internal static void MummyRun14(Ent self) { SetAnimofs(self, AnimMummyRun, 14, MummyRun15); AiRun(self, 8); }
    internal static void MummyRun13(Ent self) { SetAnimofs(self, AnimMummyRun, 13, MummyRun14); AiRun(self, 4); }
    internal static void MummyRun12(Ent self) { SetAnimofs(self, AnimMummyRun, 12, MummyRun13); AiRun(self, 0); }
    internal static void MummyRun11(Ent self) { SetAnimofs(self, AnimMummyRun, 11, MummyRun12); AiRun(self, 0); }
    internal static void MummyRun10(Ent self) { SetAnimofs(self, AnimMummyRun, 10, MummyRun11); AiRun(self, 0); }
    internal static void MummyRun9(Ent self) { SetAnimofs(self, AnimMummyRun, 9, MummyRun10); AiRun(self, 4); }
    internal static void MummyRun8(Ent self) { SetAnimofs(self, AnimMummyRun, 8, MummyRun9); AiRun(self, 8); }
    internal static void MummyRun7(Ent self) { SetAnimofs(self, AnimMummyRun, 7, MummyRun8); AiRun(self, 8); }
    internal static void MummyRun6(Ent self) { SetAnimofs(self, AnimMummyRun, 6, MummyRun7); AiRun(self, 6); }
    internal static void MummyRun5(Ent self) { SetAnimofs(self, AnimMummyRun, 5, MummyRun6); AiRun(self, 4); }
    internal static void MummyRun4(Ent self) { SetAnimofs(self, AnimMummyRun, 4, MummyRun5); AiRun(self, 2); }
    internal static void MummyRun3(Ent self) { SetAnimofs(self, AnimMummyRun, 3, MummyRun4); AiRun(self, 0); }
    internal static void MummyRun2(Ent self) { SetAnimofs(self, AnimMummyRun, 2, MummyRun3); AiRun(self, 2); }
    internal static void MummyRun1(Ent self) { SetAnimofs(self, AnimMummyRun, 1, MummyRun2); AiRun(self, 2); self.Inpain = 0; }
    internal static void MummyGrenadeRemove(Ent self, Ent toucher) { Delete(self); }

    internal static void MummyGrenadeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage != 0)
        {
            float mummyDamage = 15 + Random() * 15;
            TDamage(toucher, self, self.Owner, mummyDamage, self.Projectiledeathtype);
            PlaySound(self, ChWeaponSingle, "zombie/z_hit.wav", 1, AttnNorm);
            Delete(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "zombie/z_miss.wav", 1, AttnNorm);
        self.Velocity = Vector3.Zero;
        self.Avelocity = Vector3.Zero;
        SetTouch(self, MummyGrenadeRemove);
    }

    internal static void MummyFireGrenade(Ent self, Vector3 st)
    {
        PlaySound(self, ChWeaponSingle, "zombie/z_shot1.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Mummy;
        missile.Clipgroup = self.Clipgroup;
        Vector3 org = self.Origin + st.X * v_forward + st.Y * v_right + (st.Z - 24) * v_up;
        MakeVectors(self.Angles);
        missile.Velocity = Normalize(self.Enemy.Origin - org);
        missile.Velocity = missile.Velocity * 600;
        missile.Velocity = missile.Velocity with { Z = 200 };
        missile.Avelocity = V(3000, 1000, 2000);
        SetTouch(missile, MummyGrenadeTouch);
        missile.Nextthink = Time + 2.5f;
        SetThink(missile, Delete);
        SetModel(missile, "progs/zom_gib.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
    }

    internal static void MummyAtta13(Ent self) { SetAnimofs(self, AnimMummyAtta, 13, MummyRun1); AiFace(self); MummyFireGrenade(self, V(-10, -22, 30)); }
    internal static void MummyAtta12(Ent self) { SetAnimofs(self, AnimMummyAtta, 12, MummyAtta13); AiFace(self); }
    internal static void MummyAtta11(Ent self) { SetAnimofs(self, AnimMummyAtta, 11, MummyAtta12); AiFace(self); }
    internal static void MummyAtta10(Ent self) { SetAnimofs(self, AnimMummyAtta, 10, MummyAtta11); AiFace(self); }
    internal static void MummyAtta9(Ent self) { SetAnimofs(self, AnimMummyAtta, 9, MummyAtta10); AiFace(self); }
    internal static void MummyAtta8(Ent self) { SetAnimofs(self, AnimMummyAtta, 8, MummyAtta9); AiFace(self); }
    internal static void MummyAtta7(Ent self) { SetAnimofs(self, AnimMummyAtta, 7, MummyAtta8); AiFace(self); }
    internal static void MummyAtta6(Ent self) { SetAnimofs(self, AnimMummyAtta, 6, MummyAtta7); AiFace(self); }
    internal static void MummyAtta5(Ent self) { SetAnimofs(self, AnimMummyAtta, 5, MummyAtta6); AiFace(self); }
    internal static void MummyAtta4(Ent self) { SetAnimofs(self, AnimMummyAtta, 4, MummyAtta5); AiFace(self); }
    internal static void MummyAtta3(Ent self) { SetAnimofs(self, AnimMummyAtta, 3, MummyAtta4); AiFace(self); }
    internal static void MummyAtta2(Ent self) { SetAnimofs(self, AnimMummyAtta, 2, MummyAtta3); AiFace(self); }
    internal static void MummyAtta1(Ent self) { SetAnimofs(self, AnimMummyAtta, 1, MummyAtta2); AiFace(self); }
    internal static void MummyAttb14(Ent self) { SetAnimofs(self, AnimMummyAttb, 13, MummyRun1); AiFace(self); MummyFireGrenade(self, V(-10, -24, 29)); }
    internal static void MummyAttb13(Ent self) { SetAnimofs(self, AnimMummyAttb, 13, MummyAttb14); AiFace(self); }
    internal static void MummyAttb12(Ent self) { SetAnimofs(self, AnimMummyAttb, 12, MummyAttb13); AiFace(self); }
    internal static void MummyAttb11(Ent self) { SetAnimofs(self, AnimMummyAttb, 11, MummyAttb12); AiFace(self); }
    internal static void MummyAttb10(Ent self) { SetAnimofs(self, AnimMummyAttb, 10, MummyAttb11); AiFace(self); }
    internal static void MummyAttb9(Ent self) { SetAnimofs(self, AnimMummyAttb, 9, MummyAttb10); AiFace(self); }
    internal static void MummyAttb8(Ent self) { SetAnimofs(self, AnimMummyAttb, 8, MummyAttb9); AiFace(self); }
    internal static void MummyAttb7(Ent self) { SetAnimofs(self, AnimMummyAttb, 7, MummyAttb8); AiFace(self); }
    internal static void MummyAttb6(Ent self) { SetAnimofs(self, AnimMummyAttb, 6, MummyAttb7); AiFace(self); }
    internal static void MummyAttb5(Ent self) { SetAnimofs(self, AnimMummyAttb, 5, MummyAttb6); AiFace(self); }
    internal static void MummyAttb4(Ent self) { SetAnimofs(self, AnimMummyAttb, 4, MummyAttb5); AiFace(self); }
    internal static void MummyAttb3(Ent self) { SetAnimofs(self, AnimMummyAttb, 3, MummyAttb4); AiFace(self); }
    internal static void MummyAttb2(Ent self) { SetAnimofs(self, AnimMummyAttb, 2, MummyAttb3); AiFace(self); }
    internal static void MummyAttb1(Ent self) { SetAnimofs(self, AnimMummyAttb, 1, MummyAttb2); AiFace(self); }
    internal static void MummyAttc12(Ent self) { SetAnimofs(self, AnimMummyAttc, 12, MummyRun1); AiFace(self); MummyFireGrenade(self, V(-12, -19, 29)); }
    internal static void MummyAttc11(Ent self) { SetAnimofs(self, AnimMummyAttc, 11, MummyAttc12); AiFace(self); }
    internal static void MummyAttc10(Ent self) { SetAnimofs(self, AnimMummyAttc, 10, MummyAttc11); AiFace(self); }
    internal static void MummyAttc9(Ent self) { SetAnimofs(self, AnimMummyAttc, 9, MummyAttc10); AiFace(self); }
    internal static void MummyAttc8(Ent self) { SetAnimofs(self, AnimMummyAttc, 8, MummyAttc9); AiFace(self); }
    internal static void MummyAttc7(Ent self) { SetAnimofs(self, AnimMummyAttc, 7, MummyAttc8); AiFace(self); }
    internal static void MummyAttc6(Ent self) { SetAnimofs(self, AnimMummyAttc, 6, MummyAttc7); AiFace(self); }
    internal static void MummyAttc5(Ent self) { SetAnimofs(self, AnimMummyAttc, 5, MummyAttc6); AiFace(self); }
    internal static void MummyAttc4(Ent self) { SetAnimofs(self, AnimMummyAttc, 4, MummyAttc5); AiFace(self); }
    internal static void MummyAttc3(Ent self) { SetAnimofs(self, AnimMummyAttc, 3, MummyAttc4); AiFace(self); }
    internal static void MummyAttc2(Ent self) { SetAnimofs(self, AnimMummyAttc, 2, MummyAttc3); AiFace(self); }
    internal static void MummyAttc1(Ent self) { SetAnimofs(self, AnimMummyAttc, 1, MummyAttc2); AiFace(self); }

    internal static void MummyMissile(Ent self)
    {
        float r = Random();
        if (r < 0.3f)
            MummyAtta1(self);
        else if (r < 0.6f)
            MummyAttb1(self);
        else
            MummyAttc1(self);
    }

    internal static void MummyPaina12(Ent self) { SetAnimofs(self, AnimMummyPaina, 12, MummyRun1); }
    internal static void MummyPaina11(Ent self) { SetAnimofs(self, AnimMummyPaina, 11, MummyPaina12); }
    internal static void MummyPaina10(Ent self) { SetAnimofs(self, AnimMummyPaina, 10, MummyPaina11); }
    internal static void MummyPaina9(Ent self) { SetAnimofs(self, AnimMummyPaina, 9, MummyPaina10); }
    internal static void MummyPaina8(Ent self) { SetAnimofs(self, AnimMummyPaina, 8, MummyPaina9); }
    internal static void MummyPaina7(Ent self) { SetAnimofs(self, AnimMummyPaina, 7, MummyPaina8); }
    internal static void MummyPaina6(Ent self) { SetAnimofs(self, AnimMummyPaina, 6, MummyPaina7); AiPain(self, 1); }
    internal static void MummyPaina5(Ent self) { SetAnimofs(self, AnimMummyPaina, 5, MummyPaina6); AiPain(self, 3); }
    internal static void MummyPaina4(Ent self) { SetAnimofs(self, AnimMummyPaina, 4, MummyPaina5); AiPain(self, 1); }
    internal static void MummyPaina3(Ent self) { SetAnimofs(self, AnimMummyPaina, 3, MummyPaina4); AiPainforward(self, 1); }
    internal static void MummyPaina2(Ent self) { SetAnimofs(self, AnimMummyPaina, 2, MummyPaina3); AiPainforward(self, 3); }

    internal static void MummyPaina1(Ent self)
    {
        SetAnimofs(self, AnimMummyPaina, 1, MummyPaina2);
        PlaySound(self, ChVoice, "zombie/z_pain.wav", 1, AttnNorm);
    }

    internal static void MummyPainb28(Ent self) { SetAnimofs(self, AnimMummyPainb, 28, MummyRun1); }
    internal static void MummyPainb27(Ent self) { SetAnimofs(self, AnimMummyPainb, 27, MummyPainb28); }
    internal static void MummyPainb26(Ent self) { SetAnimofs(self, AnimMummyPainb, 26, MummyPainb27); }
    internal static void MummyPainb25(Ent self) { SetAnimofs(self, AnimMummyPainb, 25, MummyPainb26); AiPainforward(self, 1); }
    internal static void MummyPainb24(Ent self) { SetAnimofs(self, AnimMummyPainb, 24, MummyPainb25); }
    internal static void MummyPainb23(Ent self) { SetAnimofs(self, AnimMummyPainb, 23, MummyPainb24); }
    internal static void MummyPainb22(Ent self) { SetAnimofs(self, AnimMummyPainb, 22, MummyPainb23); }
    internal static void MummyPainb21(Ent self) { SetAnimofs(self, AnimMummyPainb, 21, MummyPainb22); }
    internal static void MummyPainb20(Ent self) { SetAnimofs(self, AnimMummyPainb, 20, MummyPainb21); }
    internal static void MummyPainb19(Ent self) { SetAnimofs(self, AnimMummyPainb, 19, MummyPainb20); }
    internal static void MummyPainb18(Ent self) { SetAnimofs(self, AnimMummyPainb, 18, MummyPainb19); }
    internal static void MummyPainb17(Ent self) { SetAnimofs(self, AnimMummyPainb, 17, MummyPainb18); }
    internal static void MummyPainb16(Ent self) { SetAnimofs(self, AnimMummyPainb, 16, MummyPainb17); }
    internal static void MummyPainb15(Ent self) { SetAnimofs(self, AnimMummyPainb, 15, MummyPainb16); }
    internal static void MummyPainb14(Ent self) { SetAnimofs(self, AnimMummyPainb, 14, MummyPainb15); }
    internal static void MummyPainb13(Ent self) { SetAnimofs(self, AnimMummyPainb, 13, MummyPainb14); }
    internal static void MummyPainb12(Ent self) { SetAnimofs(self, AnimMummyPainb, 12, MummyPainb13); }
    internal static void MummyPainb11(Ent self) { SetAnimofs(self, AnimMummyPainb, 11, MummyPainb12); }
    internal static void MummyPainb10(Ent self) { SetAnimofs(self, AnimMummyPainb, 10, MummyPainb11); }

    internal static void MummyPainb9(Ent self)
    {
        SetAnimofs(self, AnimMummyPainb, 9, MummyPainb10);
        PlaySound(self, ChPlayer, "zombie/z_fall.wav", 1, AttnNorm);
    }

    internal static void MummyPainb8(Ent self) { SetAnimofs(self, AnimMummyPainb, 8, MummyPainb9); }
    internal static void MummyPainb7(Ent self) { SetAnimofs(self, AnimMummyPainb, 7, MummyPainb8); }
    internal static void MummyPainb6(Ent self) { SetAnimofs(self, AnimMummyPainb, 6, MummyPainb7); }
    internal static void MummyPainb5(Ent self) { SetAnimofs(self, AnimMummyPainb, 5, MummyPainb6); AiPain(self, 2); }
    internal static void MummyPainb4(Ent self) { SetAnimofs(self, AnimMummyPainb, 4, MummyPainb5); AiPain(self, 6); }
    internal static void MummyPainb3(Ent self) { SetAnimofs(self, AnimMummyPainb, 3, MummyPainb4); AiPain(self, 8); }
    internal static void MummyPainb2(Ent self) { SetAnimofs(self, AnimMummyPainb, 2, MummyPainb3); AiPain(self, 2); }

    internal static void MummyPainb1(Ent self)
    {
        SetAnimofs(self, AnimMummyPainb, 1, MummyPainb2);
        PlaySound(self, ChVoice, "zombie/z_pain1.wav", 1, AttnNorm);
    }

    internal static void MummyPainc18(Ent self) { SetAnimofs(self, AnimMummyPainc, 18, MummyRun1); }
    internal static void MummyPainc17(Ent self) { SetAnimofs(self, AnimMummyPainc, 17, MummyPainc18); }
    internal static void MummyPainc16(Ent self) { SetAnimofs(self, AnimMummyPainc, 16, MummyPainc17); }
    internal static void MummyPainc15(Ent self) { SetAnimofs(self, AnimMummyPainc, 15, MummyPainc16); }
    internal static void MummyPainc14(Ent self) { SetAnimofs(self, AnimMummyPainc, 14, MummyPainc15); }
    internal static void MummyPainc13(Ent self) { SetAnimofs(self, AnimMummyPainc, 13, MummyPainc14); }
    internal static void MummyPainc12(Ent self) { SetAnimofs(self, AnimMummyPainc, 12, MummyPainc13); AiPainforward(self, 1); }
    internal static void MummyPainc11(Ent self) { SetAnimofs(self, AnimMummyPainc, 11, MummyPainc12); AiPainforward(self, 1); }
    internal static void MummyPainc10(Ent self) { SetAnimofs(self, AnimMummyPainc, 10, MummyPainc11); }
    internal static void MummyPainc9(Ent self) { SetAnimofs(self, AnimMummyPainc, 9, MummyPainc10); }
    internal static void MummyPainc8(Ent self) { SetAnimofs(self, AnimMummyPainc, 8, MummyPainc9); }
    internal static void MummyPainc7(Ent self) { SetAnimofs(self, AnimMummyPainc, 7, MummyPainc8); }
    internal static void MummyPainc6(Ent self) { SetAnimofs(self, AnimMummyPainc, 6, MummyPainc7); }
    internal static void MummyPainc5(Ent self) { SetAnimofs(self, AnimMummyPainc, 5, MummyPainc6); }
    internal static void MummyPainc4(Ent self) { SetAnimofs(self, AnimMummyPainc, 4, MummyPainc5); AiPain(self, 1); }
    internal static void MummyPainc3(Ent self) { SetAnimofs(self, AnimMummyPainc, 3, MummyPainc4); AiPain(self, 3); }
    internal static void MummyPainc2(Ent self) { SetAnimofs(self, AnimMummyPainc, 2, MummyPainc3); }

    internal static void MummyPainc1(Ent self)
    {
        SetAnimofs(self, AnimMummyPainc, 1, MummyPainc2);
        PlaySound(self, ChVoice, "zombie/z_pain1.wav", 1, AttnNorm);
    }

    internal static void MummyPaind13(Ent self) { SetAnimofs(self, AnimMummyPaind, 13, MummyRun1); }
    internal static void MummyPaind12(Ent self) { SetAnimofs(self, AnimMummyPaind, 12, MummyPaind13); }
    internal static void MummyPaind11(Ent self) { SetAnimofs(self, AnimMummyPaind, 11, MummyPaind12); }
    internal static void MummyPaind10(Ent self) { SetAnimofs(self, AnimMummyPaind, 10, MummyPaind11); }
    internal static void MummyPaind9(Ent self) { SetAnimofs(self, AnimMummyPaind, 9, MummyPaind10); AiPain(self, 1); }
    internal static void MummyPaind8(Ent self) { SetAnimofs(self, AnimMummyPaind, 8, MummyPaind9); }
    internal static void MummyPaind7(Ent self) { SetAnimofs(self, AnimMummyPaind, 7, MummyPaind8); }
    internal static void MummyPaind6(Ent self) { SetAnimofs(self, AnimMummyPaind, 6, MummyPaind7); }
    internal static void MummyPaind5(Ent self) { SetAnimofs(self, AnimMummyPaind, 5, MummyPaind6); }
    internal static void MummyPaind4(Ent self) { SetAnimofs(self, AnimMummyPaind, 4, MummyPaind5); }
    internal static void MummyPaind3(Ent self) { SetAnimofs(self, AnimMummyPaind, 3, MummyPaind4); }
    internal static void MummyPaind2(Ent self) { SetAnimofs(self, AnimMummyPaind, 2, MummyPaind3); }

    internal static void MummyPaind1(Ent self)
    {
        SetAnimofs(self, AnimMummyPaind, 1, MummyPaind2);
        PlaySound(self, ChVoice, "zombie/z_pain.wav", 1, AttnNorm);
    }

    internal static void MummyPaine30(Ent self) { SetAnimofs(self, AnimMummyPaine, 30, MummyRun1); }
    internal static void MummyPaine29(Ent self) { SetAnimofs(self, AnimMummyPaine, 29, MummyPaine30); }
    internal static void MummyPaine28(Ent self) { SetAnimofs(self, AnimMummyPaine, 28, MummyPaine29); AiPain(self, 1); }
    internal static void MummyPaine27(Ent self) { SetAnimofs(self, AnimMummyPaine, 27, MummyPaine28); AiPainforward(self, 1); }
    internal static void MummyPaine26(Ent self) { SetAnimofs(self, AnimMummyPaine, 26, MummyPaine27); AiPainforward(self, 3); }
    internal static void MummyPaine25(Ent self) { SetAnimofs(self, AnimMummyPaine, 25, MummyPaine26); AiPainforward(self, 5); }
    internal static void MummyPaine24(Ent self) { SetAnimofs(self, AnimMummyPaine, 24, MummyPaine25); }
    internal static void MummyPaine23(Ent self) { SetAnimofs(self, AnimMummyPaine, 23, MummyPaine24); }
    internal static void MummyPaine22(Ent self) { SetAnimofs(self, AnimMummyPaine, 22, MummyPaine23); }
    internal static void MummyPaine21(Ent self) { SetAnimofs(self, AnimMummyPaine, 21, MummyPaine22); }
    internal static void MummyPaine20(Ent self) { SetAnimofs(self, AnimMummyPaine, 20, MummyPaine21); }
    internal static void MummyPaine19(Ent self) { SetAnimofs(self, AnimMummyPaine, 19, MummyPaine20); }
    internal static void MummyPaine18(Ent self) { SetAnimofs(self, AnimMummyPaine, 18, MummyPaine19); }
    internal static void MummyPaine17(Ent self) { SetAnimofs(self, AnimMummyPaine, 17, MummyPaine18); }
    internal static void MummyPaine16(Ent self) { SetAnimofs(self, AnimMummyPaine, 16, MummyPaine17); }
    internal static void MummyPaine15(Ent self) { SetAnimofs(self, AnimMummyPaine, 15, MummyPaine16); }
    internal static void MummyPaine14(Ent self) { SetAnimofs(self, AnimMummyPaine, 14, MummyPaine15); }
    internal static void MummyPaine13(Ent self) { SetAnimofs(self, AnimMummyPaine, 13, MummyPaine14); }

    internal static void MummyPaine12(Ent self)
    {
        SetAnimofs(self, AnimMummyPaine, 12, MummyPaine13);
        PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
        self.Solid = SolidSlidebox;
        SetSize(self, HullMin, HullMax);
        TraceBox(self.Origin, self.Mins, self.Maxs, self.Origin, MoveNomonsters, self);
        if (trace_startsolid)
        {
            SetThink(self, MummyPaine11);
            self.Solid = SolidCorpse;
            return;
        }
    }

    internal static void MummyPaine11(Ent self) { SetAnimofs(self, AnimMummyPaine, 11, MummyPaine12); self.Nextthink = self.Nextthink + 5; }

    internal static void MummyPaine10(Ent self)
    {
        SetAnimofs(self, AnimMummyPaine, 10, MummyPaine11);
        PlaySound(self, ChPlayer, "zombie/z_fall.wav", 1, AttnNorm);
    }

    internal static void MummyPaine9(Ent self) { SetAnimofs(self, AnimMummyPaine, 9, MummyPaine10); AiPain(self, 2); }
    internal static void MummyPaine8(Ent self) { SetAnimofs(self, AnimMummyPaine, 8, MummyPaine9); AiPain(self, 1); }
    internal static void MummyPaine7(Ent self) { SetAnimofs(self, AnimMummyPaine, 7, MummyPaine8); AiPain(self, 1); }
    internal static void MummyPaine6(Ent self) { SetAnimofs(self, AnimMummyPaine, 6, MummyPaine7); AiPain(self, 2); }
    internal static void MummyPaine5(Ent self) { SetAnimofs(self, AnimMummyPaine, 5, MummyPaine6); AiPain(self, 1); }
    internal static void MummyPaine4(Ent self) { SetAnimofs(self, AnimMummyPaine, 4, MummyPaine5); AiPain(self, 3); }
    internal static void MummyPaine3(Ent self) { SetAnimofs(self, AnimMummyPaine, 3, MummyPaine4); AiPain(self, 5); }
    internal static void MummyPaine2(Ent self) { SetAnimofs(self, AnimMummyPaine, 2, MummyPaine3); AiPain(self, 8); }

    internal static void MummyPaine1(Ent self)
    {
        SetAnimofs(self, AnimMummyPaine, 1, MummyPaine2);
        PlaySound(self, ChVoice, "zombie/z_pain.wav", 1, AttnNorm);
        self.Solid = SolidCorpse;
    }

    internal static void MummyGib(Ent self, Ent inflictor)
    {
        self.Health = -35;
        PlaySound(self, ChVoice, "zombie/z_gib.wav", 1, AttnNorm);
        ThrowGib(self, inflictor, "progs/h_zombie.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
    }

    internal static void MummyDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                MummyGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        MummyGib(self, inflictor);
        Delete(self);
    }

    internal static void MummyPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r > 0.24f)
            return;
        self.PainFinished = Time + 2.5f;
        if (r < 0.06f)
        {
            SetThink(self, MummyPaina1);
            self.Nextthink = Time;
        }
        else if (r < 0.12f)
        {
            SetThink(self, MummyPainb1);
            self.Nextthink = Time;
        }
        else if (r < 0.18f)
        {
            SetThink(self, MummyPainc1);
            self.Nextthink = Time;
        }
        else
        {
            SetThink(self, MummyPaind1);
            self.Nextthink = Time;
        }
    }

    internal static void MummySleep(Ent self) { SetAnimofs(self, AnimMummyPaine, 11, MummySleep); AiStand(self); }

    internal static void MummyWake(Ent self)
    {
        self.ThStand = MummyStand1;
        self.ThWalk = MummyWalk1;
        self.ThPain = MummyPain;
        self.ThRun = MummyRun1;
        self.ThMissile = MummyMissile;
        MummyPaine12(self);
    }

    internal static void MummyWakePain(Ent self, Ent attacker, float damage, string deathtype) { MummyWake(self); }
    internal static void SpawnMonsterMummy(Ent self) { MonsterStart(self, true, Monsters.Mummy); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MummyStrong) != 0)
            actor.Health = 1000;
        else
            actor.Health = 500;
        if ((actor.Spawnflags & ZombieScript.SpawnLying) != 0)
        {
            actor.Solid = SolidCorpse;
            SetSize(actor, V(-16, -16, -24), V(16, 16, -16));
            actor.ThStand = MummySleep;
            actor.ThRun = MummyWake;
            actor.ThWalk = MummyWake;
            actor.ThPain = MummyWakePain;
            actor.ThMissile = MummyWake;
        }
        else
        {
            actor.ThStand = MummyStand1;
            actor.ThWalk = MummyWalk1;
            actor.ThRun = MummyRun1;
            actor.ThPain = MummyPain;
            actor.ThDie = MummyDie;
            actor.ThMissile = MummyMissile;
        }
        return true;
    }
}
