namespace SMBMod.Server.Weapons;

/// <summary>Every weapon of the Quake mod, one class for each file in its <c>common/weapons/weapon</c> folder.</summary>
public static class Arsenal
{
    public static IEnumerable<Func<QuakeWeaponBase>> Create { get; } =
    [
        static () => new PogoStick(), static () => new Sword(), static () => new Starfury(), static () => new Sickle(), static () => new TheAxe(),
        static () => new Wrench(), static () => new SolarEruption(), static () => new Shield(), static () => new Taco(),
        static () => new LightningGun(), static () => new SuperLightning(), static () => new LaserCannon(), static () => new PlasmaGun(),
        static () => new Bfg(), static () => new Railgun(), static () => new ShockGun(), static () => new Smg(),
        static () => new Pewpew(), static () => new Shadowbeam(), static () => new GrenadeLauncher(), static () => new MultiGrenade(),
        static () => new MultiRocket(), static () => new ProximityGun(), static () => new Driller(), static () => new Goldy(),
        static () => new LooseCannon(), static () => new MultiMissileLauncher(), static () => new NapalmGun(), static () => new Fish(),
        static () => new Impaler(), static () => new Ball(), static () => new Cannon(), static () => new GravityGun(),
        static () => new LightDisc(), static () => new Nuke(), static () => new PaperPlane(), static () => new PortalGun(),
        static () => new Star(), static () => new Chimes(), static () => new GameBoyWeapon(), static () => new Shotgun(),
        static () => new Nailgun(), static () => new LavaNailgun(), static () => new LavaSuperNailgun(), static () => new Biogun(),
        static () => new Minishark(), static () => new Megashark(), static () => new Crossbow(), static () => new CoconutGun(),
        static () => new Pistol(), static () => new AngelicStaff(), static () => new Bishop(), static () => new Blizzard(),
        static () => new Invoker(), static () => new Magic(), static () => new Staff(), static () => new Tome(),
        static () => new Wand(), static () => new Mushroom(), static () => new Mayo(), static () => new Axe(),
        static () => new BerserkerFists(), static () => new BladeOfGrass(), static () => new Chainsaw(), static () => new CorruptedClaws(),
        static () => new Crowbar(), static () => new Hammer(), static () => new Katana(), static () => new Meowmere(),
        static () => new NorthPole(), static () => new FryingPan(), static () => new SuperShotgun(), static () => new SuperNailgun(),
        static () => new RocketLauncher(), static () => new RebarCannon(), static () => new Rifle(), static () => new Ripper(),
        static () => new Scattercrumb(), static () => new Snowball(), static () => new Vortexbeater(), static () => new Squeaker(),
        static () => new BreegullBlaster(), static () => new Bagpipes(), static () => new Banjo(), static () => new Bongos(),
        static () => new Doot(), static () => new Kazoo(), static () => new Mic(), static () => new Ocarina(),
        static () => new Otamatone(), static () => new Piano(), static () => new SpeakNSpell(), static () => new Tuba(),
        static () => new Violin(), static () => new Spellbook(),
    ];
}
